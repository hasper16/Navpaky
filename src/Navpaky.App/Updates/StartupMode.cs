using Navpaky.Win32.Store;

namespace Navpaky.App.Updates {
  // Which channel this copy came from (add-store-package D1). A failed check runs as a GitHub
  // copy, which keeps updates working, and the code is reported as an Incident.
  internal sealed record StartupMode(string? StoreFamily, int? DetectionError) {
    public bool IsStore => StoreFamily is not null;

    public static StartupMode From(PackageIdentity identity) {
      return identity switch {
        PackageIdentity.Packaged packaged => new StartupMode(packaged.FamilyName, null),
        PackageIdentity.Failed failed => new StartupMode(null, failed.Code),
        _ => new StartupMode(null, null),
      };
    }
  }
}
