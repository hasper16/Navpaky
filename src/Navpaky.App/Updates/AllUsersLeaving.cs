using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;

namespace Navpaky.App.Updates {
  // The all-users uninstall hook's part for the account it runs in, which shares its sign-in
  // entry, desktop shortcut and data with that account's per-user install (design D3 of
  // tidy-install-leftovers). It only reads that account's entry and copy, and points the sign-in
  // entry at a launcher in its own profile, which Windows starts unelevated.
  internal sealed class AllUsersLeaving {
    private readonly Func<string?> _entryLocation;
    private readonly Func<string?> _savedLocation;
    private readonly Func<string?, InstalledCopy?> _usableAt;
    private readonly Func<string?, bool> _goneAt;
    private readonly Action<string> _passOn;
    private readonly Uninstaller _uninstaller;

    // entryLocation and savedLocation are the folders the user's entry and its saved copy name;
    // usableAt is PersonalInstall.At and goneAt PersonalInstall.IsGone; passOn gets the per-user
    // root.
    public AllUsersLeaving(
        Func<string?> entryLocation,
        Func<string?> savedLocation,
        Func<string?, InstalledCopy?> usableAt,
        Func<string?, bool> goneAt,
        Action<string> passOn,
        Uninstaller uninstaller) {
      _entryLocation = entryLocation;
      _savedLocation = savedLocation;
      _usableAt = usableAt;
      _goneAt = goneAt;
      _passOn = passOn;
      _uninstaller = uninstaller;
    }

    // When no one can tell, everything stays: deleted data can't come back. Only an entry and a
    // copy that each name nothing or a gone folder show that no per-user install is left.
    public void Run() {
      string? entry;
      string? saved;
      try {
        entry = _entryLocation();
        saved = _savedLocation();
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException
          or SecurityException or NotSupportedException or InvalidDataException) {
        Trace.WriteLine($"Navpaky could not look for a per-user install: {e.GetType().Name}");
        return;
      }

      if ((_usableAt(entry) ?? _usableAt(saved)) is { } personal) {
        PassOn(personal.Root);
      } else if (IsNone(entry) && IsNone(saved)) {
        _uninstaller.Run();
      }
    }

    private bool IsNone(string? location) {
      return location is null || _goneAt(location);
    }

    private void PassOn(string root) {
      try {
        _passOn(root);
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException
          or SecurityException or COMException) {
        Trace.WriteLine($"Navpaky could not pass its choices on: {e.GetType().Name}");
      }
    }
  }
}
