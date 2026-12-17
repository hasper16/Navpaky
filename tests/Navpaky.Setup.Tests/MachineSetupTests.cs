using System.IO;
using Microsoft.Win32;
using Navpaky.Setup.Install;
using Navpaky.Win32;
using Navpaky.Win32.Store;
using Xunit;

namespace Navpaky.Setup.Tests {
  // Task 5.2 of add-machine-wide-install: the elevated wizard, with fakes for the elevation, the
  // setup process and the machine registration.
  public sealed class MachineSetupTests : IDisposable {
    private static readonly Guid _attempt = Guid.Parse("6f9619ff-8b86-d011-b42d-00c04fc964ff");

    private readonly string _root = Directory.CreateTempSubdirectory("navpaky-machine").FullName;
    private readonly string _temp;
    private readonly string _machine;
    private readonly string _work;
    private readonly Launcher _launcher = new();
    private readonly List<(string Root, string Version, bool? SignIn)> _registered = [];
    private readonly List<string> _steps = [];
    private Func<bool> _close = () => true;
    private bool _isRegistered;
    private Exception? _registerFails;

    public MachineSetupTests() {
      _temp = Directory.CreateDirectory(Path.Join(_root, "Temp")).FullName;
      _machine = Path.Join(_root, "Program Files", "Navpaky");
      _work = Path.Join(_temp, $"navpaky-setup-{_attempt:N}");
    }

    public static TheoryData<Exception> RegistrationFailures => [
        new IOException(),
        new UnauthorizedAccessException(),
        new System.Security.SecurityException(),
        new InvalidOperationException(),
        new NotSupportedException(),
    ];

    public static TheoryData<Exception> CloseFailures => [
        new UnauthorizedAccessException(),
        new System.Security.SecurityException(),
        new InvalidOperationException(),
        new NotSupportedException(),
    ];

