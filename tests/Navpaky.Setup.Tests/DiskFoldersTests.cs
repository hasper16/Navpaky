using System.IO;
using Navpaky.Setup.Install;
using Xunit;

namespace Navpaky.Setup.Tests {
  public sealed class DiskFoldersTests : IDisposable {
    private readonly string _root = Directory.CreateTempSubdirectory("navpaky-disk").FullName;
    private readonly DiskFolders _disk = new();

    public void Dispose() {
      Directory.Delete(_root, recursive: true);
    }

    // Task 1.3 of warn-reinstall-extra-files.
    [Fact]
    public void EntriesAreTheTopLevelNames() {
      File.WriteAllText(Path.Join(_root, "notes.txt"), string.Empty);
      Directory.CreateDirectory(Path.Join(_root, "backup", "deeper"));

      Assert.Equal(["backup", "notes.txt"], _disk.Entries(_root)!.Order());
    }

    // Design D2 of tidy-install-leftovers: only a real folder counts as Velopack's packages.
    [Fact]
    public void OnlyAPlainFolderIsAFolder() {
      Directory.CreateDirectory(Path.Join(_root, "packages"));
      File.WriteAllText(Path.Join(_root, "notes.txt"), string.Empty);

      Assert.True(_disk.IsFolder(Path.Join(_root, "packages")));
      Assert.False(_disk.IsFolder(Path.Join(_root, "notes.txt")));
      Assert.False(_disk.IsFolder(Path.Join(_root, "missing")));
      Assert.False(_disk.IsFolder("C:\\Invented\0"));
    }

    [Fact]
    public void AFolderThatCannotBeListedHasNoEntries() {
      Assert.Null(_disk.Entries(Path.Join(_root, "missing")));
    }

    [Fact]
    public void AMissingFolderIsWritableThroughItsParentAndLeavesNoProbe() {
      Assert.True(_disk.CanWrite(Path.Join(_root, "Tools", "Navpaky")));
      Assert.Empty(Directory.EnumerateFileSystemEntries(_root));
    }

    [Fact]
    public void AFolderWithAFileHasEntries() {
      File.WriteAllText(Path.Join(_root, "keep-me.txt"), string.Empty);

      Assert.True(_disk.HasEntries(_root));
      Assert.False(_disk.HasEntries(Path.Join(_root, "missing")));
    }

    [Fact]
    public void FreeSpaceIsReadFromTheDrive() {
      Assert.True(_disk.FreeBytes(Path.Join(_root, "missing")) > 0);
      Assert.Equal(0, _disk.FreeBytes(@"\\nowhere\share\Navpaky"));
    }
  }
}
