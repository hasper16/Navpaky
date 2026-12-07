using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;
using Microsoft.Win32;
using Xunit;

namespace Navpaky.Win32.Tests {
  // Both "hives" are throwaway keys under HKCU\Software and the Start menus are temporary folders,
  // so the tests never touch HKLM or the real Start menu.
  public sealed class MachineInstallTests : IDisposable {
    private const string _uninstall = @"Microsoft\Windows\CurrentVersion\Uninstall";
    private const string _activeSetup = @"Microsoft\Active Setup\Installed Components\Navpaky";

    private readonly string _keys = $@"Software\Navpaky.Tests\{Guid.NewGuid():N}";
    private readonly string _machineEntry;
    private readonly string _userEntry;
    private readonly string _machineActiveSetup;
    private readonly string _folder = Directory.CreateTempSubdirectory("navpaky-machine").FullName;
    private readonly string _root;
    private readonly string _common;
    private readonly string _userPrograms;
    private readonly MachineInstall _install;

    public MachineInstallTests() {
      _machineEntry = $@"{_keys}\Machine\{_uninstall}\Navpaky";
      _userEntry = $@"{_keys}\User\{_uninstall}\navpaky-app";
      _machineActiveSetup = $@"{_keys}\Machine\{_activeSetup}";
      _root = Path.Join(_folder, "Program Files", "Navpaky");
      Directory.CreateDirectory(_root);
      File.WriteAllBytes(Path.Join(_root, "Navpaky.exe"), [0x4D, 0x5A]);
      _common = Directory.CreateDirectory(Path.Join(_folder, "Common")).FullName;
      _userPrograms = Directory.CreateDirectory(Path.Join(_folder, "User")).FullName;
      _install = new MachineInstall(
          new RegistryRoot(Registry.CurrentUser, $@"{_keys}\Machine"),
          new RegistryRoot(Registry.CurrentUser, $@"{_keys}\User"),
          _common,
          _userPrograms);
    }

