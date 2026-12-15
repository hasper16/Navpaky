using System.Diagnostics;
using Velopack;

namespace Navpaky.App.Updates {
  // Checks for updates of an all-users install, which only the install wizard updates (design D8
  // of add-machine-wide-install): nothing here downloads a package or starts Velopack's updater.
  internal sealed class AllUsersUpdates : IUpdateService {
    private readonly NavpakyUpdateManager _manager;

    public AllUsersUpdates(NavpakyUpdateManager manager) {
      _manager = manager;
    }

    public bool IsAvailable => _manager.IsInstalled;

    public async Task<UpdateStatus> CheckAndDownloadAsync() {
      try {
        UpdateInfo? update = await _manager.CheckForUpdatesAsync();
        return update is null ? UpdateStatus.UpToDate : UpdateStatus.NewVersion;
      } catch (Exception e) {
        // Any failure only skips this check; an update check must never stop Navpaky.
        // The type only: messages may name paths inside the user profile.
        Trace.WriteLine($"Navpaky could not check for updates: {e.GetType().Name}");
        return UpdateStatus.Failed;
      }
    }

    public void RestartToUpdate() {
      // Nothing is ever downloaded, so there is nothing to restart into.
    }
  }
}
