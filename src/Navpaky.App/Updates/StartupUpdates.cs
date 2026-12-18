using Navpaky.Core;

namespace Navpaky.App.Updates {
  // Chooses the update service for the running mode.
  internal static class StartupUpdates {
    public static IUpdateService Create(
        bool isStore,
        bool isMachineInstall,
        bool isReadOnlyPortable,
        Func<NavpakyUpdateManager> createManager,
        Action shutdown,
        Action<Incident> recordIncident,
        TimeProvider clock) {
      if (isStore) {
        return new UnavailableUpdates();
      }

      if (isMachineInstall) {
        return new AllUsersUpdates(createManager());
      }

      if (isReadOnlyPortable) {
        return new UnavailableUpdates();
      }

      return new VelopackUpdates(createManager(), shutdown, recordIncident, clock);
    }
  }
}