    public void Dispose() {
      Registry.CurrentUser.DeleteSubKeyTree(_keys, throwOnMissingSubKey: false);
      Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void WritesTheMachineEntryWithAnElevatingUninstall() {
      _install.Register(_root, "0.2.0", signIn: true);

      using RegistryKey entry = Registry.CurrentUser.OpenSubKey(_machineEntry)!;
      Assert.Equal("Navpaky", entry.GetValue("DisplayName"));
      Assert.Equal("0.2.0", entry.GetValue("DisplayVersion"));
      Assert.Equal(_root, entry.GetValue("InstallLocation"));
      Assert.Equal(
          $"\"{Path.Join(_root, "current", "Navpaky.App.exe")}\" --uninstall-all-users",
          entry.GetValue("UninstallString"));
      Assert.Equal(1, entry.GetValue("NoModify"));
      Assert.Equal(1, entry.GetValue("NoRepair"));
    }

    // Installed apps merges entries with the same key name, so Velopack's per-user one would hide
    // behind this one (design D11).
    [Fact]
    public void TheMachineEntryHasItsOwnKeyName() {
      Registry.CurrentUser.CreateSubKey(_userEntry).Dispose();

      _install.Register(_root, "0.2.0", signIn: true);

      Assert.True(_install.IsRegistered(_root));
      Assert.Null(Registry.CurrentUser.OpenSubKey($@"{_keys}\Machine\{_uninstall}\navpaky-app"));
      Assert.Null(Registry.CurrentUser.OpenSubKey(_userEntry));
    }

    // A per-user entry can be put back while a setup runs; its icon is a path in the profile.
    [Theory]
    [InlineData(null)]
    [InlineData(@"C:\Program Files\Navpaky")]
    [InlineData(@"C:\Users\Invented\Navpaky")]
    public void TheDisplayValuesNeverComeFromTheUsersEntry(string? userRoot) {
      using (RegistryKey earlier = Registry.CurrentUser.CreateSubKey(_machineEntry)) {
        earlier.SetValue("DisplayName", "Earlier");
        earlier.SetValue("DisplayIcon", @"C:\earlier.ico");
        earlier.SetValue("Publisher", "Earlier");
      }

      if (userRoot is not null) {
        using RegistryKey user = Registry.CurrentUser.CreateSubKey(_userEntry);
        user.SetValue("DisplayName", "Navpaky (test)");
        user.SetValue("DisplayIcon", $@"{userRoot}\current\Other.exe");
        user.SetValue("Publisher", "Someone");
      }

      _install.Register(_root, "0.1.0", signIn: true);
      AssertFixedDisplayValues("0.1.0");

      _install.Register(_root, "0.2.0", signIn: null);
      AssertFixedDisplayValues("0.2.0");
      Assert.Null(Registry.CurrentUser.OpenSubKey(_userEntry));
    }

    // Velopack wrote these from the package settings; ours must stay the same.
    [Fact]
    public void TheDisplayValuesMatchThePackage() {
      string release = File.ReadAllText(
          Path.Join(Repository(), ".github", "workflows", "release.yml"));

      _install.Register(_root, "0.1.0", signIn: false);

      using RegistryKey entry = Registry.CurrentUser.OpenSubKey(_machineEntry)!;
      Assert.Contains("'--packId', 'navpaky-app'", release, StringComparison.Ordinal);
      Assert.Contains(
          $"'--packTitle', '{entry.GetValue("DisplayName")}'", release, StringComparison.Ordinal);
      Assert.Contains(
          $"'--packAuthors', '{entry.GetValue("Publisher")}'", release, StringComparison.Ordinal);
      Assert.Contains(
          $"'--mainExe', '{Path.GetFileName((string?)entry.GetValue("DisplayIcon"))}'",
          release,
          StringComparison.Ordinal);
    }

    [Fact]
    public void SignInOnRegistersActiveSetupWithTheRunEntryStub() {
      _install.Register(_root, "0.1.0", signIn: true);

      using RegistryKey key = Registry.CurrentUser.OpenSubKey(_machineActiveSetup)!;
      Assert.Equal("Navpaky", key.GetValue(string.Empty));
      Assert.Equal("1,0,0,0", key.GetValue("Version"));
      Assert.Equal(1, key.GetValue("IsInstalled"));
      Assert.Equal(
          @"reg.exe add HKCU\Software\Microsoft\Windows\CurrentVersion\Run /v Navpaky "
              + $"/t REG_SZ /d \"\\\"{Path.Join(_root, "Navpaky.exe")}\\\"\" /f",
          key.GetValue("StubPath"));
    }

    [Fact]
    public void SignInOffRemovesActiveSetup() {
      _install.Register(_root, "0.1.0", signIn: true);

      _install.Register(_root, "0.1.0", signIn: false);

      Assert.Null(Registry.CurrentUser.OpenSubKey(_machineActiveSetup));
    }

    // An update must not change what other users get at their first sign-in.
    [Fact]
    public void AnUpdateKeepsActiveSetupExactlyAsItIs() {
      _install.Register(_root, "0.1.0", signIn: true);
      using (RegistryKey before =
          Registry.CurrentUser.OpenSubKey(_machineActiveSetup, writable: true)!) {
        before.SetValue("StubPath", "changed by an administrator");
      }

      _install.Register(_root, "0.2.0", signIn: null);

      using RegistryKey after = Registry.CurrentUser.OpenSubKey(_machineActiveSetup)!;
      Assert.Equal("changed by an administrator", after.GetValue("StubPath"));
    }

    [Fact]
    public void AnUpdateKeepsActiveSetupAbsent() {
      _install.Register(_root, "0.1.0", signIn: false);

      _install.Register(_root, "0.2.0", signIn: null);

      Assert.Null(Registry.CurrentUser.OpenSubKey(_machineActiveSetup));
    }

    [Fact]
    public void IsRegisteredOnlyForItsOwnRoot() {
      Assert.False(_install.IsRegistered(_root));

      _install.Register(_root, "0.1.0", signIn: false);

      Assert.True(_install.IsRegistered(_root.ToUpperInvariant() + @"\"));
      Assert.False(_install.IsRegistered(_root + "2"));
    }

    [Fact]
    public void IsUsableWhenRegisteredWithAllItsFiles() {
      InstallLayout.Create(_root);
      _install.Register(_root, "0.1.0", signIn: false);

      Assert.True(_install.IsUsable(_root));
    }

    [Fact]
    public void FilesAloneAreNotUsable() {
      InstallLayout.Create(_root);

      Assert.False(_install.IsUsable(_root));
    }

    [Theory]
    [InlineData("Navpaky.exe")]
    [InlineData("Update.exe")]
    [InlineData(@"current\Navpaky.App.exe")]
    public void ARegisteredInstallWithoutAFileIsNotUsable(string missing) {
      InstallLayout.Create(_root);
      _install.Register(_root, "0.1.0", signIn: false);
      File.Delete(Path.Join(_root, missing));

      Assert.False(_install.IsUsable(_root));
    }

    // Its files are there, but a retry must still set up sign-in for every user.
    [Fact]
    public void AnUnfinishedRegistrationDoesNotCount() {
      Directory.Delete(_common);

      Assert.ThrowsAny<Exception>(() => _install.Register(_root, "0.1.0", signIn: true));

      Assert.False(_install.IsRegistered(_root));
    }

    // Otherwise a retry of a first install would keep the failed attempt's sign-in choice.
    [Fact]
    public void AnEntryOfTheUserThatCannotBeDeletedLeavesTheInstallUnregistered() {
      using RegistryKey velopack = Registry.CurrentUser.CreateSubKey(
          _userEntry, RegistryKeyPermissionCheck.ReadWriteSubTree);
      RegistrySecurity locked = velopack.GetAccessControl(AccessControlSections.Access);
      locked.AddAccessRule(new RegistryAccessRule(
          new SecurityIdentifier(WellKnownSidType.WorldSid, null),
          RegistryRights.Delete,
          AccessControlType.Deny));
      velopack.SetAccessControl(locked);
      try {
        Assert.ThrowsAny<Exception>(() => _install.Register(_root, "0.1.0", signIn: false));

        Assert.False(_install.IsRegistered(_root));
      } finally {
        locked.RemoveAccessRuleAll(new RegistryAccessRule(
            new SecurityIdentifier(WellKnownSidType.WorldSid, null),
            RegistryRights.Delete,
            AccessControlType.Deny));
        velopack.SetAccessControl(locked);
      }

      _install.Register(_root, "0.1.0", signIn: true);

      Assert.True(_install.IsRegistered(_root));
      Assert.NotNull(Registry.CurrentUser.OpenSubKey(_machineActiveSetup));
    }

    [Theory]
    [InlineData("own", true, true)]
    [InlineData("own", false, true)]
    [InlineData("none", true, true)]
    [InlineData("other", true, true)]
    [InlineData("none", false, false)]
    [InlineData("other", false, false)]
    [InlineData("unfinished", false, true)]
    [InlineData("empty", false, true)]
    public void IsLeftWhileTheEntryOrTheSignInSetupIs(string entry, bool setup, bool left) {
      WriteRegistration(entry, setup);

      Assert.Equal(left, _install.IsLeft(_root));
    }

    [Fact]
    public void IsLeftWithoutItsFilesButNotWithThemAlone() {
      InstallLayout.Create(_root);
      Assert.False(_install.IsLeft(_root));

      WriteRegistration("own", setup: false);
      Directory.Delete(_root, recursive: true);

      Assert.True(_install.IsLeft(_root));
    }

    // One check that finds it is enough, whatever the other one does.
    [Theory]
    [InlineData("own", true, false, true)]
    [InlineData("own", true, true, false)]
    public void IsLeftWhenOnlyOneCheckWorks(
        string entry, bool setup, bool lockEntry, bool lockSetup) {
      WriteRegistration(entry, setup);
      using IDisposable? first = lockEntry ? Unreadable(_machineEntry) : null;
      using IDisposable? second = lockSetup ? Unreadable(_machineActiveSetup) : null;

      Assert.True(_install.IsLeft(_root));
    }

    [Theory]
    [InlineData("other", false, true, false)]
    [InlineData("none", true, false, true)]
    [InlineData("own", true, true, true)]
    public void NobodyCanTellWhenACheckFailsAndNoneFindsIt(
        string entry, bool setup, bool lockEntry, bool lockSetup) {
      WriteRegistration(entry, setup);
      using IDisposable? first = lockEntry ? Unreadable(_machineEntry) : null;
      using IDisposable? second = lockSetup ? Unreadable(_machineActiveSetup) : null;

      Assert.ThrowsAny<Exception>(() => _install.IsLeft(_root));
    }

    [Fact]
    public void ClearsTheActiveSetupMarkOfTheCurrentUserOnly() {
      WriteRegistration("own", setup: true);
      _install.MarkActiveSetupDone();

      _install.ClearActiveSetupMark();
      _install.ClearActiveSetupMark();

      Assert.Null(Registry.CurrentUser.OpenSubKey($@"{_keys}\User\{_activeSetup}"));
      Assert.NotNull(Registry.CurrentUser.OpenSubKey(_machineActiveSetup));
    }

    [Fact]
    public void MarksActiveSetupDoneForTheCurrentUser() {
      _install.MarkActiveSetupDone();

      using RegistryKey key = Registry.CurrentUser.OpenSubKey($@"{_keys}\User\{_activeSetup}")!;
      Assert.Equal("1,0,0,0", key.GetValue("Version"));
    }

    [Fact]
    public void ReplacesTheUsersStartMenuLinkWithASharedOne() {
      string userLink = Path.Join(_userPrograms, DesktopShortcut.FileName);
      DesktopShortcut.Create(userLink, _root);

      _install.Register(_root, "0.1.0", signIn: true);

      Assert.False(File.Exists(userLink));
      Assert.Equal(
          Path.Join(_root, "Navpaky.exe"),
          DesktopShortcut.TargetOf(Path.Join(_common, DesktopShortcut.FileName)));
    }

    [Fact]
    public void UnregisterRemovesEverythingMachineWide() {
      _install.Register(_root, "0.1.0", signIn: true);

      _install.Unregister(_root);

      Assert.Null(Registry.CurrentUser.OpenSubKey(_machineEntry));
      Assert.Null(Registry.CurrentUser.OpenSubKey(_machineActiveSetup));
      Assert.False(File.Exists(Path.Join(_common, DesktopShortcut.FileName)));
    }

    [Fact]
    public void UnregisteringTwiceDoesNothing() {
      _install.Unregister(_root);
      _install.Unregister(_root);

      Assert.Null(Registry.CurrentUser.OpenSubKey(_machineEntry));
    }

    [Theory]
    [InlineData(@"Navpaky", true)]
    [InlineData(@"NAVPAKY\", true)]
    [InlineData(@"Navpaky2", false)]
    public void KnowsTheMachineRoot(string name, bool expected) {
      string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);

      Assert.Equal(expected, MachineInstall.IsMachineRoot(Path.Join(programFiles, name)));
    }

    [Fact]
    public void APerUserFolderIsNotTheMachineRoot() {
      Assert.False(MachineInstall.IsMachineRoot(_root));
    }

    private static DeniedKey Unreadable(string key) {
      return new DeniedKey(key, RegistryRights.QueryValues);
    }

    private static string Repository() {
      DirectoryInfo? folder = new(AppContext.BaseDirectory);
      while (folder is not null && !File.Exists(Path.Join(folder.FullName, "Navpaky.slnx"))) {
        folder = folder.Parent;
      }

      return folder?.FullName ?? throw new InvalidOperationException("No Navpaky.slnx above.");
    }

    private void AssertFixedDisplayValues(string version) {
      using RegistryKey entry = Registry.CurrentUser.OpenSubKey(_machineEntry)!;
      Assert.Equal("Navpaky", entry.GetValue("DisplayName"));
      Assert.Equal(Path.Join(_root, "current", "Navpaky.App.exe"), entry.GetValue("DisplayIcon"));
      Assert.Equal("Pavlo Yeremenko", entry.GetValue("Publisher"));
      Assert.Equal(version, entry.GetValue("DisplayVersion"));
    }

    private void WriteRegistration(string entry, bool setup) {
      // "unfinished" is an entry whose registration stopped before InstallLocation was written.
      if (entry != "none") {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(_machineEntry);
        key.SetValue("DisplayName", "Navpaky");
        if (entry != "unfinished") {
          key.SetValue("InstallLocation", entry switch {
            "own" => _root,
            "empty" => string.Empty,
            _ => _root + "2",
          });
        }
      }

      if (setup) {
        Registry.CurrentUser.CreateSubKey(_machineActiveSetup).Dispose();
      }
    }
  }
}
