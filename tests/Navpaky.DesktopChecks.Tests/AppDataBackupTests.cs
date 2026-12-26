using System.Security.AccessControl;
using System.Security.Principal;
using Navpaky.DesktopChecks;
using Xunit;

namespace Navpaky.DesktopChecks.Tests {
  // The files the app under test changes come back as they were, also when a run or a restore
  // stopped half-way; files of the user's that are not on the list are never touched.
  public sealed class AppDataBackupTests : IDisposable {
    private readonly string _root = Directory.CreateTempSubdirectory("navpaky-tests-").FullName;
    private readonly AppDataBackup _backup;

    public AppDataBackupTests() {
      Directory.CreateDirectory(Data(string.Empty));
      _backup = new AppDataBackup(
          Path.Join(_root, "backup"),
          [("data", Data(string.Empty)), ("absent", Data("no folder"))]);
    }

    public void Dispose() {
      Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void ChangedDeletedAndNewFilesComeBackAsTheyWere() {
      File.WriteAllText(Data("changed"), "before");
      File.WriteAllText(Data("deleted"), "before");
      Directory.CreateDirectory(Data("logs"));
      File.WriteAllText(Data("logs/deleted"), "before");
      _backup.Save();
      File.WriteAllText(Data("changed"), "after");
      File.Delete(Data("deleted"));
      Directory.Delete(Data("logs"), recursive: true);
      File.WriteAllText(Data("new"), "after");

      _backup.Restore([Data("changed"), Data("new")]);

      Assert.Equal("before", File.ReadAllText(Data("changed")));
      Assert.Equal("before", File.ReadAllText(Data("deleted")));
      Assert.Equal("before", File.ReadAllText(Data("logs/deleted")));
      Assert.False(File.Exists(Data("new")));
      Assert.False(_backup.Exists);
      Assert.Equal([Data(string.Empty)], Directory.GetFileSystemEntries(_root));
    }

    [Fact]
    public void AFileNotOnTheListIsLeftAlone() {
      _backup.Save();
      File.WriteAllText(Data("other"), "the user's");

      _backup.Restore([Data("listed")]);

      Assert.Equal("the user's", File.ReadAllText(Data("other")));
    }

    [Fact]
    public void ACopyThatStoppedHalfWayDoesNotCount() {
      File.WriteAllText(Data("a"), "before");
      File.WriteAllText(Data("b"), "before");
      using (File.Open(Data("b"), FileMode.Open, FileAccess.Read, FileShare.None)) {
        Assert.ThrowsAny<IOException>(() => _backup.Save());
      }

      Assert.False(_backup.Exists);
      _backup.DeleteUnfinished();
      Assert.Equal([Data(string.Empty)], Directory.GetFileSystemEntries(_root));
      _backup.Save();
      Assert.True(_backup.Exists);
    }

    [Fact]
    public void ARestoreThatStoppedHalfWayCanBeRepeated() {
      File.WriteAllText(Data("a"), "before");
      File.WriteAllText(Data("b"), "before");
      _backup.Save();
      File.WriteAllText(Data("a"), "after");
      File.WriteAllText(Data("b"), "after");
      using (File.Open(Data("b"), FileMode.Open, FileAccess.Read, FileShare.None)) {
        Assert.ThrowsAny<IOException>(() => _backup.Restore([]));
      }

      Assert.True(_backup.Exists);
      _backup.Restore([]);

      Assert.Equal("before", File.ReadAllText(Data("a")));
      Assert.Equal("before", File.ReadAllText(Data("b")));
    }

    [Fact]
    public void AWaitingCopyIsNeverOverwritten() {
      File.WriteAllText(Data("a"), "before");
      _backup.Save();
      File.WriteAllText(Data("a"), "after");

      Assert.ThrowsAny<IOException>(() => _backup.Save());
      _backup.Restore([]);

      Assert.Equal("before", File.ReadAllText(Data("a")));
    }

    // The user may have deleted typed Words since a run was killed; then nothing may come back.
    [Fact]
    public void ADiscardedCopyLeavesTheFilesAsTheyAre() {
      File.WriteAllText(Data("changed"), "before");
      File.WriteAllText(Data("deleted"), "before");
      _backup.Save();
      File.WriteAllText(Data("changed"), "after");
      File.Delete(Data("deleted"));

      _backup.Discard();

      Assert.Equal("after", File.ReadAllText(Data("changed")));
      Assert.False(File.Exists(Data("deleted")));
      Assert.Equal([Data(string.Empty)], Directory.GetFileSystemEntries(_root));
    }

    [Fact]
    public void TheCopySaysWhenItWasMade() {
      DateTime before = DateTime.Now.AddSeconds(-2);
      _backup.Save();
      Assert.InRange(_backup.MadeAt, before, DateTime.Now.AddSeconds(2));
    }

    // The word-analysis log allows only the user and the system; neither the copy nor the file
    // put back may be open to anyone else.
    [Fact]
    public void AccessRightsGoWithTheFile() {
      File.WriteAllText(Data("private"), "before");
      var security = new FileSecurity();
      security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
      security.AddAccessRule(new FileSystemAccessRule(
          WindowsIdentity.GetCurrent().User!,
          FileSystemRights.FullControl,
          AccessControlType.Allow));
      new FileInfo(Data("private")).SetAccessControl(security);
      string rights = Rights(Data("private"));

      _backup.Save();
      Assert.Equal(rights, Rights(Path.Join(_root, "backup", "data", "private")));
      File.Delete(Data("private"));
      _backup.Restore([]);

      Assert.Equal(rights, Rights(Data("private")));
    }

    private static string Rights(string path) {
      return new FileInfo(path).GetAccessControl(AccessControlSections.Access)
          .GetSecurityDescriptorSddlForm(AccessControlSections.Access);
    }

    private string Data(string name) {
      return Path.TrimEndingDirectorySeparator(Path.Join(_root, "data", name));
    }
  }
}
