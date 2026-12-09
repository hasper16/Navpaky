using Navpaky.Setup.Install;
using Xunit;

namespace Navpaky.Setup.Tests {
  public sealed class InstallLookupTests {
    private const string _default = @"C:\Users\olena\AppData\Local\Programs\Navpaky";
    private const string _installed = @"C:\Users\olena\AppData\Local\navpaky-app";
    private const string _machine = @"C:\Program Files\Navpaky";

    private readonly FakeFolders _folders = new();

    [Fact]
    public void TheUninstallEntryNamesTheExistingInstall() {
      _folders.Install(_installed);

      Assert.Equal(
          new ExistingInstall(_installed, ForAllUsers: false),
          InstallLookup.Existing(new FakeEntry(_installed), _folders));
    }

    // Design D1 of update-all-users-beside-own-install.
    [Theory]
    [InlineData("0.2.0", "0.4.0", true)]
    [InlineData("0.4.0", "0.4.0", false)]
    [InlineData("0.5.0", "0.4.0", false)]
    [InlineData(null, "0.4.0", false)]
    [InlineData("damaged", "0.4.0", false)]
    [InlineData("0.2.0", "1.0.0+local", true)]
    public void AnOlderAllUsersInstallBesideYourOwnCanBeUpdated(
        string? allUsers, string wizard, bool expected) {
      var mine = new ExistingInstall(_installed, ForAllUsers: false);

      Assert.Equal(expected, InstallLookup.CanUpdateAllUsers(mine, allUsers, wizard));
    }

    [Fact]
    public void WithoutYourOwnInstallTheAllUsersUpdateIsTheUsualOne() {
      var allUsers = new ExistingInstall(_machine, ForAllUsers: true);

      Assert.False(InstallLookup.CanUpdateAllUsers(allUsers, "0.2.0", "0.4.0"));
      Assert.False(InstallLookup.CanUpdateAllUsers(null, "0.2.0", "0.4.0"));
    }

    [Fact]
    public void TheWizardKnowsItsOwnVersion() {
      Assert.True(InstallLookup.CanUpdateAllUsers(
          new ExistingInstall(_installed, ForAllUsers: false), "0.0.1", SetupVersion.Own));
    }

    [Fact]
    public void TheMachineEntryNamesAnAllUsersInstall() {
      _folders.Install(_machine);

      Assert.Equal(
          new ExistingInstall(_machine, ForAllUsers: true),
          InstallLookup.Existing(new FakeEntry(null, _machine), _folders));
    }

    [Fact]
    public void AMachineEntryWhoseFolderLostItsFilesIsNoInstall() {
      Assert.Null(InstallLookup.Existing(new FakeEntry(null, _machine), _folders));
    }

    [Fact]
    public void AnEntryWhoseFolderLostItsFilesIsNoInstall() {
      Assert.Null(InstallLookup.Existing(new FakeEntry(_installed), _folders));
    }

    // What an all-users Navpaky leaves in Velopack's fallback folder (design D2 of
    // tidy-install-leftovers).
    [Fact]
    public void AStaleEntryOnTheUpdaterOnlyFolderIsNoInstall() {
      _folders.Add(_installed + @"\Update.exe");
      _folders.Add(_installed + @"\packages\navpaky-app-0.1.0-full.nupkg");

      Assert.Null(InstallLookup.Existing(new FakeEntry(_installed), _folders));
    }

    [Fact]
    public void AfterAStaleEntryTheAllUsersInstallCounts() {
      _folders.Add(_installed + @"\Update.exe");
      _folders.Install(_machine);

      Assert.Equal(
          new ExistingInstall(_machine, ForAllUsers: true),
          InstallLookup.Existing(new FakeEntry(_installed, _machine), _folders));
    }

    // Only administrators can write there; locking to "For all users" repairs it.
    [Fact]
    public void AnAllUsersFolderWithOnlyTheUpdaterStillCounts() {
      _folders.Add(_machine + @"\Update.exe");

      Assert.Equal(
          new ExistingInstall(_machine, ForAllUsers: true),
          InstallLookup.Existing(new FakeEntry(null, _machine), _folders));
    }

    [Fact]
    public void NoEntryIsNoInstall() {
      Assert.Null(InstallLookup.Existing(new FakeEntry(null), _folders));
    }

    [Fact]
    public void TheExistingInstallIsProposed() {
      Assert.Equal(
          _installed, InstallLookup.Proposed(_installed, remembered: @"D:\Old\Navpaky", _default));
    }

    [Fact]
    public void WithoutAnInstallTheRememberedFolderIsProposed() {
      Assert.Equal(
          @"D:\Old\Navpaky", InstallLookup.Proposed(null, remembered: @"D:\Old\Navpaky", _default));
    }

    [Fact]
    public void WithNeitherTheDefaultIsProposed() {
      Assert.Equal(_default, InstallLookup.Proposed(null, remembered: null, _default));
    }

    private sealed class FakeEntry(string? location, string? machine = null) : IUninstallEntry {
      public string? InstallLocation() {
        return location;
      }

      public string? MachineInstallLocation() {
        return machine;
      }
    }
  }
}
