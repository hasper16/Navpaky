using System.IO;
using Navpaky.App.Updates;
using Navpaky.Core;
using Navpaky.Core.Statistics;
using Navpaky.Core.Words;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  public sealed class StoreImportTests : IDisposable {
    private static readonly DateTimeOffset _used = new(2026, 3, 4, 5, 6, 7, TimeSpan.Zero);
    private static readonly DateOnly _monday = new(2026, 11, 16);

    private readonly string _root = Path.Join(Path.GetTempPath(), "navpaky-" + Guid.NewGuid());
    private readonly string _github;
    private readonly string _store;
    private readonly string _githubLocal;
    private readonly string _storeLocal;

    public StoreImportTests() {
      _github = Directory.CreateDirectory(Path.Join(_root, "Navpaky")).FullName;
      _store = Path.Join(_root, "RoamingState");
      _githubLocal = Path.Join(_root, "Local", "Navpaky");
      _storeLocal = Path.Join(_root, "LocalState");
    }

    public void Dispose() {
      Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void ImportsBothFilesIntoTheStoreCopy() {
      new SettingsStore(_github).Save(new Settings(LaunchAtSignIn: false));
      new WordListsStore(_github).Save(Lists());

      StoreImport import = StoreImport.Read(_github, _githubLocal);
      import.WriteTo(_store, _storeLocal);

      Assert.Equal(ImportResult.Imported, import.SettingsResult);
      Assert.Equal(ImportResult.Imported, import.WordsResult);
      Assert.True(import.ImportsAnything);
      Assert.False(new SettingsStore(_store).Peek()!.LaunchAtSignIn);
      Assert.Equal("zorvek", new WordListsStore(_store).Peek()!.Protected.Single().Text);
    }

    // Spec telemetry "Old consent through the Store import".
    [Fact]
    public void ConsentGivenInVersion1StaysBehind() {
      File.WriteAllText(
          Path.Join(_github, "settings.json"),
          """
          {
            "launchAtSignIn": true,
            "diagnosticsConsent": { "crashReports": true, "usageDigest": true }
          }
          """);

      StoreImport.Read(_github, _githubLocal).WriteTo(_store, _storeLocal);

      Settings imported = new SettingsStore(_store).Peek()!;
      Assert.True(imported.LaunchAtSignIn);
      Assert.Equal(DiagnosticsConsent.All(false), imported.DiagnosticsConsent);
    }

    [Fact]
    public void CorruptSettingsKeepTheStoreCopysOwnAndTheWordsStillCome() {
      File.WriteAllText(Path.Join(_github, "settings.json"), "{not json");
      new WordListsStore(_github).Save(Lists());
      Directory.CreateDirectory(_store);
      new SettingsStore(_store).Save(new Settings(LaunchAtSignIn: true));

      StoreImport import = StoreImport.Read(_github, _githubLocal);
      import.WriteTo(_store, _storeLocal);

      Assert.Equal(ImportResult.Invalid, import.SettingsResult);
      Assert.Equal(ImportResult.Imported, import.WordsResult);
      Assert.True(new SettingsStore(_store).Peek()!.LaunchAtSignIn);
      Assert.NotNull(new WordListsStore(_store).Peek());
    }

    [Fact]
    public void AFailedWriteStillWritesTheOtherFileAndIsNamed() {
      new SettingsStore(_github).Save(new Settings(LaunchAtSignIn: false));
      new WordListsStore(_github).Save(Lists());
      Directory.CreateDirectory(Path.Join(_store, "settings.json"));

      StoreImport import = StoreImport.Read(_github, _githubLocal);
      IReadOnlyList<string> failed = import.WriteTo(_store, _storeLocal);

      Assert.Equal(["settings.json"], failed);
      Assert.Equal("zorvek", new WordListsStore(_store).Peek()!.Protected.Single().Text);
    }

    [Fact]
    public void SaysWhichPartsItReplaces() {
      File.WriteAllText(Path.Join(_github, "settings.json"), "{not json");
      new WordListsStore(_github).Save(Lists());

      StoreImport import = StoreImport.Read(_github, _githubLocal);

      Assert.False(import.ImportsSettings);
      Assert.True(import.ImportsWords);
      Assert.Empty(import.WriteTo(_store, _storeLocal));
    }

    [Fact]
    public void MissingFilesImportNothing() {
      StoreImport import = StoreImport.Read(_github, _githubLocal);
      import.WriteTo(_store, _storeLocal);

      Assert.Equal(ImportResult.Missing, import.SettingsResult);
      Assert.Equal(ImportResult.Missing, import.WordsResult);
      Assert.Equal(ImportResult.Missing, import.StatisticsResult);
      Assert.False(import.ImportsAnything);
      Assert.False(Directory.Exists(_store));
      Assert.False(Directory.Exists(_storeLocal));
    }

    [Fact]
    public void LeavesTheGitHubCopysFilesAsTheyWere() {
      File.WriteAllText(Path.Join(_github, "settings.json"), "{not json");
      new WordListsStore(_github).Save(Lists());
      string[] before = [.. Directory.GetFiles(_github).Select(File.ReadAllText)];

      StoreImport.Read(_github, _githubLocal).WriteTo(_store, _storeLocal);

      Assert.Equal(before, Directory.GetFiles(_github).Select(File.ReadAllText));
      Assert.Equal(2, Directory.GetFiles(_github).Length);
    }

    // Design D5 of close-release-followups: missing days come over, a day both copies counted
    // keeps the Store copy's counters, and a repeat import changes nothing.
    [Fact]
    public void BringsTheGitHubCopysDaysWithoutOverwritingTheStoreCopysOwn() {
      new StatsStore(_githubLocal).Save(
          new StatsDocument([Day(_monday, 5), Day(_monday.AddDays(1), 7)]));
      new StatsStore(_storeLocal).Save(new StatsDocument([Day(_monday.AddDays(1), 1)]));

      StoreImport import = StoreImport.Read(_github, _githubLocal);
      Assert.Empty(import.WriteTo(_store, _storeLocal));
      Assert.Empty(StoreImport.Read(_github, _githubLocal).WriteTo(_store, _storeLocal));

      Assert.Equal(ImportResult.Imported, import.StatisticsResult);
      Assert.True(import.ImportsAnything);
      Assert.Equal(
          [(_monday, 5L), (_monday.AddDays(1), 1L)],
          new StatsStore(_storeLocal).Load().Days
              .Select(day => (day.Day, day.Count(StatCounter.Undos))));
    }

    [Fact]
    public void StatisticsAloneAreAnImport() {
      new StatsStore(_githubLocal).Save(new StatsDocument([Day(_monday, 2)]));

      StoreImport import = StoreImport.Read(_github, _githubLocal);
      import.WriteTo(_store, _storeLocal);

      Assert.True(import.ImportsAnything);
      Assert.Equal(2, new StatsStore(_storeLocal).Load().Days.Single().Count(StatCounter.Undos));
    }

    [Fact]
    public void CorruptStatisticsKeepTheStoreCopysOwnAndTheGitHubFileAsItWas() {
      Directory.CreateDirectory(_githubLocal);
      string github = Path.Join(_githubLocal, "stats.json");
      File.WriteAllText(github, "{not json");
      new StatsStore(_storeLocal).Save(new StatsDocument([Day(_monday, 1)]));

      StoreImport import = StoreImport.Read(_github, _githubLocal);
      import.WriteTo(_store, _storeLocal);

      Assert.Equal(ImportResult.Invalid, import.StatisticsResult);
      Assert.False(import.ImportsAnything);
      Assert.Equal("{not json", File.ReadAllText(github));
      Assert.Single(Directory.GetFiles(_githubLocal));
      Assert.Equal(1, new StatsStore(_storeLocal).Load().Days.Single().Count(StatCounter.Undos));
    }

    [Fact]
    public void AFailedStatisticsWriteIsNamed() {
      new StatsStore(_githubLocal).Save(new StatsDocument([Day(_monday, 2)]));
      Directory.CreateDirectory(Path.Join(_storeLocal, "stats.json"));

      IReadOnlyList<string> failed =
          StoreImport.Read(_github, _githubLocal).WriteTo(_store, _storeLocal);

      Assert.Equal(["stats.json"], failed);
    }

    private static DayStats Day(DateOnly day, int undos) {
      DayStats stats = DayStats.Empty(day);
      for (int i = 0; i < undos; i++) {
        stats = stats.Add(StatCounter.Undos);
      }

      return stats;
    }

    private static WordListsDocument Lists() {
      return new([new ProtectedWord("zorvek", WordSource.User, _used)], []);
    }
  }
}
