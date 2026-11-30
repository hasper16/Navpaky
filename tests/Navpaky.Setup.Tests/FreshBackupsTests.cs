using System.IO;
using Navpaky.Core;
using Navpaky.Setup.Install;
using Xunit;

namespace Navpaky.Setup.Tests {
  public sealed class FreshBackupsTests : IDisposable {
    private static readonly Guid _attempt = Guid.Parse("6f9619ff-8b86-d011-b42d-00c04fc964ff");

    private readonly string _root = Directory.CreateTempSubdirectory("navpaky-backups").FullName;
    private readonly DataFolderPair _data;

    public FreshBackupsTests() {
      _data = new DataFolderPair(
          Path.Join(_root, "Roaming", "Navpaky"), Path.Join(_root, "Local", "Navpaky"));
    }

    public void Dispose() {
      Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void DiscardingDeletesBothBackups() {
      MoveAsideLikeTheHook();

      FreshBackups.Discard(_data, _attempt);

      Assert.Empty(Directory.EnumerateDirectories(_root, "*.fresh-*", SearchOption.AllDirectories));
      Assert.Equal("new", File.ReadAllText(Path.Join(_data.Roaming, "settings.json")));
    }

    [Fact]
    public void RestoringPutsTheKeptDataBackExactly() {
      MoveAsideLikeTheHook();

      FreshBackups.Restore(_data, _attempt);

      Assert.Equal("kept", File.ReadAllText(Path.Join(_data.Roaming, "settings.json")));
      Assert.Equal("kept stats", File.ReadAllText(Path.Join(_data.Local, "stats.json")));
      Assert.Equal("old marker", File.ReadAllText(Path.Join(_data.Local, "install-id.txt")));
      Assert.False(File.Exists(Path.Join(_data.Local, "install-done-x")));
      Assert.False(File.Exists(Path.Join(_data.Local, InstallChoices.FileName)));
      Assert.Empty(Directory.EnumerateDirectories(_root, "*.fresh-*", SearchOption.AllDirectories));
    }

    // Until the local backup moves as a whole, it holds the only copy of every file.
    [Theory]
    [InlineData("a.txt")]
    [InlineData("z.txt")]
    public void RestoringAgainAfterAPartialFailurePutsEveryFileBack(string lockedFile) {
      MoveAsideLikeTheHook();
      string backup = _data.Local + FreshBackups.Suffix(_attempt);
      string[] kept = ["a.txt", "m.txt", "z.txt", Path.Join("logs", "n.txt")];
      foreach (string name in kept) {
        Write(Path.Join(backup, name), $"kept {name}");
      }

      using (File.Open(
          Path.Join(backup, lockedFile), FileMode.Open, FileAccess.Read, FileShare.None)) {
        Assert.ThrowsAny<IOException>(() => FreshBackups.Restore(_data, _attempt));
        Assert.All(kept, name => Assert.True(File.Exists(Path.Join(backup, name))));
      }

      FreshBackups.Restore(_data, _attempt);

      Assert.All(kept, name => Assert.Equal(
          $"kept {name}", File.ReadAllText(Path.Join(_data.Local, name))));
      Assert.Equal("kept stats", File.ReadAllText(Path.Join(_data.Local, "stats.json")));
      Assert.Equal("kept", File.ReadAllText(Path.Join(_data.Roaming, "settings.json")));
      Assert.False(Directory.Exists(backup));
    }

    // What the failed install wrote can be in use too; the backup must stay whole then.
    [Fact]
    public void ANewFileInUseLeavesTheBackupWhole() {
      MoveAsideLikeTheHook();
      using (File.Open(
          Path.Join(_data.Local, "install-id.txt"),
          FileMode.Open,
          FileAccess.Read,
          FileShare.None)) {
        Assert.ThrowsAny<IOException>(() => FreshBackups.Restore(_data, _attempt));
      }

      FreshBackups.RestoreLeftovers(_data);

      Assert.Equal("kept stats", File.ReadAllText(Path.Join(_data.Local, "stats.json")));
      Assert.Equal("old marker", File.ReadAllText(Path.Join(_data.Local, "install-id.txt")));
    }

    [Fact]
    public void WithoutABackupNoneIsLeft() {
      Assert.False(FreshBackups.AnyLeft(_data));

      Write(Path.Join(_data.Roaming, "settings.json"), "current");

      Assert.False(FreshBackups.AnyLeft(_data));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ABackupNextToEitherFolderIsLeft(bool roaming) {
      string folder = roaming ? _data.Roaming : _data.Local;
      Directory.CreateDirectory(folder + FreshBackups.Suffix(_attempt));

      Assert.True(FreshBackups.AnyLeft(_data));
    }

    // Nothing can be listed below a file, so nobody knows whether a backup is there.
    [Fact]
    public void ACheckThatFailsCountsAsABackup() {
      string file = Path.Join(_root, "file");
      File.WriteAllText(file, string.Empty);

      Assert.True(FreshBackups.AnyLeft(_data with { Local = Path.Join(file, "Navpaky") }));
    }

    [Fact]
    public void RestoringWithoutABackupChangesNothing() {
      Write(Path.Join(_data.Roaming, "settings.json"), "current");

      FreshBackups.Restore(_data, _attempt);

      Assert.Equal("current", File.ReadAllText(Path.Join(_data.Roaming, "settings.json")));
    }

    [Fact]
    public void ALeftoverFromACrashedRunIsRestored() {
      MoveAsideLikeTheHook();

      FreshBackups.RestoreLeftovers(_data);

      Assert.Equal("kept", File.ReadAllText(Path.Join(_data.Roaming, "settings.json")));
      Assert.Equal("kept stats", File.ReadAllText(Path.Join(_data.Local, "stats.json")));
      Assert.Empty(Directory.EnumerateDirectories(_root, "*.fresh-*", SearchOption.AllDirectories));
    }

    // The install completed (its acknowledgement is there) but deleting the backup failed: the
    // next start finishes the deletion instead of putting old data over newer.
    [Fact]
    public void ALeftoverOfACompletedInstallIsDiscarded() {
      MoveAsideLikeTheHook();
      Write(Path.Join(_data.Local, $"install-done-{_attempt:N}"), string.Empty);

      FreshBackups.RestoreLeftovers(_data);

      Assert.Equal("new", File.ReadAllText(Path.Join(_data.Roaming, "settings.json")));
      Assert.False(File.Exists(Path.Join(_data.Local, $"install-done-{_attempt:N}")));
      Assert.Empty(Directory.EnumerateDirectories(_root, "*.fresh-*", SearchOption.AllDirectories));
    }

    private static void Write(string path, string text) {
      Directory.CreateDirectory(Path.GetDirectoryName(path)!);
      File.WriteAllText(path, text);
    }

    // What InstallHook does for Start fresh, then what it writes afterwards.
    private void MoveAsideLikeTheHook() {
      string suffix = FreshBackups.Suffix(_attempt);
      Write(Path.Join(_data.Roaming + suffix, "settings.json"), "kept");
      Write(Path.Join(_data.Local + suffix, "stats.json"), "kept stats");
      Write(Path.Join(_data.Local + suffix, "install-id.txt"), "old marker");
      Write(Path.Join(_data.Roaming, "settings.json"), "new");
      Write(Path.Join(_data.Local, "install-id.txt"), "new marker");
      Write(Path.Join(_data.Local, "install-done-x"), string.Empty);
      Write(Path.Join(_data.Local, InstallChoices.FileName), "{}");
    }
  }
}
