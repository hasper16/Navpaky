using System.Diagnostics.CodeAnalysis;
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

    // The folder of a per-user install that was removed, so its entry may go (design D1 of
    // tidy-install-leftovers). Only the profile is sure to be mounted, a link's target may be
    // offline, and Velopack's uninstall can't delete the updater it runs from.
    public bool IsGone(string? location) {
      try {
        if (location is null || !Path.IsPathFullyQualified(location)) {
          return false;
        }

        string root = Normalize(location);
        if (!IsUnderProfile(root) || Attributes(_profile) is not { } profile
            || !IsPlainFolder(profile)) {
          return false;
        }

        for (string? folder = Path.GetDirectoryName(root);
            folder is not null && !SameRoot(folder, _profile);
            folder = Path.GetDirectoryName(folder)) {
          if (Attributes(folder) is { } found && !IsPlainFolder(found)) {
            return false;
          }
        }

        return Attributes(root) switch {
          null => true,
          { } found when IsPlainFolder(found) => !HoldsApp(root),
          _ => false,
        };
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException
          or ArgumentException) {
        return false;
      }
    }

    private static string Normalize(string path) {
      return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
    }

    // Null when nothing is there; any other error is thrown.
    private static FileAttributes? Attributes(string path) {
      try {
        return File.GetAttributes(path);
      } catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException) {
        return null;
      }
    }

    private static bool IsPlainFolder(FileAttributes attributes) {
      return attributes.HasFlag(FileAttributes.Directory)
          && !attributes.HasFlag(FileAttributes.ReparsePoint);
    }

    // Listed rather than probed: File.Exists says false when the folder can't be read.
    private static bool HoldsApp(string root) {
      return Directory.EnumerateFileSystemEntries(root).Select(Path.GetFileName).Any(name =>
          name is not null
          && (name.Equals("Navpaky.exe", StringComparison.OrdinalIgnoreCase)
              || name.Equals("current", StringComparison.OrdinalIgnoreCase)));
    }

    // Other users can write to a folder outside the profile, or behind a link, and may have
    // installed into it too.
    private bool IsOwnFolder(string root) {
      if (!IsUnderProfile(root)) {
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

    [MemberNotNullWhen(true, nameof(_profile))]
    private bool IsUnderProfile(string root) {
      return _profile is not null && !SameRoot(root, _machineRoot) && !SameRoot(root, _profile)
          && AppLocation.IsInside(_profile, root);
    }
  }
}
