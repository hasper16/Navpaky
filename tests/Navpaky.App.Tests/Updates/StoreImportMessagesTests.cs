using System.Diagnostics;
using System.Globalization;
using System.IO;
using Navpaky.App.Updates;
using Navpaky.Core;
using Navpaky.Core.Statistics;
using Navpaky.Core.Words;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  // What the user is told when only a part of the Store copy's import works
  // (close-1-0-followups, design D2).
  public sealed class StoreImportMessagesTests : IDisposable {
    private const string _word = "zorvek";

    // The folder holds the invented Word too, so a message with a path in it is caught.
    private readonly string _root =
        Path.Join(Path.GetTempPath(), $"navpaky-{_word}-{Guid.NewGuid()}");

    private readonly string _installer;
    private readonly string _store;

    public StoreImportMessagesTests() {
      _installer = Directory.CreateDirectory(Path.Join(_root, "Navpaky")).FullName;
      _store = Path.Join(_root, "LocalCache");
      new SettingsStore(_installer).Save(new Settings());
      new WordListsStore(_installer).Save(new WordListsDocument(
          [new ProtectedWord(_word, WordSource.User, DateTimeOffset.UnixEpoch)], []));
      new StatsStore(_installer).Save(
          new StatsDocument([DayStats.Empty(new DateOnly(2026, 11, 16)).Add(StatCounter.Undos)]));
    }

    public static TheoryData<string, string> UnreadableContents => new() {
      { "settings.json", string.Empty },
      { "settings.json", "null" },
      { "settings.json", $"{{\"{_word}" },
      { "settings.json", $"[\"{_word}\"]" },
      { "words.json", string.Empty },
      { "words.json", "null" },
      { "words.json", $"{{\"{_word}" },
      { "words.json", $"{{\"version\":2,\"protected\":[\"{_word}\"]}}" },
      { "words.json", $"{{\"version\":2,\"protected\":[],\"learned\":[]}}" },
      { "stats.json", string.Empty },
      { "stats.json", "null" },
      { "stats.json", $"{{\"{_word}" },
      { "stats.json", "{\"version\":2,\"days\":[]}" },
      { "stats.json", "{\"version\":1,\"days\":[null]}" },
    };

    public void Dispose() {
      Directory.Delete(_root, recursive: true);
    }

    [Theory]
    [MemberData(nameof(UnreadableContents))]
    public void OnlyThePartThatIsNotValidIsNamed(string file, string content) {
      File.WriteAllText(Path.Join(_installer, file), content);

      Assert.Equal(NotBrought(file), StoreConflictTexts.NotImported(Read()));
    }

    [Theory]
    [InlineData("settings.json")]
    [InlineData("words.json")]
    [InlineData("stats.json")]
    public void OnlyThePartThatIsLockedIsNamed(string file) {
      using FileStream locked = File.Open(
          Path.Join(_installer, file), FileMode.Open, FileAccess.Read, FileShare.None);

      Assert.Equal(NotBrought(file), StoreConflictTexts.NotImported(Read()));
    }

    [Fact]
    public void AWholeImportGivesNoMessage() {
      StoreImport import = Read();

      Assert.Null(StoreConflictTexts.NotImported(import));
      Assert.Null(StoreConflictTexts.NotWritten([], import.WriteTo(_store, _store)));
    }

    [Theory]
    [InlineData("settings.json")]
    [InlineData("words.json")]
    [InlineData("stats.json")]
    public void AFileThatCannotBeWrittenIsNamed(string file) {
      Block(file);

      string? text = StoreConflictTexts.NotWritten([], Read().WriteTo(_store, _store));

      Assert.Equal(
          $"Navpaky couldn't save {file} from the installer copy, so keep the installer copy for "
              + "now. Navpaky offers the move again after it starts.",
          text);
    }

    [Fact]
    public void EveryFileThatCannotBeWrittenIsNamed() {
      Block("settings.json");
      Block("words.json");
      Block("stats.json");

      string? text = StoreConflictTexts.NotWritten([], Read().WriteTo(_store, _store));

      Assert.Contains("couldn't save settings.json, words.json, stats.json from", text);
    }

    // The Store copy had stopped, but nothing of the installer copy was written.
    [Fact]
    public void OwnDataThatCannotBeSavedAfterTheStopIsNotCalledTheInstallerCopys() {
      Assert.Equal(
          "Navpaky couldn't save words.json, stats.json, so it didn't move anything yet. Keep the "
              + "installer copy for now; Navpaky offers the move again the next time it starts.",
          StoreConflictTexts.NotWritten(["words.json", "stats.json"], []));
    }

    [Fact]
    public void OwnDataThatCannotBeSavedBeforeTheStopIsNamed() {
      Assert.Equal(
          "Navpaky couldn't save words.json, so it didn't move anything yet. Keep the installer "
              + "copy for now; Navpaky offers the move again the next time it starts.",
          StoreConflictTexts.NotSaved("words.json"));
    }

    [Fact]
    public void NoMessageOrLogLineHoldsAWordOrAPath() {
      using var log = new StringWriter(CultureInfo.InvariantCulture);
      using var listener = new TextWriterTraceListener(TextWriter.Synchronized(log));
      string? notWritten;
      string? notImported;
      Trace.Listeners.Add(listener);
      try {
        Block("settings.json");
        Block("words.json");
        Block("stats.json");
        notWritten = StoreConflictTexts.NotWritten([], Read().WriteTo(_store, _store));
        foreach (string file in new[] { "settings.json", "words.json", "stats.json" }) {
          File.WriteAllText(Path.Join(_installer, file), $"{{\"{_word}");
        }

        notImported = StoreConflictTexts.NotImported(Read());
      } finally {
        Trace.Listeners.Remove(listener);
      }

      listener.Flush();
      Assert.NotNull(notWritten);
      Assert.NotNull(notImported);
      Assert.Contains("could not write an imported file", log.ToString());
      Assert.DoesNotContain(
          _word, notWritten + notImported + log, StringComparison.OrdinalIgnoreCase);
    }

    private static string NotBrought(string file) {
      return file switch {
        "settings.json" => Strings.StoreImportSettingsNotBrought,
        "words.json" => Strings.StoreImportWordsNotBrought,
        _ => Strings.StoreImportStatisticsNotBrought,
      };
    }

    private StoreImport Read() {
      return StoreImport.Read(_installer, _installer);
    }

    // A folder in the file's place can't be replaced by the write.
    private void Block(string file) {
      Directory.CreateDirectory(Path.Join(_store, file));
    }
  }
}
