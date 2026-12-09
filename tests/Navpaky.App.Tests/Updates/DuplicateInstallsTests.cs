using System.IO;
using Microsoft.Win32;
using Navpaky.App.Updates;
using Navpaky.Win32;
using Navpaky.Win32.Tests;
using Velopack;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  // Both hives are throwaway keys under HKCU\Software; every folder is temporary.
  public sealed class DuplicateInstallsTests : IDisposable {
    private const string _uninstall = @"Microsoft\Windows\CurrentVersion\Uninstall";

    private readonly string _keys = $@"Software\Navpaky.Tests\{Guid.NewGuid():N}";
    private readonly string _folder = Directory.CreateTempSubdirectory("navpaky-tests").FullName;
    private readonly string _profile;
    private readonly string _personalRoot;
    private readonly string _machineRoot;

    public DuplicateInstallsTests() {
      _profile = Directory.CreateDirectory(Path.Join(_folder, "Invented")).FullName;
      _personalRoot = Path.Join(_profile, "Navpaky");
      _machineRoot = Path.Join(_folder, "Program Files", "Navpaky");
      Install(_personalRoot, "0.2.0", "User");
      Install(_machineRoot, "0.2.0", "Machine");
    }

    public void Dispose() {
      Registry.CurrentUser.DeleteSubKeyTree(_keys, throwOnMissingSubKey: false);
      Directory.Delete(_folder, recursive: true);
    }

    [Theory]
    [InlineData("0.2.0")]
    [InlineData("0.3.0")]
    public void FindsBothFromEitherInstall(string machineVersion) {
      Install(_machineRoot, machineVersion, "Machine");
      var both = new InstallPair(
          new InstalledCopy(_personalRoot, SemanticVersion.Parse("0.2.0")),
          new InstalledCopy(_machineRoot, SemanticVersion.Parse(machineVersion)));

      Assert.Equal(both, From(_personalRoot).Find());
      Assert.Equal(both, From(_machineRoot.ToUpperInvariant() + @"\").Find());
    }

    // Design D8 of update-all-users-beside-own-install: an older all-users install is found, so
    // Navpaky can explain why it doesn't offer the removal.
    [Theory]
    [InlineData("0.1.0")]
    [InlineData("0.2.0-beta.1")]
    public void FindsAnOlderAllUsersInstallThatMayNotTakeOver(string machineVersion) {
      Install(_machineRoot, machineVersion, "Machine");

      InstallPair? found = From(_machineRoot).Find();

      Assert.NotNull(found);
      Assert.False(found.MayTakeOver);
    }

    [Theory]
    [InlineData("0.2.0")]
    [InlineData("0.3.0")]
    public void ASameOrNewerAllUsersInstallMayTakeOver(string machineVersion) {
      Install(_machineRoot, machineVersion, "Machine");

      Assert.True(From(_machineRoot).Find()?.MayTakeOver);
    }

    [Fact]
    public void NothingWhenTheAllUsersVersionIsUnreadable() {
      Install(_machineRoot, "unreadable", "Machine");

      Assert.Null(From(_machineRoot).Find());
    }

    [Fact]
    public void NothingWhenThePersonalVersionIsUnreadable() {
      Install(_personalRoot, "unreadable", "User");

      Assert.Null(From(_machineRoot).Find());
    }

    [Fact]
    public void NothingFromAnotherFolder() {
      string copy = Path.Join(_profile, "bin");
      InstallLayout.Create(copy, version: "0.2.0");

      Assert.Null(From(copy).Find());
    }

    [Fact]
    public void NothingElevated() {
      Assert.Null(From(_machineRoot, elevated: true).Find());
    }

    [Theory]
    [InlineData("User")]
    [InlineData("Machine")]
    public void NothingWhenOneIsNotRegistered(string hive) {
      Registry.CurrentUser.DeleteSubKeyTree($@"{_keys}\{hive}");

      Assert.Null(From(_machineRoot).Find());
    }

    // The entries' own versions can be wrong, for example after an unregistered update.
    [Fact]
    public void TheVersionsComeFromTheFiles() {
      using (RegistryKey entry = Registry.CurrentUser.OpenSubKey(
          $@"{_keys}\Machine\{_uninstall}\Navpaky", writable: true)!) {
        entry.SetValue("DisplayVersion", "0.1.0");
      }

      Assert.NotNull(From(_machineRoot).Find());
    }

    private DuplicateInstalls From(string ownRoot, bool elevated = false) {
      var user = new RegistryRoot(Registry.CurrentUser, $@"{_keys}\User");
      var machine = new MachineInstall(
          new RegistryRoot(Registry.CurrentUser, $@"{_keys}\Machine"), user, _folder, _folder);
      return new DuplicateInstalls(
          machine,
          _machineRoot,
          new PersonalInstall(user, _profile, _machineRoot),
          ownRoot,
          elevated);
    }

    private void Install(string root, string version, string hive) {
      InstallLayout.Create(root, version: version);
      string name = hive == "Machine" ? "Navpaky" : "navpaky-app";
      using RegistryKey entry =
          Registry.CurrentUser.CreateSubKey($@"{_keys}\{hive}\{_uninstall}\{name}");
      entry.SetValue("InstallLocation", root);
    }
  }
}
