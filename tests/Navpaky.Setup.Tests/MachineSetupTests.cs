using System.IO;
using Navpaky.Setup.Install;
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

      Assert.Equal((_attempt, false), MachineSetup.Parse(args));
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
    public async Task AFailedRegistrationFailsTheInstall(Exception failure) {
      _registerFails = failure;
      _launcher.Install = () => Installed("0.2.0");

      Assert.Equal(1, await Setup().RunAsync(_attempt, signIn: true));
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

    [Fact]
    public async Task AnExtractionThatFailsFailsWithoutCrashing() {
      var setup = new MachineSetup(
          elevated: true,
          _ => throw new IOException("disk full"),
          _launcher,
          Register,
          Close,
          _machine,
          _temp) { IsRegistered = () => _isRegistered, CreateWorkFolder = PlainFolder };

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
          _temp) { IsRegistered = () => _isRegistered, CreateWorkFolder = _ => false };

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
    public async Task ASetupThatLeftNoVersionFails() {
      Assert.Equal(1, await Setup().RunAsync(_attempt, signIn: true));
      Assert.Empty(_registered);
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

    private MachineSetup Setup(bool elevated = true) {
      _launcher.Started = () => _steps.Add("setup");
      return new MachineSetup(
          elevated,
          folder => {
            _steps.Add("extract");
            string exe = Path.Join(folder, "Setup.exe");
            File.WriteAllText(exe, string.Empty);
            return exe;
          },
          _launcher,
          Register,
          Close,
          _machine,
          _temp) {
        IsRegistered = () => _isRegistered,
        CreateWorkFolder = PlainFolder,
        Timeout = TimeSpan.FromMilliseconds(10),
        KillWait = TimeSpan.FromMilliseconds(10),
      };
    }

    private void Installed(string version) {
      string current = Directory.CreateDirectory(Path.Join(_machine, "current")).FullName;
      File.WriteAllText(
          Path.Join(current, "sq.version"),
          $"<package><metadata><version>{version}</version></metadata></package>");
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
