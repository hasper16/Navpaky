using System.Diagnostics;
using System.IO;
using Navpaky.Core;
using Navpaky.Core.Words;

namespace Navpaky.App.Updates {
  // The Store copy's one-time import of the GitHub copy's settings and word lists (design D8).
  // Read parses them with the same loaders as a start, without writing; WriteTo runs once the
  // Store copy has stopped saving its own.
  internal sealed class StoreImport {
    private readonly Settings? _settings;
    private readonly WordListsDocument? _words;

    private StoreImport(
        Settings? settings, ImportResult settingsResult, WordListsDocument? words,
        ImportResult wordsResult) {
      _settings = settings;
      SettingsResult = settingsResult;
      _words = words;
      WordsResult = wordsResult;
    }

    public ImportResult SettingsResult { get; }

    public ImportResult WordsResult { get; }

    public bool ImportsSettings => _settings is not null;

    public bool ImportsWords => _words is not null;

    public bool ImportsAnything => ImportsSettings || ImportsWords;

    public static StoreImport Read(string githubSettings) {
      var settings = new SettingsStore(githubSettings);
      var words = new WordListsStore(githubSettings);
      Settings? readSettings = settings.Peek();
      WordListsDocument? readWords = words.Peek();
      return new StoreImport(
          readSettings,
          ResultOf(readSettings, settings.FilePath),
          readWords,
          ResultOf(readWords, words.FilePath));
    }

    // Each file is written on its own, so one failure keeps the other; returns the failed names.
    public IReadOnlyList<string> WriteTo(string storeSettings) {
      var failed = new List<string>();
      if (_settings is not null) {
        var store = new SettingsStore(storeSettings);
        Write(store.FilePath, () => store.Save(_settings), failed);
      }

      if (_words is not null) {
        var store = new WordListsStore(storeSettings);
        Write(store.FilePath, () => store.Save(_words), failed);
      }

      return failed;
    }

    private static void Write(string path, Action save, List<string> failed) {
      try {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        save();
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
        Trace.WriteLine($"Navpaky could not write an imported file: {e.GetType().Name}");
        failed.Add(Path.GetFileName(path));
      }
    }

    private static ImportResult ResultOf(object? read, string path) {
      if (read is not null) {
        return ImportResult.Imported;
      }

      return File.Exists(path) ? ImportResult.Invalid : ImportResult.Missing;
    }
  }
}
