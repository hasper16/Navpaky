using System.IO;
using Navpaky.Win32.Store;

namespace Navpaky.Setup.Wizard {
  // The wizard installs nothing while the current user has the Microsoft Store copy (spec
  // install-wizard, "No install beside the Store copy"); a failed lookup installs as before.
  internal static class StoreCopyStart {
    // Returns the Store copy's settings folder when one stops the wizard, else null.
    public static string? StoreSettingsOf(
        StorePackageLookup lookup, string localAppData, Action<int> logFailure) {
      switch (lookup) {
        case StorePackageLookup.Found found:
          return Path.Join(localAppData, "Packages", found.FamilyName, "RoamingState");
        case StorePackageLookup.Failed failed:
          logFailure(failed.Code);
          return null;
        default:
          return null;
      }
    }
  }
}
