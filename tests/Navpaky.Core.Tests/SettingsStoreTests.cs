using Xunit;

namespace Navpaky.Core.Tests {
  public sealed class SettingsStoreTests : IDisposable {
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("navpaky-settings-");
    private readonly string _folder;

    public SettingsStoreTests() {
      // A fresh user has no Navpaky folder yet, so the store must create it.
      _folder = Path.Join(_root.FullName, "Navpaky");
    }

    public void Dispose() {
      _root.Delete(recursive: true);
    }

    [Fact]
    public void MissingFileGivesDefaultsAndCreatesTheFile() {
      var store = new SettingsStore(_folder);

      Settings settings = store.Load();

      Assert.Equal(new Settings(), settings);
      Assert.True(File.Exists(store.FilePath));
    }

    [Fact]
    public void ChangedValueSurvivesReload() {
      new SettingsStore(_folder).Save(new Settings { AutoCorrectionEnabled = false });

      Settings reloaded = new SettingsStore(_folder).Load();

      Assert.False(reloaded.AutoCorrectionEnabled);
    }

    [Theory]
    [InlineData("{ \"autoCorrectionEnabled\": fals")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{ \"autoCorrectionEnabled\": \"maybe\" }")]
    public void CorruptFileGivesDefaultsAndKeepsItAsBackup(string corruptJson) {
      var store = new SettingsStore(_folder);
      Directory.CreateDirectory(_folder);
      File.WriteAllText(store.FilePath, corruptJson);

      Settings settings = store.Load();

      Assert.Equal(new Settings(), settings);
      Assert.Equal(corruptJson, File.ReadAllText(store.FilePath + ".bak"));
    }

    [Fact(
        Skip = Only.WindowsFiles,
        SkipUnless = nameof(Only.OnWindows),
        SkipType = typeof(Only))]
    public void CorruptFileIsKeptWhenTheUsualBackupIsLocked() {
      var store = new SettingsStore(_folder);
      Directory.CreateDirectory(_folder);
      File.WriteAllText(store.FilePath, "{ broken");
      string lockedBackup = store.FilePath + ".bak";
      File.WriteAllText(lockedBackup, "older backup");

      Settings settings;
      using (File.Open(lockedBackup, FileMode.Open, FileAccess.Read, FileShare.None)) {
        settings = store.Load();
      }

      Assert.Equal(new Settings(), settings);
      Assert.Equal("older backup", File.ReadAllText(lockedBackup));
      string kept = Assert.Single(Directory.GetFiles(_folder, "settings.json.*.bak"));
      Assert.Equal("{ broken", File.ReadAllText(kept));
    }

    [Fact]
    public void UnknownFieldsAreIgnored() {
      Settings settings =
          LoadFrom("{ \"autoCorrectionEnabled\": false, \"futureField\": [1, 2] }");

      Assert.False(settings.AutoCorrectionEnabled);
      Assert.False(File.Exists(Path.Join(_folder, "settings.json.bak")));
    }

    [Fact]
    public void MissingFieldsGetDefaults() {
      Settings settings = LoadFrom("{ \"version\": 1 }");

      Assert.True(settings.AutoCorrectionEnabled);
      Assert.False(File.Exists(Path.Join(_folder, "settings.json.bak")));
    }

    [Fact]
    public void PeekReadsTheStoredSettingsWithoutWriting() {
      new SettingsStore(_folder).Save(new Settings { AutoCorrectionEnabled = false });

      Settings? peeked = new SettingsStore(_folder).Peek();

      Assert.False(peeked?.AutoCorrectionEnabled);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("{ not json")]
    public void PeekLeavesAMissingOrCorruptFileAsItIs(string? json) {
      var store = new SettingsStore(_folder);
      Directory.CreateDirectory(_folder);
      if (json is not null) {
        File.WriteAllText(store.FilePath, json);
      }

      Assert.Null(store.Peek());
      string[] expected = json is null ? [] : ["settings.json"];
      Assert.Equal(expected, Directory.GetFiles(_folder).Select(Path.GetFileName));
    }

    private Settings LoadFrom(string json) {
      var store = new SettingsStore(_folder);
      Directory.CreateDirectory(_folder);
      File.WriteAllText(store.FilePath, json);
      return store.Load();
    }
  }
}
