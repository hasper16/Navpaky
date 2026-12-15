using System.Diagnostics;
using System.IO;
using Navpaky.Win32;

namespace Navpaky.App.Updates {
  // Removes the per-user install through its own updater, unelevated, and checks what is left:
  // Velopack can exit with 0 although files are (design D3 of resolve-duplicate-install). No lock
  // covers the time between the last check and the end of the uninstall.
  internal sealed class PersonalRemoval {
    // Design decisions. The updater gets 60 s for its hook, plus time to delete the files.
    private static readonly TimeSpan _copiesWait = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan _updaterWait = TimeSpan.FromMinutes(2);

    private readonly Func<Task<InstallPair?>> _find;
    private readonly Func<string, TimeSpan, bool> _waitForCopies;
    private readonly Func<string, Task> _passOn;
    private readonly Func<ProcessStartInfo, Func<TimeSpan, bool>> _start;
    private readonly PersonalInstall _personal;
    private readonly UserInstallEntry _entry;

    // find gives null when an install isn't usable, the all-users one is older, or this process is
    // elevated. waitForCopies says whether no Navpaky of a root runs any more. start gives a wait
    // that says whether the updater has exited.
    public PersonalRemoval(
        Func<Task<InstallPair?>> find,
        Func<string, TimeSpan, bool> waitForCopies,
        Func<string, Task> passOn,
        Func<ProcessStartInfo, Func<TimeSpan, bool>> start,
        PersonalInstall personal,
        UserInstallEntry entry) {
      _find = find;
      _waitForCopies = waitForCopies;
      _passOn = passOn;
      _start = start;
      _personal = personal;
      _entry = entry;
    }

    // Blocks while it waits, so it runs on the thread pool.
    public async Task<RemovalResult> RunAsync(CancellationToken stopping) {
      if (await _find().ConfigureAwait(false) is not { } pair) {
        return RemovalResult.Changed;
      }

      string root = pair.Personal.Root;
      if (WhyNotNow(root) is { } reason) {
        return reason;
      }

      if (await _find().ConfigureAwait(false) != pair) {
        return RemovalResult.Changed;
      }

      Func<TimeSpan, bool> updater;
      try {
        await _passOn(root).ConfigureAwait(false);

        // The all-users Navpaky may be closing because it is being uninstalled.
        stopping.ThrowIfCancellationRequested();
        updater = _start(UninstallOf(root));
      } catch (Exception e) {
        // Any failure before the uninstall starts leaves the personal install as it is.
        Trace.WriteLine($"Navpaky could not start an uninstall: {e.GetType().Name}");
        return Unchanged(root);
      }

      return AfterUninstall(root, updater);
    }

    // Never a command from the registry.
    private static ProcessStartInfo UninstallOf(string root) {
      var start = new ProcessStartInfo(
          Path.Join(root, "Update.exe"), ["--uninstall", "--silent"]) {
        UseShellExecute = false,
        WorkingDirectory = Environment.SystemDirectory,
      };
      start.Environment[PersonalUninstaller.KeepDataVariable] = "1";
      return start;
    }

    private RemovalResult? WhyNotNow(string root) {
      try {
        return _waitForCopies(root, _copiesWait) ? null : RemovalResult.StillRunning;
      } catch (Exception e) {
        // No one knows what is running.
        Trace.WriteLine($"Navpaky could not look for running copies: {e.GetType().Name}");
        return RemovalResult.Changed;
      }
    }

    // An updater that is still running, or any error, leaves the outcome open. It isn't stopped:
    // that could leave half an install.
    private RemovalResult AfterUninstall(string root, Func<TimeSpan, bool> updater) {
      try {
        if (!updater(_updaterWait)) {
          return RemovalResult.Unconfirmed;
        }

        return IsGone(root) ? RemovalResult.Removed : Unchanged(root);
      } catch (Exception e) {
        Trace.WriteLine($"Navpaky could not check an uninstall: {e.GetType().Name}");
        return RemovalResult.Unconfirmed;
      }
    }

    // Update.exe and its folder can stay until Velopack's delayed cleanup, or belong to the
    // all-users install's fallback.
    private bool IsGone(string root) {
      string? location = _entry.Location();
      bool listed = location is not null && Path.IsPathFullyQualified(location)
          && PersonalInstall.SameRoot(location, root);
      return !listed
          && !File.Exists(Path.Join(root, "Navpaky.exe"))
          && !File.Exists(Path.Join(root, "current", "Navpaky.App.exe"));
    }

    // Only for when no uninstall is running.
    private RemovalResult Unchanged(string root) {
      try {
        return _personal.Find() is { } left && PersonalInstall.SameRoot(left.Root, root)
            ? RemovalResult.NotRemoved
            : RemovalResult.Unconfirmed;
      } catch (Exception e) {
        // Any failure means no one can tell, so the result stays unconfirmed.
        Trace.WriteLine($"Navpaky could not check an install: {e.GetType().Name}");
        return RemovalResult.Unconfirmed;
      }
    }
  }
}
