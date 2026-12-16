using System.IO;

namespace Navpaky.Setup.Install {
  // Before the user removes the Store copy, which deletes its data, its settings and word lists
  // are copied byte for byte to where a later install finds kept data (spec install-wizard,
  // "Keep the Store copy's settings"). Welcome back already handles a file it can't read.
  internal static class StoreSettingsKeep {
    private static readonly string[] _files = ["settings.json", "words.json"];

    // Returns the names of files left alone because one already exists in the target.
    public static IReadOnlyList<string> Copy(string storeSettings, string settings) {
      List<string> notCopied = [];
      foreach (string name in _files) {
        string source = Path.Join(storeSettings, name);
        if (!File.Exists(source)) {
          continue;
        }

        string target = Path.Join(settings, name);
        if (File.Exists(target)) {
          notCopied.Add(name);
          continue;
        }

        Directory.CreateDirectory(settings);
        File.Copy(source, target, overwrite: false);
      }

      return notCopied;
    }
  }
}
