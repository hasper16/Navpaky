using System.IO;
using Navpaky.Setup.Install;
using Xunit;

namespace Navpaky.Setup.Tests {
  public sealed class StoreSettingsKeepTests : IDisposable {
    private readonly string _root = Path.Join(Path.GetTempPath(), "navpaky-" + Guid.NewGuid());
    private readonly string _store;
    private readonly string _settings;

    public StoreSettingsKeepTests() {
      _store = Path.Join(_root, "RoamingState");
      _settings = Path.Join(_root, "Roaming", "Navpaky");
      Directory.CreateDirectory(_store);
    }

    public void Dispose() {
      Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void CopiesSettingsAndWordListsUnchanged() {
      File.WriteAllText(Path.Join(_store, "settings.json"), "{\"invented\":1}");
      File.WriteAllText(Path.Join(_store, "words.json"), "{\"learned\":[\"zorvek\"]}");
      File.WriteAllText(Path.Join(_store, "stats.json"), "{}");

      IReadOnlyList<string> notCopied = StoreSettingsKeep.Copy(_store, _settings);

      Assert.Empty(notCopied);
      Assert.Equal("{\"invented\":1}", File.ReadAllText(Path.Join(_settings, "settings.json")));
      Assert.Equal(
          "{\"learned\":[\"zorvek\"]}", File.ReadAllText(Path.Join(_settings, "words.json")));
      Assert.False(File.Exists(Path.Join(_settings, "stats.json")));
    }

    [Fact]
    public void LeavesAnExistingFileAndNamesIt() {
      File.WriteAllText(Path.Join(_store, "settings.json"), "{\"from\":\"store\"}");
      File.WriteAllText(Path.Join(_store, "words.json"), "{}");
      Directory.CreateDirectory(_settings);
      File.WriteAllText(Path.Join(_settings, "settings.json"), "{\"from\":\"github\"}");

      IReadOnlyList<string> notCopied = StoreSettingsKeep.Copy(_store, _settings);

      Assert.Equal(["settings.json"], notCopied);
      Assert.Equal(
          "{\"from\":\"github\"}", File.ReadAllText(Path.Join(_settings, "settings.json")));
      Assert.True(File.Exists(Path.Join(_settings, "words.json")));
    }

    [Fact]
    public void MissingSourceFilesAreNotAnError() {
      IReadOnlyList<string> notCopied = StoreSettingsKeep.Copy(_store, _settings);

      Assert.Empty(notCopied);
      Assert.False(File.Exists(Path.Join(_settings, "settings.json")));
    }
  }
}
