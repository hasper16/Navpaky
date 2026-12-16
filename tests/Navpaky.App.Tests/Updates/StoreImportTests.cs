using System.IO;
using Navpaky.App.Updates;
using Navpaky.Core;
using Navpaky.Core.Words;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  public sealed class StoreImportTests : IDisposable {
    private static readonly DateTimeOffset _used = new(2026, 3, 4, 5, 6, 7, TimeSpan.Zero);

    private readonly string _root = Path.Join(Path.GetTempPath(), "navpaky-" + Guid.NewGuid());
    private readonly string _github;
    private readonly string _store;

    public StoreImportTests() {
      _github = Directory.CreateDirectory(Path.Join(_root, "Navpaky")).FullName;
      _store = Path.Join(_root, "RoamingState");
    }

    public void Dispose() {
      Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void ImportsBothFilesIntoTheStoreCopy() {
      new SettingsStore(_github).Save(new Settings(LaunchAtSignIn: false));
      new WordListsStore(_github).Save(Lists());

      StoreImport import = StoreImport.Read(_github);
      import.WriteTo(_store);

      Assert.Equal(ImportResult.Imported, import.SettingsResult);
      Assert.Equal(ImportResult.Imported, import.WordsResult);
      Assert.True(import.ImportsAnything);
      Assert.False(new SettingsStore(_store).Peek()!.LaunchAtSignIn);
      Assert.Equal("zorvek", new WordListsStore(_store).Peek()!.Protected.Single().Text);
    }

    [Fact]
    public void CorruptSettingsKeepTheStoreCopysOwnAndTheWordsStillCome() {
      File.WriteAllText(Path.Join(_github, "settings.json"), "{not json");
      new WordListsStore(_github).Save(Lists());
      Directory.CreateDirectory(_store);
      new SettingsStore(_store).Save(new Settings(LaunchAtSignIn: true));

      StoreImport import = StoreImport.Read(_github);
      import.WriteTo(_store);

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

      StoreImport import = StoreImport.Read(_github);
      IReadOnlyList<string> failed = import.WriteTo(_store);

      Assert.Equal(["settings.json"], failed);
      Assert.Equal("zorvek", new WordListsStore(_store).Peek()!.Protected.Single().Text);
    }

    [Fact]
    public void SaysWhichPartsItReplaces() {
      File.WriteAllText(Path.Join(_github, "settings.json"), "{not json");
      new WordListsStore(_github).Save(Lists());

      StoreImport import = StoreImport.Read(_github);

      Assert.False(import.ImportsSettings);
      Assert.True(import.ImportsWords);
      Assert.Empty(import.WriteTo(_store));
    }

    [Fact]
    public void MissingFilesImportNothing() {
      StoreImport import = StoreImport.Read(_github);
      import.WriteTo(_store);

      Assert.Equal(ImportResult.Missing, import.SettingsResult);
      Assert.Equal(ImportResult.Missing, import.WordsResult);
      Assert.False(import.ImportsAnything);
      Assert.False(Directory.Exists(_store));
    }

    [Fact]
    public void LeavesTheGitHubCopysFilesAsTheyWere() {
      File.WriteAllText(Path.Join(_github, "settings.json"), "{not json");
      new WordListsStore(_github).Save(Lists());
      string[] before = [.. Directory.GetFiles(_github).Select(File.ReadAllText)];

      StoreImport.Read(_github).WriteTo(_store);

      Assert.Equal(before, Directory.GetFiles(_github).Select(File.ReadAllText));
      Assert.Equal(2, Directory.GetFiles(_github).Length);
    }

    private static WordListsDocument Lists() {
      return new([new ProtectedWord("zorvek", WordSource.User, _used)], []);
    }
  }
}
