using System.IO;
using System.Text;

namespace Navpaky.App.Updates {
  // Persists the portable copy's chosen data location next to Navpaky.exe (outside current\, so
  // updates preserve it) and tracks the one-time notice for read-only portable folders.
  internal static class PortableStorage {
    public const string ChoiceFileName = "portable-data-location.txt";
    public const string DataFolderName = "data";
    public const string ReadOnlyNoticeFileName = "portable-readonly-notice.txt";
    public const string DataNoticeFileName = "portable-data-notice.txt";

    private const string _profileValue = "profile";
    private const string _besideValue = "beside";

    public static PortableDataChoice? ReadChoice(string portableRoot) {
      string path = Path.Join(portableRoot, ChoiceFileName);
      try {
        if (!File.Exists(path)) {
          return null;
        }

        string value = File.ReadAllText(path, Encoding.UTF8).Trim();
        if (value.Equals(_profileValue, StringComparison.OrdinalIgnoreCase)) {
          return PortableDataChoice.Profile;
        }

        return value.Equals(_besideValue, StringComparison.OrdinalIgnoreCase)
            ? PortableDataChoice.Beside
            : null;
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
        return null;
      }
    }

    public static void WriteChoice(string portableRoot, PortableDataChoice choice) {
      string path = Path.Join(portableRoot, ChoiceFileName);
      string temp = $"{path}.{Guid.NewGuid():N}.tmp";
      string value = choice == PortableDataChoice.Beside ? _besideValue : _profileValue;
      try {
        using (var stream = File.Create(temp)) {
          stream.Write(Encoding.UTF8.GetBytes(value));
          stream.Flush(flushToDisk: true);
        }

        File.Move(temp, path, overwrite: true);
      } catch {
        try {
          File.Delete(temp);
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
          // Best-effort cleanup of the temporary marker file.
        }

        throw;
      }
    }

    public static DataFolders ResolveDataFolders(
        PortableDataChoice choice, string portableRoot, string appData, string localAppData) {
      return choice == PortableDataChoice.Beside
          ? DataFolders.PortableBeside(portableRoot)
          : DataFolders.Resolve(appData, localAppData, locator: null);
    }

    // Each fallback cause has its own marker, so the read-only root notice does not hide the
    // data-folder one.
    public static bool ShouldShowReadOnlyNotice(string localDataFolder, bool dataFolderOnly) {
      return !File.Exists(Path.Join(localDataFolder, NoticeFileName(dataFolderOnly)));
    }

    public static void MarkReadOnlyNoticeShown(string localDataFolder, bool dataFolderOnly) {
      try {
        Directory.CreateDirectory(localDataFolder);
        File.WriteAllText(Path.Join(localDataFolder, NoticeFileName(dataFolderOnly)), string.Empty);
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
        // Non-fatal: failing to write the marker at worst shows the notice again later.
      }
    }

    private static string NoticeFileName(bool dataFolderOnly) {
      return dataFolderOnly ? DataNoticeFileName : ReadOnlyNoticeFileName;
    }
  }
}
