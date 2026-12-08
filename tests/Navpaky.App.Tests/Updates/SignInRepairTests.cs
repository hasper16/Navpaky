using System.IO;
using Navpaky.App.Updates;
using Velopack;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  public sealed class SignInRepairTests {
    private const string _root = @"C:\Users\Invented\AppData\Local\Navpaky";
    private const string _machineRoot = @"C:\Program Files\Navpaky";
    private const string _machineLauncher = @"C:\Program Files\Navpaky\Navpaky.exe";
    private const string _machineApp = @"C:\Program Files\Navpaky\current\Navpaky.App.exe";

    private readonly List<string> _passed = [];
    private bool _launcherExists;
    private bool _appExists;

    [Fact]
    public void APersonalInstallTakesOverAnEntryForAMissingAllUsersLauncher() {
      Repair(_root).Run();

      Assert.Contains($"{_machineLauncher} -> {_root}\\Navpaky.exe", _passed);
    }

    // Navpaky's settings switch writes the running app's path, not the launcher's.
    [Fact]
    public void AnEntryForAMissingAllUsersAppIsTakenOverToo() {
      Repair(_root).Run();

      Assert.Contains($"{_machineApp} -> {_root}\\Navpaky.exe", _passed);
    }

    [Fact]
    public void AnEntryForTheAllUsersAppStaysWhileTheAppExists() {
      _appExists = true;

      Repair(_root).Run();

      Assert.DoesNotContain(
          _passed, pass => pass.StartsWith(_machineApp, StringComparison.Ordinal));
    }

    // The entry still works, and the removal may have passed it there on purpose.
    [Fact]
    public void NothingChangesWhileTheAllUsersLauncherExists() {
      _launcherExists = true;
      _appExists = true;

      Repair(_root).Run();

      Assert.Empty(_passed);
    }

    [Fact]
    public void TheAllUsersInstallRepairsNothing() {
      Repair(_machineRoot).Run();

      Assert.Empty(_passed);
    }

    [Fact]
    public void AnUncheckedFolderRepairsNothing() {
      Repair(@"C:\Users\Invented\source\bin").Run();

      Assert.Empty(_passed);
    }

    [Fact]
    public void NothingIsRepairedElevated() {
      Repair(_root, elevated: true).Run();

      Assert.Empty(_passed);
    }

    [Fact]
    public void OnlyAProgramThatIsSurelyMissingCountsAsMissing() {
      DirectoryInfo folder = Directory.CreateTempSubdirectory("navpaky-tests");
      try {
        string program = Path.Join(folder.FullName, "Navpaky.exe");
        Assert.True(SignInRepair.IsSurelyMissing(program));
        Assert.True(SignInRepair.IsSurelyMissing(Path.Join(folder.FullName, "gone", "x.exe")));

        File.WriteAllText(program, string.Empty);
        Assert.False(SignInRepair.IsSurelyMissing(program));
      } finally {
        folder.Delete(recursive: true);
      }
    }

    // File.Exists says false when the folder can't be read; the program may still be there.
    [Fact]
    public void AProgramInAFolderThatCannotBeReadIsNotMissing() {
      DirectoryInfo folder = Directory.CreateTempSubdirectory("navpaky-tests");
      var program = new FileInfo(Path.Join(folder.FullName, "Navpaky.exe"));
      File.WriteAllText(program.FullName, string.Empty);
      var folderSecurity = folder.GetAccessControl();
      var programSecurity = program.GetAccessControl();
      var noList = Deny(System.Security.AccessControl.FileSystemRights.ListDirectory);
      var noAttributes = Deny(System.Security.AccessControl.FileSystemRights.ReadAttributes);
      folderSecurity.AddAccessRule(noList);
      programSecurity.AddAccessRule(noAttributes);
      program.SetAccessControl(programSecurity);
      folder.SetAccessControl(folderSecurity);
      try {
        Assert.False(File.Exists(program.FullName));
        Assert.False(SignInRepair.IsSurelyMissing(program.FullName));
      } finally {
        folderSecurity.RemoveAccessRule(noList);
        folder.SetAccessControl(folderSecurity);
        programSecurity.RemoveAccessRule(noAttributes);
        program.SetAccessControl(programSecurity);
        folder.Delete(recursive: true);
      }
    }

    private static System.Security.AccessControl.FileSystemAccessRule Deny(
        System.Security.AccessControl.FileSystemRights rights) {
      return new System.Security.AccessControl.FileSystemAccessRule(
          System.Security.Principal.WindowsIdentity.GetCurrent().User!,
          rights,
          System.Security.AccessControl.AccessControlType.Deny);
    }

    private SignInRepair Repair(string ownRoot, bool elevated = false) {
      return new SignInRepair(
          location => location == _root
              ? new InstalledCopy(_root, SemanticVersion.Parse("0.2.0"))
              : null,
          ownRoot,
          _machineRoot,
          elevated,
          path => !((path == _machineLauncher && _launcherExists)
              || (path == _machineApp && _appExists)),
          (from, to) => _passed.Add($"{from} -> {to}"));
    }
  }
}
