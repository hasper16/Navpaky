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
    private readonly Func<InstalledCopy?> _find;
    private readonly Func<string?> _savedLocation;
    private readonly Func<string?, InstalledCopy?> _usableAt;
    private readonly Action<string> _passOn;
    private readonly Uninstaller _uninstaller;

    // find is PersonalInstall.Find, savedLocation the saved copy's folder, usableAt
    // PersonalInstall.At; passOn gets the per-user root.
    public AllUsersLeaving(
        Func<InstalledCopy?> find,
        Func<string?> savedLocation,
        Func<string?, InstalledCopy?> usableAt,
        Action<string> passOn,
        Uninstaller uninstaller) {
      _find = find;
      _savedLocation = savedLocation;
      _usableAt = usableAt;
      _passOn = passOn;
      _uninstaller = uninstaller;
    }

    // When no one can tell, everything stays: deleted data can't come back.
    public void Run() {
      InstalledCopy? personal;
      try {
        personal = _find() ?? _usableAt(_savedLocation());
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException
          or SecurityException or NotSupportedException) {
        Trace.WriteLine($"Navpaky could not look for a per-user install: {e.GetType().Name}");
        return;
      }

      if (personal is null) {
        _uninstaller.Run();
        return;
      }

      try {
        _passOn(personal.Root);
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException
          or SecurityException or COMException) {
        Trace.WriteLine($"Navpaky could not pass its choices on: {e.GetType().Name}");
      }
    }
  }
}
