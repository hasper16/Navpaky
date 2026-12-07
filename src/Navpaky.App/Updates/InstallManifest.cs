using Navpaky.Win32;
using Velopack;

namespace Navpaky.App.Updates {
  // The version of an install's files. The Installed apps entry's own version can be wrong, for
  // example after an update that wasn't registered (design D1 of resolve-duplicate-install).
  internal static class InstallManifest {
    private const string _packId = "navpaky-app";

    public static SemanticVersion? VersionOf(string root) {
      if (PackageManifest.Read(root) is not { Id: _packId, Version: { } text }) {
        return null;
      }

      return SemanticVersion.TryParse(text, out SemanticVersion? version) ? version : null;
    }
  }
}
