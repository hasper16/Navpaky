using System.IO;
using Navpaky.Core;

namespace Navpaky.Setup.Install {
  // The kept data the install hook moved aside for Start fresh (design D4 of add-install-wizard):
  // deleted once the install completed, put back exactly when it failed or a crashed run left it.
  internal static class FreshBackups {
    private const string _marker = ".fresh-";

    public static string Suffix(Guid attempt) {
      return $"{_marker}{attempt:N}";
    }

    public static void Discard(DataFolderPair data, Guid attempt) {
      foreach (string backup in BackupsOf(data, Suffix(attempt))) {
        Directory.Delete(backup, recursive: true);
      }
    }

    public static void Restore(DataFolderPair data, Guid attempt) {
      Restore(data, Suffix(attempt));
    }

    // Before the wizard looks for kept data, so a crash never loses it silently. A backup whose
    // install completed (its acknowledgement is still there) is deleted instead: putting it back
    // would replace data the user has had since.
    public static void RestoreLeftovers(DataFolderPair data) {
      IEnumerable<string> suffixes = new[] { data.Roaming, data.Local }
          .SelectMany(folder => Leftovers(folder))
          .Distinct(StringComparer.OrdinalIgnoreCase)
          .ToList();
      foreach (string suffix in suffixes) {
        string done = Path.Join(data.Local, "install-done-" + suffix[_marker.Length..]);
        if (File.Exists(done)) {
          foreach (string backup in BackupsOf(data, suffix)) {
            Directory.Delete(backup, recursive: true);
          }

          File.Delete(done);
        } else {
          Restore(data, suffix);
        }
      }
    }

    // Whether any attempt's backup is left, completed or not. When the folders can't be listed,
    // nobody knows, so it counts as one.
    public static bool AnyLeft(DataFolderPair data) {
      try {
        return Leftovers(data.Roaming).Count > 0 || Leftovers(data.Local).Count > 0;
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException
          or System.Security.SecurityException) {
        System.Diagnostics.Trace.WriteLine($"Backups not checked: {e.GetType().Name}");
        return true;
      }
    }

    // Safe to repeat after a failure: each backup stays whole until it is renamed. The hand-off
    // file goes with what the failed install wrote; nothing needs it any more.
    private static void Restore(DataFolderPair data, string suffix) {
      foreach (string folder in new[] { data.Roaming, data.Local }) {
        string backup = folder + suffix;
        if (!Directory.Exists(backup)) {
          continue;
        }

        if (Directory.Exists(folder)) {
          Directory.Delete(folder, recursive: true);
        }

        Directory.Move(backup, folder);
      }
    }

    private static IEnumerable<string> BackupsOf(DataFolderPair data, string suffix) {
      return new[] { data.Roaming + suffix, data.Local + suffix }.Where(Directory.Exists);
    }

    // The suffixes of backups that sit next to a data folder.
    private static List<string> Leftovers(string folder) {
      string? parent = Path.GetDirectoryName(folder);
      if (parent is null) {
        return [];
      }

      string prefix = Path.GetFileName(folder) + _marker;
      try {
        return [.. Directory.EnumerateDirectories(parent, prefix + "*")
            .Select(backup => Path.GetFileName(backup)[(prefix.Length - _marker.Length)..])];
      } catch (DirectoryNotFoundException) {
        // Directory.Exists would also say no for a folder that can't be read.
        return [];
      }
    }
  }
}
