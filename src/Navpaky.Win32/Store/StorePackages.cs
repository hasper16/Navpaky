using Windows.ApplicationModel;
using Windows.Management.Deployment;

namespace Navpaky.Win32.Store {
  /// <summary>
  /// Finds the Microsoft Store copy of Navpaky among registered packages by the marker file only
  /// its package carries, so no identity value has to be built into a GitHub copy (design D4).
  /// </summary>
  public static class StorePackages {
    /// <summary>
    /// The file at the root of the Store package that marks it as Navpaky.
    /// </summary>
    public const string MarkerName = "navpaky-store.marker";

    /// <summary>
    /// Looks among the current user's packages; needs no elevation.
    /// </summary>
    /// <returns>Whether the current user has the Store copy.</returns>
    public static StorePackageLookup ForCurrentUser() {
      return Find(() => Installed(new PackageManager().FindPackagesForUser(string.Empty)));
    }

    /// <summary>
    /// Looks among every user's packages; Windows allows this only to an administrator.
    /// </summary>
    /// <returns>Whether any user of this PC has the Store copy.</returns>
    public static StorePackageLookup ForAllUsers() {
      return Find(() => Installed(new PackageManager().FindPackages()));
    }

    internal static StorePackageLookup Find(Func<IEnumerable<InstalledPackage>> packages) {
      try {
        foreach (InstalledPackage package in packages()) {
          if (package.Path is { } path && File.Exists(System.IO.Path.Join(path, MarkerName))) {
            return new StorePackageLookup.Found(package.FamilyName);
          }
        }

        return new StorePackageLookup.None();
      } catch (Exception e) when (e is UnauthorizedAccessException or IOException
          or System.Runtime.InteropServices.COMException) {
        return new StorePackageLookup.Failed(e.HResult);
      }
    }

    private static IEnumerable<InstalledPackage> Installed(IEnumerable<Package> packages) {
      foreach (Package package in packages) {
        yield return new InstalledPackage(package.Id.FamilyName, PathOf(package));
      }
    }

    // A package that is being removed or staged can throw instead of naming its folder.
    private static string? PathOf(Package package) {
      try {
        return package.InstalledLocation.Path;
      } catch (Exception e) when (e is UnauthorizedAccessException or IOException
          or System.Runtime.InteropServices.COMException) {
        return null;
      }
    }

    internal readonly record struct InstalledPackage(string FamilyName, string? Path);
  }
}
