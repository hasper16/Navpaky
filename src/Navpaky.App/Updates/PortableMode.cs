using System.IO;

namespace Navpaky.App.Updates {
  // Detects Velopack's portable root (.portable + Update.exe) and probes whether in-place writes
  // and updates are permitted (design D1 of add-portable-zip).
  internal static class PortableMode {
    public const string MarkerFileName = ".portable";

    public static bool IsPortableRoot(string root) {
      return !string.IsNullOrEmpty(root)
          && File.Exists(Path.Join(root, MarkerFileName))
          && File.Exists(Path.Join(root, "Update.exe"));
    }

    // Probes the portable root, current\, and packages\ (when present), because Velopack falls
    // back to LocalAppData instead of failing when the root is read-only, while Update.exe stages
    // downloads in packages\ and replaces current\ in place.
    public static bool IsWritable(string root) {
      if (!CanWriteDirectory(root)) {
        return false;
      }

      string current = Path.Join(root, "current");
      if (Directory.Exists(current) && !CanWriteDirectory(current)) {
        return false;
      }

      string packages = Path.Join(root, "packages");
      return !Directory.Exists(packages) || CanWriteDirectory(packages);
    }

    public static bool CanWriteOrCreateDirectory(string directory) {
      if (File.Exists(directory)) {
        return false;
      }

      if (Directory.Exists(directory)) {
        return CanWriteDirectory(directory);
      }

      string? parent = Path.GetDirectoryName(
          Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory)));
      return parent is not null && CanWriteDirectory(parent);
    }

    private static bool CanWriteDirectory(string directory) {
      if (!Directory.Exists(directory)) {
        return false;
      }

      try {
        using var probe = new FileStream(
            Path.Join(directory, $".navpaky-probe-{Guid.NewGuid():N}"),
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            1,
            FileOptions.DeleteOnClose);
        return true;
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
        return false;
      }
    }
  }
}
