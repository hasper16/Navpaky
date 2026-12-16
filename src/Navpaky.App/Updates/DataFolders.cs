using System.IO;
using Navpaky.App.Onboarding;
using Velopack.Locators;

namespace Navpaky.App.Updates {
  // Where Navpaky keeps its data (design D7 of rename-to-navpaky): settings and word lists in
  // the roaming profile, so they may follow the user; statistics, logs and other machine state
  // in the local profile, since they can hold typed words and must not roam.
  internal sealed record DataFolders(string Settings, string Local) {
    public static DataFolders ForCurrentUser(IVelopackLocator? locator) {
      return Resolve(
          Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
          Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
          locator);
    }

    // Portable "Next to Navpaky": both roaming and local state travel together inside the
    // portable root, outside current\, so Velopack updates keep them intact.
    public static DataFolders PortableBeside(string portableRoot) {
      string folder = Path.GetFullPath(Path.Join(portableRoot, PortableStorage.DataFolderName));
      return new DataFolders(folder, folder);
    }

    // The Store copy's own folders, which Windows removes with the package; writes there aren't
    // redirected, unlike %APPDATA%\Navpaky, which a GitHub copy may share (add-store-package D2).
    public static DataFolders ForPackage(string localAppData, string familyName) {
      string package = Path.GetFullPath(Path.Join(localAppData, "Packages", familyName));
      return new DataFolders(
          Path.Join(package, "RoamingState"), Path.Join(package, "LocalState"));
    }

    // Velopack deletes its whole install root on uninstall, so data inside it could not be kept
    // when the user declines deletion; a packaging mistake must not reach a user's data. The
    // pack id is navpaky-app for this reason: Windows paths ignore case, so an id of navpaky
    // would make the install root the local data folder.
    public static DataFolders Resolve(
        string appData, string localAppData, IVelopackLocator? locator) {
      var folders = new DataFolders(
          Path.GetFullPath(Path.Join(appData, Product.Name)),
          Path.GetFullPath(Path.Join(localAppData, Product.Name)));
      if (locator?.RootAppDir is { } root
          && (AppLocation.IsInside(root, folders.Settings)
              || AppLocation.IsInside(root, folders.Local))) {
        throw new InvalidOperationException("A data folder lies inside the install root.");
      }

      return folders;
    }
  }
}