    public void Dispose() {
      Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void ArgumentsCarryOnlyTheAttemptAndTheSignInFlag() {
      Assert.Equal(
          ["--all-users-setup", "6f9619ff8b86d011b42d00c04fc964ff", "off"],
          MachineSetup.Arguments(_attempt, signIn: false));
      string[] args = MachineSetup.Arguments(_attempt, signIn: false);

      Assert.Equal<(Guid, bool?, int?)?>((_attempt, false, null), MachineSetup.Parse(args));
    }

    // Design D4 of update-all-users-beside-own-install: a fixed word, no version or path.
    [Fact]
    public void UpdateArgumentsCarryOnlyTheAttempt() {
      string[] args = MachineSetup.UpdateArguments(_attempt, storeLookupFailure: null);

      Assert.Equal(["--all-users-setup", "6f9619ff8b86d011b42d00c04fc964ff", "update"], args);
      Assert.Equal<(Guid, bool?, int?)?>((_attempt, null, null), MachineSetup.Parse(args));
    }

    // Design D6 of close-release-followups: the update doesn't look again, so the wizard's own
    // failed lookup code crosses as a number and nothing else.
    [Theory]
    [InlineData(5, "5")]
    [InlineData(-2147024891, "-2147024891")]
    public void UpdateArgumentsCarryAFailedLookupCode(int code, string text) {
      string[] args = MachineSetup.UpdateArguments(_attempt, code);

      Assert.Equal(
          ["--all-users-setup", "6f9619ff8b86d011b42d00c04fc964ff", "update", text], args);
      Assert.Equal<(Guid, bool?, int?)?>((_attempt, null, code), MachineSetup.Parse(args));
    }

    [Theory]
    [InlineData("update", "five")]
    [InlineData("update", "5 ")]
    [InlineData("update", "")]
    [InlineData("on", "5")]
    [InlineData("off", "5")]
    public void ALookupCodeIsTakenOnlyAsANumberWithAnUpdate(string mode, string code) {
      string[] args = ["--all-users-setup", "6f9619ff8b86d011b42d00c04fc964ff", mode, code];

      Assert.Null(MachineSetup.Parse(args));
    }

    [Fact]
    public async Task AnUpdateLogsTheWizardsFailedLookupCode() {
      _isRegistered = true;
      Installed("0.2.0");
      _launcher.Install = () => Installed("0.4.0");

      Assert.Equal(0, await Setup().RunAsync(_attempt, signIn: null, storeLookupFailure: 5));

      string log = await File.ReadAllTextAsync(
          MachineSetup.LogOf(_temp, _attempt), TestContext.Current.CancellationToken);
      Assert.Contains("Store copy lookup failed: 5", log);
    }

    [Fact]
    public async Task AnUpdateOfAnOlderInstallRunsAndKeepsTheSignInSetup() {
      _isRegistered = true;
      Installed("0.2.0");
      _launcher.Install = () => Installed("0.4.0");

      Assert.Equal(0, await Setup().RunAsync(_attempt, signIn: null));

      Assert.Equal(["extract", "close", "setup"], _steps);
      Assert.Equal([(_machine, "0.4.0", null)], _registered);
    }

    [Theory]
    [InlineData(true, "0.4.0")]
    [InlineData(true, "0.5.0")]
    [InlineData(true, null)]
    [InlineData(false, "0.2.0")]
    public async Task AnUpdateRefusesAnInstallThatIsNoLongerOlderOrRegistered(
        bool registered, string? before) {
      _isRegistered = registered;
      if (before is not null) {
        Installed(before);
      }

      Assert.Equal(
          MachineSetup.NotOlderExitCode, await Setup().RunAsync(_attempt, signIn: null));

      Assert.Equal(["extract", "close"], _steps);
      Assert.Empty(_registered);
      Assert.False(Directory.Exists(_work));
    }

    [Theory]
    [InlineData("--all-users-setup", "not-a-guid", "on")]
    [InlineData("--all-users-setup", "6f9619ff8b86d011b42d00c04fc964ff", "maybe")]
    [InlineData("--other", "6f9619ff8b86d011b42d00c04fc964ff", "on")]
    public void OtherArgumentsAreNotOurs(string first, string second, string third) {
      Assert.Null(MachineSetup.Parse([first, second, third]));
    }

    [Fact]
    public async Task RefusesToRunUnelevated() {
      Assert.Equal(1, await Setup(elevated: false).RunAsync(_attempt, signIn: true));
      Assert.Empty(_steps);
    }

    [Fact]
    public async Task RefusesAWorkFolderThatAlreadyExists() {
      Directory.CreateDirectory(_work);

      Assert.Equal(1, await Setup().RunAsync(_attempt, signIn: true));
      Assert.Empty(_launcher.Runs);
    }

    [Fact]
    public async Task AStoreCopyOfAnyUserStopsTheInstallBeforeAnyChange() {
      MachineSetup setup = Setup(
          store: () => new StorePackageLookup.Found("Invented.Navpaky_abcdefghijklm"));

      Assert.Equal(
          MachineSetup.StoreCopyExitCode, await setup.RunAsync(_attempt, signIn: true));

      Assert.Empty(_steps);
      Assert.Empty(_registered);
      Assert.False(Directory.Exists(_work));
    }

    [Fact]
    public async Task AFailedStoreLookupInstallsAsBefore() {
      _launcher.Install = () => Installed("0.2.0");
      MachineSetup setup = Setup(store: () => new StorePackageLookup.Failed(5));

      Assert.Equal(0, await setup.RunAsync(_attempt, signIn: true));
      string log = await File.ReadAllTextAsync(
          MachineSetup.LogOf(_temp, _attempt), TestContext.Current.CancellationToken);
      Assert.Contains("Store copy lookup failed: 5", log);
    }

    [Fact]
    public async Task AFailedStoreLookupIsLoggedWhenTheExtractionFails() {
      var setup = new MachineSetup(
          elevated: true,
          _ => throw new IOException("disk full"),
          _launcher,
          Register,
          Close,
          _machine,
          _temp) {
        IsRegistered = () => _isRegistered,
        CreateWorkFolder = PlainFolder,
        FindStoreCopy = () => new StorePackageLookup.Failed(5),
      };

      Assert.Equal(1, await setup.RunAsync(_attempt, signIn: true));
      string log = await File.ReadAllTextAsync(
          MachineSetup.LogOf(_temp, _attempt), TestContext.Current.CancellationToken);
      Assert.Contains("Store copy lookup failed: 5", log);
    }

    [Fact]
    public async Task AnUpdateOfTheAllUsersInstallDoesNotLookForTheStoreCopy() {
      _isRegistered = true;
      Installed("0.2.0");
      _launcher.Install = () => Installed("0.4.0");
      MachineSetup setup = Setup(
          store: () => new StorePackageLookup.Found("Invented.Navpaky_abcdefghijklm"));

      Assert.Equal(0, await setup.RunAsync(_attempt, signIn: null));
    }

    [Fact]
    public async Task RunsTheSetupIntoProgramFilesThenRegisters() {
      _launcher.Install = () => Installed("0.2.0");

      Assert.Equal(0, await Setup().RunAsync(_attempt, signIn: true));

      string exe = Path.Join(_work, "Setup.exe");
      Assert.Equal(
          [(exe, $"--silent|--log|{Path.Join(_work, "setup.log")}|--installto|{_machine}")],
          _launcher.Runs.Select(run => (run.Exe, string.Join('|', run.Args))));
      Assert.Equal([(_machine, "0.2.0", (bool?)true)], _registered);
      Assert.False(File.Exists(exe));
    }

    // Velopack's setup kills every Navpaky it finds before any hook runs, so what they had not
    // saved would be lost.
    [Fact]
    public async Task ClosesEveryNavpakyBeforeTheSetupStarts() {
      _launcher.Install = () => Installed("0.2.0");

      await Setup().RunAsync(_attempt, signIn: true);

      Assert.Equal(["extract", "close", "setup"], _steps);
    }

    // Decided before the setup starts: afterwards, the files of a first install are there too.
    [Fact]
    public async Task AFirstInstallSetsUpSignInForEveryUser() {
      _launcher.Install = () => {
        Installed("0.2.0");
        _isRegistered = true;
      };

      await Setup().RunAsync(_attempt, signIn: true);

      Assert.Equal([(_machine, "0.2.0", true)], _registered);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AnUpdateKeepsTheSignInSetup(bool signIn) {
      _isRegistered = true;
      _launcher.Install = () => {
        Installed("0.2.0");
        _isRegistered = false;
      };

      Assert.Equal(0, await Setup().RunAsync(_attempt, signIn));

      Assert.Equal([(_machine, "0.2.0", null)], _registered);
    }

    [Fact]
    public async Task ARetryAfterAnUnfinishedRegistrationIsAFirstInstall() {
      Installed("0.1.0");
      _launcher.Install = () => Installed("0.2.0");

      await Setup().RunAsync(_attempt, signIn: true);

      Assert.Equal([(_machine, "0.2.0", true)], _registered);
    }

    [Theory]
    [MemberData(nameof(RegistrationFailures))]
    public async Task AFailedRegistrationSaysThatTheFilesAreInPlace(Exception failure) {
      _registerFails = failure;
      _launcher.Install = () => Installed("0.2.0");

      Assert.Equal(
          MachineSetup.NotRegisteredExitCode, await Setup().RunAsync(_attempt, signIn: true));
    }

    [Fact]
    public async Task ANavpakyStillRunningStopsTheInstall() {
      _close = () => false;

      Assert.Equal(
          MachineSetup.StillRunningExitCode, await Setup().RunAsync(_attempt, signIn: true));

      AssertNothingChanged();
    }

    // After an error nobody knows whether a Navpaky is running, so the code says nothing of it.
    [Theory]
    [MemberData(nameof(CloseFailures))]
    public async Task AFailedCloseStopsTheInstall(Exception failure) {
      _close = () => throw failure;

      Assert.Equal(
          MachineSetup.NotStartedExitCode, await Setup().RunAsync(_attempt, signIn: true));

      AssertNothingChanged();
    }

    [Fact]
    public async Task AFailedSetupRegistersNothing() {
      _launcher.ExitCode = 1;

      Assert.Equal(1, await Setup().RunAsync(_attempt, signIn: true));
      Assert.Empty(_registered);
      Assert.False(File.Exists(Path.Join(_work, "Setup.exe")));
    }

    // Design D2 of publish-as-folder: the elevated step runs the folder wizard's setup where it is
    // and writes no executable to the temporary folder.
    // Design D7 of publish-as-folder: the unpacked folder is the user's to change.
    [Fact]
    public async Task TheFolderWizardRefusesTheElevatedStep() {
      string own = Path.Join(_root, "Downloads", "NavpakySetup", "payload", "Setup.exe");
      Directory.CreateDirectory(Path.GetDirectoryName(own)!);
      await File.WriteAllTextAsync(own, string.Empty, TestContext.Current.CancellationToken);
      var setup = new MachineSetup(
          elevated: true,
          _ => new SetupFile(own, IsCopy: false),
          _launcher,
          Register,
          Close,
          _machine,
          _temp) {
        IsRegistered = () => _isRegistered,
        CreateWorkFolder = PlainFolder,
        FindStoreCopy = () => new StorePackageLookup.None(),
      };

      Assert.Equal(1, await setup.RunAsync(_attempt, signIn: true));
      Assert.Empty(_launcher.Runs);
      Assert.DoesNotContain("close", _steps);
      Assert.Empty(_registered);
      Assert.True(File.Exists(own));
    }

    [Fact]
    public async Task AnExtractionThatFailsFailsWithoutCrashing() {
      var setup = new MachineSetup(
          elevated: true,
          _ => throw new IOException("disk full"),
          _launcher,
          Register,
          Close,
          _machine,
          _temp) {
        IsRegistered = () => _isRegistered,
        CreateWorkFolder = PlainFolder,
        FindStoreCopy = () => new StorePackageLookup.None(),
      };

      Assert.Equal(1, await setup.RunAsync(_attempt, signIn: true));
      Assert.Empty(_steps);
    }

    // Same-account elevation: the user's unelevated programs could swap Setup.exe in a folder
    // they can write to.
    [Fact]
    public async Task RefusesAWorkFolderThatIsNotAdministratorsOnly() {
      var refusing = new MachineSetup(
          elevated: true,
          _ => throw new InvalidOperationException("must not extract"),
          _launcher,
          Register,
          Close,
          _machine,
          _temp) {
        IsRegistered = () => _isRegistered,
        CreateWorkFolder = _ => false,
        FindStoreCopy = () => new StorePackageLookup.None(),
      };

      Assert.Equal(1, await refusing.RunAsync(_attempt, signIn: true));
      Assert.Empty(_steps);
    }

    // Retry must not start a second setup while the first may still write Program Files.
    [Fact]
    public async Task ASetupThatDoesNotStopReportsThatItMayStillRun() {
      _launcher.NeverExits = true;

      Assert.Equal(
          MachineSetup.MayStillRunExitCode, await Setup().RunAsync(_attempt, signIn: true));
      Assert.Empty(_registered);
    }

    [Fact]
    public async Task ASetupThatLeftNoVersionIsNotRegistered() {
      Assert.Equal(
          MachineSetup.NotRegisteredExitCode, await Setup().RunAsync(_attempt, signIn: true));
      Assert.Empty(_registered);
    }

    // With the real registration, under throwaway keys.
    [Fact]
    public async Task ARetryRegistersAFirstInstall() {
      using var pc = new FakePc(_root);
      _launcher.Install = () => Installed("0.2.0");
      pc.BreakRegistration();

      Assert.Equal(
          MachineSetup.NotRegisteredExitCode,
          await Setup(pc.Install).RunAsync(_attempt, signIn: true));
      Assert.False(pc.Install.IsRegistered(_machine));
      pc.RepairRegistration();

      Assert.Equal(0, await Setup(pc.Install).RunAsync(Guid.NewGuid(), signIn: true));

      Assert.Equal(("0.2.0", true, false), pc.State());
    }

    // The first attempt fails after the files of the new version are in place.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ARetryRegistersAnUpdateAndKeepsTheSignInSetup(bool signInBefore) {
      using var pc = new FakePc(_root);
      _launcher.Install = () => Installed("0.1.0");
      Assert.Equal(0, await Setup(pc.Install).RunAsync(_attempt, signInBefore));
      _launcher.Install = () => {
        Installed("0.2.0");
        pc.WriteVelopackEntry();
      };
      pc.BreakRegistration();

      Assert.Equal(
          MachineSetup.NotRegisteredExitCode,
          await Setup(pc.Install).RunAsync(Guid.NewGuid(), !signInBefore));
      Assert.Equal(("0.1.0", signInBefore, true), pc.State());
      pc.RepairRegistration();

      Assert.Equal(0, await Setup(pc.Install).RunAsync(Guid.NewGuid(), !signInBefore));

      Assert.Equal(("0.2.0", signInBefore, false), pc.State());
    }

    // Tests run unelevated: a plain folder stands in for the administrators-only one.
    private static bool PlainFolder(string path) {
      Directory.CreateDirectory(path);
      return true;
    }

    private void Register(string root, string version, bool? signIn) {
      if (_registerFails is not null) {
        throw _registerFails;
      }

      _registered.Add((root, version, signIn));
    }

    private bool Close() {
      _steps.Add("close");
      return _close();
    }

    // The messages for these say so: no setup, no registration, no files left.
    private void AssertNothingChanged() {
      Assert.Equal(["extract", "close"], _steps);
      Assert.Empty(_registered);
      Assert.False(Directory.Exists(_work));
      Assert.False(Directory.Exists(_machine));
    }

    private MachineSetup Setup(MachineInstall install) {
      return Setup(true, install.Register, () => install.IsRegistered(_machine));
    }

    private MachineSetup Setup(
        bool elevated = true, Func<StorePackageLookup>? store = null) {
      return Setup(elevated, Register, () => _isRegistered, store);
    }

    private MachineSetup Setup(
        bool elevated,
        Action<string, string, bool?> register,
        Func<bool> isRegistered,
        Func<StorePackageLookup>? store = null) {
      _launcher.Started = () => _steps.Add("setup");
      return new MachineSetup(
          elevated,
          folder => {
            _steps.Add("extract");
            string exe = Path.Join(folder, "Setup.exe");
            File.WriteAllText(exe, string.Empty);
            return new SetupFile(exe, IsCopy: true);
          },
          _launcher,
          register,
          Close,
          _machine,
          _temp) {
        IsRegistered = isRegistered,
        CreateWorkFolder = PlainFolder,
        Timeout = TimeSpan.FromMilliseconds(10),
        KillWait = TimeSpan.FromMilliseconds(10),
        OwnVersion = "0.4.0",
        FindStoreCopy = store ?? (() => new StorePackageLookup.None()),
      };
    }

    private void Installed(string version) {
      string current = Directory.CreateDirectory(Path.Join(_machine, "current")).FullName;
      File.WriteAllText(
          Path.Join(current, "sq.version"),
          $"<package><metadata><version>{version}</version></metadata></package>");
      File.WriteAllBytes(Path.Join(_machine, "Navpaky.exe"), [0x4D, 0x5A]);
    }

    // The real registration, with throwaway keys and Start menus. It can't finish while the
    // shared Start menu is missing.
    private sealed class FakePc : IDisposable {
      private const string _entry = @"Microsoft\Windows\CurrentVersion\Uninstall\navpaky-app";
      private const string _machineEntry = @"Microsoft\Windows\CurrentVersion\Uninstall\Navpaky";
      private const string _activeSetup =
          @"Microsoft\Active Setup\Installed Components\Navpaky";

      private readonly string _keys = $@"Software\Navpaky.Tests\{Guid.NewGuid():N}";
      private readonly string _common;

      public FakePc(string folder) {
        _common = Directory.CreateDirectory(Path.Join(folder, "Common")).FullName;
        Install = new MachineInstall(
            new RegistryRoot(Registry.CurrentUser, $@"{_keys}\Machine"),
            new RegistryRoot(Registry.CurrentUser, $@"{_keys}\User"),
            _common,
            Directory.CreateDirectory(Path.Join(folder, "User")).FullName);
      }

      public MachineInstall Install { get; }

      public void BreakRegistration() {
        Directory.Delete(_common, recursive: true);
      }

      public void RepairRegistration() {
        Directory.CreateDirectory(_common);
      }

      public void WriteVelopackEntry() {
        Registry.CurrentUser.CreateSubKey($@"{_keys}\User\{_entry}").Dispose();
      }

      public (string? Version, bool SignIn, bool VelopackEntry) State() {
        using RegistryKey? entry =
            Registry.CurrentUser.OpenSubKey($@"{_keys}\Machine\{_machineEntry}");
        using RegistryKey? signIn =
            Registry.CurrentUser.OpenSubKey($@"{_keys}\Machine\{_activeSetup}");
        using RegistryKey? velopack =
            Registry.CurrentUser.OpenSubKey($@"{_keys}\User\{_entry}");
        return (
            entry?.GetValue("DisplayVersion") as string, signIn is not null, velopack is not null);
      }

      public void Dispose() {
        Registry.CurrentUser.DeleteSubKeyTree(_keys, throwOnMissingSubKey: false);
      }
    }

    private sealed class Launcher : ISetupLauncher {
      public List<(string Exe, IReadOnlyList<string> Args)> Runs { get; } = [];

      public int ExitCode { get; set; }

      public bool NeverExits { get; set; }

      public Action Install { get; set; } = () => { };

      public Action Started { get; set; } = () => { };

      public ISetupProcess Start(string exe, IReadOnlyList<string> args) {
        Runs.Add((exe, args));
        Started();
        Install();
        return new Done(ExitCode, NeverExits);
      }

      private sealed class Done(int exitCode, bool neverExits) : ISetupProcess {
        public int ExitCode => exitCode;

        public Task<bool> WaitForExitAsync(TimeSpan timeout) {
          return Task.FromResult(!neverExits);
        }

        public void KillTree() {
        }

        public void Dispose() {
        }
      }
    }
  }
}
