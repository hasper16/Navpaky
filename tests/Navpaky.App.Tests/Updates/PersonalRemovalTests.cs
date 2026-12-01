using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using Microsoft.Win32;
using Navpaky.App.Updates;
using Navpaky.Win32;
using Navpaky.Win32.Tests;
using Velopack;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  // No updater ever starts: a delegate stands for it. The install is a temporary folder and the
  // hive a throwaway key under HKCU\Software.
  public sealed class PersonalRemovalTests : IDisposable {
    private readonly string _keys = $@"Software\Navpaky.Tests\{Guid.NewGuid():N}";
    private readonly string _folder = Directory.CreateTempSubdirectory("navpaky-tests").FullName;
    private readonly string _root;
    private readonly RegistryRoot _user;
    private readonly PersonalInstall _personal;
    private readonly List<string> _steps = [];
    private readonly List<ProcessStartInfo> _started = [];
    private readonly CancellationTokenSource _stopping = new();
    private Func<InstallPair?> _find;
    private Func<bool> _waitForCopies = () => true;
    private Action _passOn = () => { };
    private Action _start = () => { };
    private Func<TimeSpan, bool> _updater = _ => true;

    public PersonalRemovalTests() {
      string profile = Directory.CreateDirectory(Path.Join(_folder, "Invented")).FullName;
      _root = Path.Join(profile, "Navpaky");
      InstallLayout.Create(_root, version: "0.2.0");
      InstallEntry.Write(_keys, _root);
      _user = new RegistryRoot(Registry.CurrentUser, _keys);
      _personal = new PersonalInstall(_user, profile, Path.Join(_folder, "Machine"));
      _find = () => Pair("0.2.0");
    }

    public void Dispose() {
      _stopping.Dispose();
      Registry.CurrentUser.DeleteSubKeyTree(_keys, throwOnMissingSubKey: false);
      Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public async Task ChecksWaitsChecksAgainPassesOnAndOnlyThenStartsTheUpdater() {
      _updater = _ => Uninstall();

      Assert.Equal(RemovalResult.Removed, await RunAsync());

      string[] steps = ["find", "wait 10", "find", "pass on", "start", "updater 120"];
      Assert.Equal(steps, _steps);
    }

    [Fact]
    public async Task StartsExactlyTheSilentUninstallUnelevated() {
      await RunAsync();

      ProcessStartInfo start = Assert.Single(_started);
      Assert.Equal(Path.Join(_root, "Update.exe"), start.FileName);
      Assert.Equal(["--uninstall", "--silent"], start.ArgumentList);
      Assert.Equal(string.Empty, start.Arguments);
      Assert.Equal(Environment.SystemDirectory, start.WorkingDirectory);
      Assert.Equal("1", start.Environment["NAVPAKY_KEEP_DATA"]);
      Assert.False(start.UseShellExecute);
      Assert.Equal(string.Empty, start.Verb);
    }

    // The entry's own command is never used.
    [Fact]
    public async Task AChangedCommandInTheEntryIsIgnored() {
      using (RegistryKey entry = Open()) {
        entry.SetValue("UninstallString", "other.exe");
        entry.SetValue("QuietUninstallString", "other.exe");
      }

      await RunAsync();

      Assert.Equal(Path.Join(_root, "Update.exe"), Assert.Single(_started).FileName);
    }

    // Also elevated, where the check finds nothing (DuplicateInstallsTests).
    [Fact]
    public async Task NothingStartsWhenAnInstallIsNotUsable() {
      _find = () => null;

      Assert.Equal(RemovalResult.Changed, await RunAsync());

      Assert.Equal(["find"], _steps);
    }

    [Fact]
    public async Task NothingChangesWhileACopyIsStillRunning() {
      _waitForCopies = () => false;

      Assert.Equal(RemovalResult.StillRunning, await RunAsync());

      Assert.Equal(["find", "wait 10"], _steps);
    }

    [Fact]
    public async Task NothingChangesWhenNobodyKnowsWhatIsRunning() {
      _waitForCopies = () => throw new Win32Exception(5);

      Assert.Equal(RemovalResult.Changed, await RunAsync());

      Assert.Equal(["find", "wait 10"], _steps);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("0.3.0")]
    public async Task NothingChangesWhenTheInstallsChangedDuringTheWait(string? version) {
      _waitForCopies = () => {
        _find = () => version is null ? null : Pair(version);
        return true;
      };

      Assert.Equal(RemovalResult.Changed, await RunAsync());

      Assert.Equal(["find", "wait 10", "find"], _steps);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task WhenPassingOnFailsNothingStarts(bool usable) {
      _passOn = () => {
        if (!usable) {
          File.Delete(Path.Join(_root, "Update.exe"));
        }

        throw new UnauthorizedAccessException("invented");
      };

      Assert.Equal(
          usable ? RemovalResult.NotRemoved : RemovalResult.Unconfirmed, await RunAsync());

      Assert.Empty(_started);
    }

    // The all-users Navpaky may be closing because it is being uninstalled.
    [Fact]
    public async Task NothingStartsAfterAnExit() {
      _passOn = _stopping.Cancel;

      await RunAsync();

      Assert.Empty(_started);
    }

    [Fact]
    public async Task ABlockedUpdaterLeavesTheInstall() {
      _start = () => throw new Win32Exception(1260);

      Assert.Equal(RemovalResult.NotRemoved, await RunAsync());
    }

    // Without its updater, the install isn't usable, so it isn't said to be still installed.
    [Fact]
    public async Task AMissingUpdaterIsNotConfirmed() {
      _start = () => {
        File.Delete(Path.Join(_root, "Update.exe"));
        throw new Win32Exception(2);
      };

      Assert.Equal(RemovalResult.Unconfirmed, await RunAsync());
    }

    [Fact]
    public async Task AnUpdaterThatChangesNothingLeavesTheInstall() {
      Assert.Equal(RemovalResult.NotRemoved, await RunAsync());
    }

    // Velopack deletes the folder later, and the all-users install may use it as its fallback.
    [Fact]
    public async Task OnlyTheUpdaterAndItsPackagesMayBeLeft() {
      _updater = _ => {
        Uninstall();
        Directory.CreateDirectory(Path.Join(_root, "packages"));
        File.WriteAllBytes(Path.Join(_root, "Update.exe"), [0x4D, 0x5A]);
        return true;
      };

      Assert.Equal(RemovalResult.Removed, await RunAsync());
    }

    // Velopack exits with 0 then, too.
    [Theory]
    [InlineData("Navpaky.exe")]
    [InlineData(@"current\Navpaky.App.exe")]
    public async Task AFileThatIsLeftIsNotConfirmed(string left) {
      _updater = _ => {
        Uninstall();
        Directory.CreateDirectory(Path.Join(_root, "current"));
        File.WriteAllBytes(Path.Join(_root, left), [0x4D, 0x5A]);
        return true;
      };

      Assert.Equal(RemovalResult.Unconfirmed, await RunAsync());
    }

    [Fact]
    public async Task OnlyTheEntryGoneIsNotConfirmed() {
      _updater = _ => DeleteEntry();

      Assert.Equal(RemovalResult.Unconfirmed, await RunAsync());
    }

    [Fact]
    public async Task OnlyTheFilesGoneIsNotConfirmed() {
      _updater = _ => DeleteFiles();

      Assert.Equal(RemovalResult.Unconfirmed, await RunAsync());
    }

    [Fact]
    public async Task AnEntryForAnotherFolderIsNotThisInstall() {
      _updater = _ => {
        Uninstall();
        InstallEntry.Write(_keys, Path.Join(_folder, "Other"));
        return true;
      };

      Assert.Equal(RemovalResult.Removed, await RunAsync());
    }

    // Even if everything already looks gone: the updater may still be deleting.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AnUpdaterStillRunningIsNotConfirmed(bool looksGone) {
      _updater = _ => {
        if (looksGone) {
          Uninstall();
        }

        return false;
      };

      Assert.Equal(RemovalResult.Unconfirmed, await RunAsync());
    }

    [Fact]
    public async Task AnErrorWhileWaitingIsNotConfirmed() {
      _updater = _ => throw new Win32Exception(6);

      Assert.Equal(RemovalResult.Unconfirmed, await RunAsync());
    }

    [Fact]
    public async Task AnEntryThatCannotBeReadIsNotConfirmed() {
      DeniedKey? denied = null;
      _updater = _ => {
        denied = new DeniedKey(
            $@"{_keys}\{InstallEntry.Key}",
            System.Security.AccessControl.RegistryRights.QueryValues);
        return DeleteFiles();
      };

      try {
        Assert.Equal(RemovalResult.Unconfirmed, await RunAsync());
      } finally {
        denied?.Dispose();
      }
    }

    private Task<RemovalResult> RunAsync() {
      var removal = new PersonalRemoval(
          () => {
            _steps.Add("find");
            return Task.FromResult(_find());
          },
          (root, timeout) => {
            Assert.Equal(_root, root);
            _steps.Add($"wait {timeout.TotalSeconds}");
            return _waitForCopies();
          },
          root => {
            Assert.Equal(_root, root);
            _steps.Add("pass on");
            _passOn();
            return Task.CompletedTask;
          },
          start => {
            _steps.Add("start");
            _start();
            _started.Add(start);
            return timeout => {
              _steps.Add($"updater {timeout.TotalSeconds}");
              return _updater(timeout);
            };
          },
          _personal,
          new UserInstallEntry(_user));
      return removal.RunAsync(_stopping.Token);
    }

    private InstallPair Pair(string machineVersion) {
      return new InstallPair(
          new InstalledCopy(_root, SemanticVersion.Parse("0.2.0")),
          new InstalledCopy(
              Path.Join(_folder, "Machine"), SemanticVersion.Parse(machineVersion)));
    }

    private bool Uninstall() {
      return DeleteFiles() && DeleteEntry();
    }

    private bool DeleteFiles() {
      Directory.Delete(_root, recursive: true);
      return true;
    }

    private bool DeleteEntry() {
      Registry.CurrentUser.DeleteSubKeyTree($@"{_keys}\{InstallEntry.Key}");
      return true;
    }

    private RegistryKey Open() {
      return Registry.CurrentUser.OpenSubKey($@"{_keys}\{InstallEntry.Key}", writable: true)!;
    }
  }
}
