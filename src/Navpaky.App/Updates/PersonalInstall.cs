using System.IO;
using Navpaky.App.Onboarding;
using Navpaky.Win32;
using Velopack;

namespace Navpaky.App.Updates {
  // The current user's own install, checked before Navpaky relies on it (design D1 of
  // resolve-duplicate-install). Other users' entries and profiles are never read.
  internal sealed class PersonalInstall {
    private readonly UserInstallEntry _entry;
    private readonly string? _profile;
    private readonly string _machineRoot;

    // profile is empty when Windows can't name the profile folder. No folder is the user's own
    // then.
    public PersonalInstall(RegistryRoot user, string profile, string machineRoot) {
      _entry = new UserInstallEntry(user);
      _profile = profile.Length > 0 ? Normalize(profile) : null;
      _machineRoot = Normalize(machineRoot);
    }

    public static bool SameRoot(string a, string b) {
      return Normalize(a).Equals(Normalize(b), StringComparison.OrdinalIgnoreCase);
    }

    // The install the entry names, or null when there is none that is usable.
    public InstalledCopy? Find() {
      return At(_entry.Location());
    }

    // The usable install in a folder that comes from the user's registry.
    public InstalledCopy? At(string? location) {
      try {
        if (location is null || !Path.IsPathFullyQualified(location)) {
          return null;
        }

        string root = Normalize(location);
        if (!IsOwnFolder(root)
            || File.Exists(Path.Join(root, ".portable"))
            || !InstallFiles.AreComplete(root)) {
          return null;
        }

        SemanticVersion? version = InstallManifest.VersionOf(root);
        return version is null ? null : new InstalledCopy(root, version);
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException
          or ArgumentException) {
        // Not a path, or one that can't be checked.
        return null;
      }
    }

    private static string Normalize(string path) {
      return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
    }

    // Other users can write to a folder outside the profile, or behind a link, and may have
    // installed into it too.
    private bool IsOwnFolder(string root) {
      if (_profile is null || SameRoot(root, _machineRoot) || SameRoot(root, _profile)
          || !AppLocation.IsInside(_profile, root)) {
        return false;
      }

      for (string? folder = root;
          folder is not null && !SameRoot(folder, _profile);
          folder = Path.GetDirectoryName(folder)) {
        if (File.GetAttributes(folder).HasFlag(FileAttributes.ReparsePoint)) {
          return false;
        }
      }

      return true;
    }
  }
}
