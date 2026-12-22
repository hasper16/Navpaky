using System.Globalization;
using System.IO;
using Navpaky.App.ViewModels;
using Navpaky.Core.Languages;
using Navpaky.Core.Tests;
using Navpaky.Core.Words;
using Xunit;

namespace Navpaky.App.Tests.ViewModels {
  // Spec word-learning: export and import of the word lists, with real files.
  // One test switches the interface language of the process, so no other may run beside it.
  [Collection(nameof(Sta))]
  public sealed class WordTransferViewModelTests : IDisposable {
    private readonly string _folder = Directory.CreateTempSubdirectory("navpaky-words").FullName;
    private readonly string _filePath;
    private readonly ManualClock _clock = new();
    private readonly List<WordListsDocument> _imports = [];
    private WordListsDocument _lists = WordListsDocument.Empty;
    private bool _saved = true;

    public WordTransferViewModelTests() {
      _filePath = Path.Join(_folder, "words.json");
    }

    public void Dispose() {
      Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public async Task ExportedListsCanBeImported() {
      _lists = Lists("zorbit");
      WordTransferViewModel model = Model();

      await model.ExportAsync(_filePath);
      Assert.Equal(Strings.ExportSaved, model.Status);
      await model.ImportAsync(_filePath);

      Assert.Equal(["zorbit"], Assert.Single(_imports).Protected.Select(word => word.Text));
    }

    [Fact]
    public async Task ExportReplacesTheFileAndLeavesNothingElse() {
      await File.WriteAllTextAsync(_filePath, "old", TestContext.Current.CancellationToken);

      await Model().ExportAsync(_filePath);

      Assert.Equal([_filePath], Directory.GetFiles(_folder));
      Assert.Contains("version", await Read(_filePath), StringComparison.Ordinal);
    }

    [Fact]
    public async Task FailedExportKeepsTheOldFile() {
      await File.WriteAllTextAsync(_filePath, "old", TestContext.Current.CancellationToken);
      WordTransferViewModel model = Model();

      await using (new FileStream(_filePath, FileMode.Open, FileAccess.Read, FileShare.Read)) {
        await model.ExportAsync(_filePath);
      }

      Assert.Equal(Strings.ExportFailed, model.Status);
      Assert.Equal([_filePath], Directory.GetFiles(_folder));
      Assert.Equal("old", await Read(_filePath));
    }

    [Fact]
    public async Task ResultCountsWhatHappened() {
      await File.WriteAllTextAsync(
          _filePath,
          """{"version":1,"protected":[{"text":"zorbit"},{"text":"two words"}],"learned":[]}""",
          TestContext.Current.CancellationToken);
      WordTransferViewModel model = Model();

      await model.ImportAsync(_filePath);
      await model.FinishAsync(new WordImportResult(Added: 1, Present: 2, NoRoom: 3));

      Assert.Equal("Added: 1. Already there: 2. Not valid: 1. No room left for: 3.", model.Status);
    }

    [Fact]
    public async Task EachResultCountsTheRejectedWordsOfItsOwnFile() {
      string other = Path.Join(_folder, "other.json");
      await File.WriteAllTextAsync(
          _filePath,
          """{"version":1,"protected":[{"text":"two words"}],"learned":[]}""",
          TestContext.Current.CancellationToken);
      await File.WriteAllTextAsync(
          other,
          """{"version":1,"protected":[{"text":""},{"text":"a b"}],"learned":[]}""",
          TestContext.Current.CancellationToken);
      WordTransferViewModel model = Model();

      await model.ImportAsync(_filePath);
      await model.ImportAsync(other);
      await model.FinishAsync(default);
      string first = model.Status;
      await model.FinishAsync(default);

      Assert.Equal(("Added: 0. Not valid: 1.", "Added: 0. Not valid: 2."), (first, model.Status));
    }

    // The words of an import that could not be saved are already there the next time.
    [Fact]
    public async Task RepeatedImportStillSaysTheWordsAreNotSaved() {
      _saved = false;
      await Model().ExportAsync(_filePath);
      WordTransferViewModel model = Model();

      await model.ImportAsync(_filePath);
      await model.FinishAsync(new WordImportResult(Added: 0, Present: 1, NoRoom: 0));

      Assert.Equal(
          $"Added: 0. Already there: 1. {Strings.WordsNotSaved}", model.Status);
    }

    [Fact]
    public async Task PartsWithNothingToCountAreLeftOut() {
      await Model().ExportAsync(_filePath);
      WordTransferViewModel model = Model();

      await model.ImportAsync(_filePath);
      await model.FinishAsync(new WordImportResult(Added: 0, Present: 0, NoRoom: 0));

      Assert.Equal("Added: 0.", model.Status);
    }

    [Fact]
    public async Task ImportThatCouldNotBeSavedSaysSo() {
      _saved = false;
      await Model().ExportAsync(_filePath);
      WordTransferViewModel model = Model();

      await model.ImportAsync(_filePath);
      await model.FinishAsync(new WordImportResult(Added: 1, Present: 0, NoRoom: 0));

      Assert.Equal($"Added: 1. {Strings.WordsNotSaved}", model.Status);
    }

    [Fact]
    public async Task BadFileImportsNothing() {
      await File.WriteAllTextAsync(
          _filePath,
          """{"version":1,"protected":[{"text":"zorbit"},""",
          TestContext.Current.CancellationToken);
      WordTransferViewModel model = Model();

      await model.ImportAsync(_filePath);

      Assert.Equal(Strings.WordsImportRefused, model.Status);
      Assert.Empty(_imports);
    }

    [Fact]
    public async Task MissingFileImportsNothing() {
      WordTransferViewModel model = Model();

      await model.ImportAsync(_filePath);

      Assert.Equal(Strings.WordsImportUnreadable, model.Status);
      Assert.Empty(_imports);
    }

    [Fact]
    public async Task WithoutTheStoredListsNothingIsTransferred() {
      WordTransferViewModel model = Model(available: false);

      Assert.False(model.CheckAvailable());
      await model.ExportAsync(_filePath);
      await model.ImportAsync(_filePath);

      Assert.Equal(Strings.WordsUnavailable, model.Status);
      Assert.Empty(Directory.GetFiles(_folder));
      Assert.Empty(_imports);
    }

    [Fact]
    public async Task StatusFollowsTheInterfaceLanguage() {
      WordTransferViewModel model = Model();
      await model.ImportAsync(_filePath);
      CultureInfo? before = Strings.Culture;
      try {
        Strings.Culture = CultureInfo.GetCultureInfo("de");
        Assert.StartsWith("Die Datei", model.Status, StringComparison.Ordinal);
      } finally {
        Strings.Culture = before;
      }
    }

    private static Task<string> Read(string path) {
      return File.ReadAllTextAsync(path, TestContext.Current.CancellationToken);
    }

    private static WordListsDocument Lists(string word) {
      DateTimeOffset used = DateTimeOffset.UnixEpoch;
      return new WordListsDocument(
          [new ProtectedWord(word, WordSource.User, used)],
          [new LearnedWord(word, Language.English, WordSource.Auto, used)]);
    }

    private WordTransferViewModel Model(bool available = true) {
      return new WordTransferViewModel(() => _lists, _imports.Add, () => _saved, _clock) {
        IsAvailable = available,
      };
    }
  }
}
