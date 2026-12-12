using System.Diagnostics;
using System.IO;
using System.Security;

namespace Navpaky.App.Updates {
  // Deletes this portable copy's data in its chosen location and its startup entry while keeping
  // the portable folder intact (owner decision D-d).
  internal static class PortableDataRemoval {
    private const int _defaultRetryAttempts = 10;
    private static readonly TimeSpan _defaultRetryDelay = TimeSpan.FromMilliseconds(200);

    public static IReadOnlyList<string> Execute(
        DataFolders data,
        string portableRoot,
        Action<string> removeStartupUnder,
        int retryAttempts = _defaultRetryAttempts,
        TimeSpan? retryDelay = null) {
      try {
        removeStartupUnder(portableRoot);
      } catch (Exception e) when (
          e is IOException or UnauthorizedAccessException or SecurityException) {
        Trace.WriteLine($"Navpaky could not clear its startup entry: {e.GetType().Name}");
      }

      TimeSpan delay = retryDelay ?? _defaultRetryDelay;
      var targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
        Path.TrimEndingDirectorySeparator(Path.GetFullPath(data.Settings)),
        Path.TrimEndingDirectorySeparator(Path.GetFullPath(data.Local)),
      };

      return [.. targets.Where(folder => !TryDeleteDirectory(folder, retryAttempts, delay))];
    }

    private static bool TryDeleteDirectory(string folder, int attempts, TimeSpan delay) {
      for (int i = 0; i < Math.Max(1, attempts) && Directory.Exists(folder); i++) {
        try {
          Directory.Delete(folder, recursive: true);
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
          if (i + 1 < attempts && delay > TimeSpan.Zero) {
            Thread.Sleep(delay);
          }
        }
      }

      return !Directory.Exists(folder);
    }
  }
}
