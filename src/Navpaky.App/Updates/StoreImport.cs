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

    public bool ImportsAnything => _settings is not null || _words is not null;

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

    public void WriteTo(string storeSettings) {
      if (_settings is not null) {
        Directory.CreateDirectory(storeSettings);
        new SettingsStore(storeSettings).Save(_settings);
      }

      if (_words is not null) {
        Directory.CreateDirectory(storeSettings);
        new WordListsStore(storeSettings).Save(_words);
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
