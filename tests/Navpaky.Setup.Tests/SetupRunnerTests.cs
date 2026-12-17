using System.IO;
using Navpaky.Core;
using Navpaky.Setup.Install;
using Xunit;

namespace Navpaky.Setup.Tests {
  public sealed class SetupRunnerTests : IDisposable {
    private static readonly Guid _attempt = Guid.Parse("6f9619ff-8b86-d011-b42d-00c04fc964ff");

    private readonly string _root = Directory.CreateTempSubdirectory("navpaky-runner").FullName;
    private readonly DataFolderPair _data;
    private readonly InstallChoices _choices;
    private readonly string _log;
    private readonly List<string> _extractedTo = [];
    private readonly string _self;

    public SetupRunnerTests() {
      _data = new DataFolderPair(
          Path.Join(_root, "Roaming", "Navpaky"), Path.Join(_root, "Local", "Navpaky"));
      _choices = new InstallChoices(
          _attempt, UiLanguage.English, LaunchAtSignIn: true, DesktopShortcut: false,
          KeptData.New, Path.Join(_root, "Programs", "Navpaky"));
      _log = Path.Join(_root, "setup.log");
      _self = Path.Join(_root, "Downloads", "NavpakySetup.exe");
    }

    // A stopped cmd.exe child can hold seen-args.txt for a moment after the kill (a CI flake).
    public void Dispose() {
      for (int attempt = 1; attempt < 10; attempt++) {
        try {
          Directory.Delete(_root, recursive: true);
          return;
        } catch (IOException) {
          Thread.Sleep(200);
        }
      }

      Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public async Task ASetupThatAppliedTheChoicesSucceeds() {
      SetupRunner runner = Runner(Stub(exitCode: 0, acknowledge: true));
      List<SetupPhase> phases = [];

      SetupOutcome outcome = await runner.RunAsync(
          _choices, InstallMode.JustForMe, _data, _log, new Collect(phases));

      Assert.Equal(SetupOutcome.Succeeded, outcome);
      Assert.Equal([SetupPhase.Copying, SetupPhase.Applying, SetupPhase.Finishing], phases);
    }

    [Fact]
    public async Task TheChoicesAreWrittenBeforeSetupStarts() {
      SetupRunner runner = Runner(Stub(exitCode: 0, acknowledge: true));

      await ForMe(runner);

      string seen = await File.ReadAllTextAsync(
          Path.Join(_root, "seen-choices.txt"), TestContext.Current.CancellationToken);
      Assert.Equal(_choices, InstallChoices.Parse(seen));
    }

    [Fact]
    public async Task SetupRunsSilentlyIntoTheFolderWithoutExtraArguments() {
      SetupRunner runner = Runner(Stub(exitCode: 0, acknowledge: true));

      await ForMe(runner);

      string[] args = await File.ReadAllLinesAsync(
          Path.Join(_root, "seen-args.txt"), TestContext.Current.CancellationToken);
      Assert.Equal(["--silent", "--log", _log, "--installto", _choices.InstallFolder], args);
    }

    [Fact]
    public async Task ExitZeroWithoutTheAcknowledgementFails() {
      SetupRunner runner = Runner(Stub(exitCode: 0, acknowledge: false));

      Assert.Equal(
          SetupOutcome.Failed, await ForMe(runner));
    }

    [Fact]
    public async Task AnErrorExitFails() {
      SetupRunner runner = Runner(Stub(exitCode: 3, acknowledge: true));

      Assert.Equal(
          SetupOutcome.Failed, await ForMe(runner));
    }

    [Fact]
    public async Task ASetupThatRunsTooLongIsStoppedAndReportedAsFailed() {
      var runner = new SetupRunner(
          Extract(Stub(exitCode: 0, acknowledge: true, sleepSeconds: 60)),
          new ProcessSetupLauncher()) {
        Timeout = TimeSpan.FromSeconds(1),
      };

      Assert.Equal(
          SetupOutcome.Failed, await ForMe(runner));
      Assert.False(File.Exists(Path.Join(_root, "finished.txt")));
    }

    [Fact]
    public async Task ASetupThatSurvivesTheStopMayStillBeRunning() {
      var stubborn = new StubbornLauncher();
      SetupRunner runner = new SetupRunner(Extract(Stub(0, acknowledge: true)), stubborn) {
        Timeout = TimeSpan.FromMilliseconds(200),
        KillWait = TimeSpan.FromMilliseconds(200),
      };

      SetupOutcome outcome = await ForMe(runner);

      Assert.Equal(SetupOutcome.MayStillRun, outcome);
      Assert.True(stubborn.Killed);
    }

    // Stopping can fail (access denied, part of the tree gone); the wait afterwards decides.
    [Fact]
    public async Task AStopThatThrowsStillEndsAsMayStillRun() {
      var stubborn = new StubbornLauncher { KillFails = true };
      var runner = new SetupRunner(Extract(Stub(0, acknowledge: true)), stubborn) {
        Timeout = TimeSpan.FromMilliseconds(200),
        KillWait = TimeSpan.FromMilliseconds(200),
      };

      SetupOutcome outcome = await ForMe(runner);

      Assert.Equal(SetupOutcome.MayStillRun, outcome);
    }

    // Task 9.1, design D3: Velopack stops a hook that overruns its 30 s, for example while an
    // antivirus scans the new app on its first start, and still exits 0.
    [Fact]
    public async Task AStoppedHookIsRunAgainAndTheInstallSucceeds() {
      var hook = new HookLauncher(Acknowledgement());
      SetupRunner runner = new(Extract(Stub(exitCode: 0, acknowledge: false)), hook);
      Installed();

      SetupOutcome outcome = await ForMe(runner);

      Assert.Equal(SetupOutcome.Succeeded, outcome);
      Assert.Equal(
          [(AppExe(), "--veloapp-install|0.1.0")],
          hook.Runs.Select(run => (run.Exe, string.Join('|', run.Args))));
    }

    [Fact]
    public async Task AHookThatFailsAgainFails() {
      var hook = new HookLauncher(null);
      SetupRunner runner = new(Extract(Stub(exitCode: 0, acknowledge: false)), hook);
      Installed();

      Assert.Equal(
          SetupOutcome.Failed, await ForMe(runner));
      Assert.Single(hook.Runs);
    }

    // It can still change the data or acknowledge, so nothing may be put back or retried.
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task AHookRunAgainThatDoesNotStopMayStillRun(bool forAllUsers, bool killFails) {
      var hook = new HookLauncher(null) { Survives = true, KillFails = killFails };

      Assert.Equal(SetupOutcome.MayStillRun, await RunWithStubbornHook(hook, forAllUsers));
      Assert.Single(hook.Runs);
      Assert.True(hook.Killed);
    }

    // The hook acknowledges last, once every choice is applied.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AHookThatAcknowledgedButDoesNotStopIsASuccess(bool forAllUsers) {
      var hook = new HookLauncher(Acknowledgement()) { Survives = true };

      Assert.Equal(SetupOutcome.Succeeded, await RunWithStubbornHook(hook, forAllUsers));
    }

    // Too slow, but the stop worked: the wizard may put the data back and offer Retry.
    [Fact]
    public async Task AHookRunAgainThatIsStoppedFails() {
      var hook = new HookLauncher(null) { Survives = true, DiesWhenKilled = true };

      Assert.Equal(SetupOutcome.Failed, await RunWithStubbornHook(hook, forAllUsers: false));
      Assert.True(hook.Killed);
    }

    [Fact]
    public async Task WithoutTheInstalledAppTheHookIsNotRunAgain() {
      var hook = new HookLauncher(Acknowledgement());
      SetupRunner runner = new(Extract(Stub(exitCode: 0, acknowledge: false)), hook);

      Assert.Equal(
          SetupOutcome.Failed, await ForMe(runner));
      Assert.Empty(hook.Runs);
    }

    [Fact]
    public async Task WithoutTheVersionInTheLogTheHookIsNotRunAgain() {
      var hook = new HookLauncher(Acknowledgement());
      SetupRunner runner = new(
          Extract(Stub(exitCode: 0, acknowledge: false, version: null)), hook);
      Installed();

      Assert.Equal(
          SetupOutcome.Failed, await ForMe(runner));
      Assert.Empty(hook.Runs);
    }

    [Fact]
    public async Task AnAcknowledgedInstallRunsNoHookAgain() {
      var hook = new HookLauncher(Acknowledgement());
      SetupRunner runner = new(Extract(Stub(exitCode: 0, acknowledge: true)), hook);
      Installed();

      Assert.Equal(
          SetupOutcome.Succeeded, await ForMe(runner));
      Assert.Empty(hook.Runs);
    }

    // A poll after the log is complete must not report the phases a second time (a CI flake).
    [Fact]
    public async Task EachPhaseIsReportedOnceInOrder() {
      CancellationToken cancel = TestContext.Current.CancellationToken;
      string[] log = [
          "[INFO] Extracting Update.exe...",
          "[INFO] Starting process install hook",
          "[INFO] Installation completed successfully!"];
      await File.WriteAllLinesAsync(_log, log, cancel);
      Directory.CreateDirectory(_data.Local);
      await File.WriteAllTextAsync(Acknowledgement(), string.Empty, cancel);
      SetupRunner runner = new(Extract(Stub(0, acknowledge: true)), new LateExit());
      var phases = new Recorded();

      await runner.RunAsync(_choices, InstallMode.JustForMe, _data, _log, phases);

      Assert.Equal([SetupPhase.Copying, SetupPhase.Applying, SetupPhase.Finishing], phases.All);
    }

    // Design D3 of update-all-users-beside-own-install: no choices cross, and the hook isn't run
    // again; the elevated step's exit code decides.
    // Design D6 of close-release-followups.
    [Fact]
    public async Task TheAllUsersUpdateHandsTheFailedLookupCodeOver() {
      var elevated = new ElevatedFake(0, acknowledgement: null);
      SetupRunner runner = new(Extract(Stub(0, acknowledge: true)), new HookLauncher(null)) {
        Elevated = elevated,
        Self = _self,
        StoreLookupFailure = 5,
      };

      await runner.RunAsync(_choices, InstallMode.AllUsersUpdate, _data, _log, progress: null);

      Assert.Equal(
          [(_self, "--all-users-setup|6f9619ff8b86d011b42d00c04fc964ff|update|5")],
          elevated.Runs.Select(run => (run.Exe, string.Join('|', run.Args))));
    }

    [Fact]
    public async Task TheAllUsersUpdateHandsNoChoicesOver() {
      Directory.CreateDirectory(_data.Local);
      string handOff = Path.Join(_data.Local, InstallChoices.FileName);
      await File.WriteAllTextAsync(handOff, "{}", TestContext.Current.CancellationToken);
      var elevated = new ElevatedFake(0, acknowledgement: null);
      var launcher = new HookLauncher(null);
      SetupRunner runner = new(Extract(Stub(0, acknowledge: true)), launcher) {
        Elevated = elevated,
        Self = _self,
      };

      SetupOutcome outcome = await runner.RunAsync(
          _choices, InstallMode.AllUsersUpdate, _data, _log, progress: null);

      Assert.Equal(SetupOutcome.Succeeded, outcome);
      Assert.False(File.Exists(handOff));
      Assert.Equal(
          [(_self, "--all-users-setup|6f9619ff8b86d011b42d00c04fc964ff|update")],
          elevated.Runs.Select(run => (run.Exe, string.Join('|', run.Args))));
      Assert.Empty(launcher.Runs);
    }

    [Theory]
    [InlineData(1, SetupOutcome.Failed)]
    [InlineData(MachineSetup.NotOlderExitCode, SetupOutcome.Failed)]
    [InlineData(MachineSetup.NotRegisteredExitCode, SetupOutcome.NotRegistered)]
    [InlineData(MachineSetup.StoreCopyExitCode, SetupOutcome.StoreCopyFound)]
    public async Task AFailedAllUsersUpdateSaysWhy(int exitCode, object expected) {
      SetupRunner runner = new(Extract(Stub(0, acknowledge: true)), new ProcessSetupLauncher()) {
        Elevated = new ElevatedFake(exitCode, acknowledgement: null),
        Self = _self,
      };

      SetupOutcome outcome = await runner.RunAsync(
          _choices, InstallMode.AllUsersUpdate, _data, _log, progress: null);

      Assert.Equal(expected, outcome);
    }

    [Fact]
    public async Task AHandOffThatCantBeDeletedStartsNothing() {
      Directory.CreateDirectory(Path.Join(_data.Local, InstallChoices.FileName));
      var elevated = new ElevatedFake(0, acknowledgement: null);
      SetupRunner runner = new(Extract(Stub(0, acknowledge: true)), new ProcessSetupLauncher()) {
        Elevated = elevated,
        Self = _self,
      };

      SetupOutcome outcome = await runner.RunAsync(
          _choices, InstallMode.AllUsersUpdate, _data, _log, progress: null);

      Assert.Equal(SetupOutcome.Failed, outcome);
      Assert.Empty(elevated.Runs);
    }

    // Task 5.1 of add-machine-wide-install: only the attempt and a flag cross the elevation.
    [Fact]
    public async Task ForAllUsersTheWizardStartsItselfElevated() {
      var elevated = new ElevatedFake(0, Acknowledgement());
      SetupRunner runner = new(Extract(Stub(0, acknowledge: true)), new ProcessSetupLauncher()) {
        Elevated = elevated,
        Self = _self,
      };

      SetupOutcome outcome = await runner.RunAsync(
          _choices, InstallMode.AllUsers, _data, _log, progress: null);

      Assert.Equal(SetupOutcome.Succeeded, outcome);
      Assert.Equal(
          [(_self, "--all-users-setup|6f9619ff8b86d011b42d00c04fc964ff|on")],
          elevated.Runs.Select(run => (run.Exe, string.Join('|', run.Args))));
      Assert.Empty(_extractedTo);
    }

    [Fact]
    public async Task ForAllUsersAFailedElevatedSetupFails() {
      SetupRunner runner = new(Extract(Stub(0, acknowledge: true)), new ProcessSetupLauncher()) {
        Elevated = new ElevatedFake(1, Acknowledgement()),
        Self = _self,
      };

      Assert.Equal(
          SetupOutcome.Failed,
          await runner.RunAsync(_choices, InstallMode.AllUsers, _data, _log, progress: null));
    }

    [Fact]
    public async Task ForAllUsersASetupThatMayStillRunIsNotRetried() {
      SetupRunner runner = new(Extract(Stub(0, acknowledge: true)), new ProcessSetupLauncher()) {
        Elevated = new ElevatedFake(MachineSetup.MayStillRunExitCode, Acknowledgement()),
        Self = _self,
      };

      Assert.Equal(
          SetupOutcome.MayStillRun,
          await runner.RunAsync(_choices, InstallMode.AllUsers, _data, _log, progress: null));
    }

    [Theory]
    [InlineData(MachineSetup.StillRunningExitCode, SetupOutcome.StillRunning)]
    [InlineData(MachineSetup.NotStartedExitCode, SetupOutcome.NotStarted)]
    public async Task ForAllUsersASetupThatDidNotStartSaysWhy(int exitCode, object expected) {
      SetupRunner runner = new(Extract(Stub(0, acknowledge: true)), new ProcessSetupLauncher()) {
        Elevated = new ElevatedFake(exitCode, Acknowledgement()),
        Self = _self,
      };

      Assert.Equal(
          (SetupOutcome)expected,
          await runner.RunAsync(_choices, InstallMode.AllUsers, _data, _log, progress: null));
    }

    // Not a success, even with the hook's acknowledgement, and the hook doesn't run again.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ForAllUsersAnInstallThatWasNotRegisteredIsNotASuccess(bool acknowledged) {
      var hook = new HookLauncher(Acknowledgement());
      SetupRunner runner = new(Extract(Stub(0, acknowledge: true)), hook) {
        Elevated = new ElevatedFake(
            MachineSetup.NotRegisteredExitCode, acknowledged ? Acknowledgement() : null),
        Self = _self,
      };
      Installed("0.3.0");

      Assert.Equal(
          SetupOutcome.NotRegistered,
          await runner.RunAsync(_choices, InstallMode.AllUsers, _data, _log, progress: null));
      Assert.Empty(hook.Runs);
    }

    // The unelevated wizard can't stop the elevated one, so this is the usual timeout.
    [Fact]
    public async Task ForAllUsersAnElevatedSetupStillRunningMayStillRun() {
      SetupRunner runner = new(Extract(Stub(0, acknowledge: true)), new ProcessSetupLauncher()) {
        Elevated = new StubbornLauncher { KillFails = true },
        Self = _self,
        Timeout = TimeSpan.FromMilliseconds(200),
        KillWait = TimeSpan.FromMilliseconds(200),
      };

      Assert.Equal(
          SetupOutcome.MayStillRun,
          await runner.RunAsync(_choices, InstallMode.AllUsers, _data, _log, progress: null));
    }

    // An administrator's own account ran the elevated hook without this user's choices.
    [Fact]
    public async Task ForAllUsersTheHookRunsAgainAsThisUserWithTheInstalledVersion() {
      var hook = new HookLauncher(Acknowledgement());
      SetupRunner runner = new(Extract(Stub(0, acknowledge: true)), hook) {
        Elevated = new ElevatedFake(0, acknowledgement: null),
        Self = _self,
      };
      Installed("0.3.0");

      SetupOutcome outcome = await runner.RunAsync(
          _choices, InstallMode.AllUsers, _data, _log, progress: null);

      Assert.Equal(SetupOutcome.Succeeded, outcome);
      Assert.Equal(
          [(AppExe(), "--veloapp-install|0.3.0")],
          hook.Runs.Select(run => (run.Exe, string.Join('|', run.Args))));
    }

    // Design D2 of publish-as-folder.
    [Fact]
    public async Task TheFolderWizardsOwnSetupRunsInPlaceAndStays() {
      string own = Path.Join(_root, "Downloads", "payload", "setup.cmd");
      Directory.CreateDirectory(Path.GetDirectoryName(own)!);
      await File.WriteAllTextAsync(
          own, Stub(exitCode: 0, acknowledge: true), TestContext.Current.CancellationToken);
      var runner = new SetupRunner(
          _ => new SetupFile(own, IsCopy: false), new ProcessSetupLauncher());

      Assert.Equal(SetupOutcome.Succeeded, await ForMe(runner));
      Assert.True(File.Exists(own));
    }

    [Fact]
    public async Task AFolderWizardWithoutItsSetupFailsAndInstallsNothing() {
      var runner = new SetupRunner(
          _ => throw new FileNotFoundException("The wizard's folder holds no setup."),
          new ProcessSetupLauncher());

      await Assert.ThrowsAsync<FileNotFoundException>(() => ForMe(runner));
      Assert.False(Directory.Exists(_choices.InstallFolder));
    }

    [Fact]
    public async Task TheTemporaryCopyOfSetupIsDeleted() {
      SetupRunner runner = Runner(Stub(exitCode: 0, acknowledge: true));

      await ForMe(runner);

      Assert.Single(_extractedTo);
      Assert.False(Directory.Exists(_extractedTo[0]));
    }

    private Task<SetupOutcome> RunWithStubbornHook(HookLauncher hook, bool forAllUsers) {
      var runner = new SetupRunner(Extract(Stub(exitCode: 0, acknowledge: false)), hook) {
        Elevated = new ElevatedFake(0, acknowledgement: null),
        Self = _self,
      };
      Installed("0.1.0");
      return runner.RunAsync(
          _choices,
          forAllUsers ? InstallMode.AllUsers : InstallMode.JustForMe,
          _data,
          _log,
          progress: null);
    }

    private Task<SetupOutcome> ForMe(SetupRunner runner) {
      return runner.RunAsync(_choices, InstallMode.JustForMe, _data, _log, progress: null);
    }

    private SetupRunner Runner(string stub) {
      return new SetupRunner(Extract(stub), new ProcessSetupLauncher());
    }

    // Puts the stub where the embedded setup would go.
    private Func<string, SetupFile> Extract(string stub) {
      return folder => {
        _extractedTo.Add(folder);
        string exe = Path.Join(folder, "setup.cmd");
        File.WriteAllText(exe, stub);
        return new SetupFile(exe, IsCopy: true);
      };
    }

    // A batch file standing in for Velopack's setup: it records what it saw, writes the log
    // lines the runner follows, and acknowledges like the install hook when asked to.
    private string Stub(
        int exitCode, bool acknowledge, int sleepSeconds = 0, string? version = "0.1.0") {
      string choices = Path.Join(_data.Local, InstallChoices.FileName);
      string ack = Path.Join(_data.Local, _choices.AcknowledgementName);
      return string.Join(
          "\r\n",
          "@echo off",
          ":next",
          "if \"%~1\"==\"\" goto done",
          $"echo %~1>> \"{Path.Join(_root, "seen-args.txt")}\"",
          "shift",
          "goto next",
          ":done",
          $"copy /y \"{choices}\" \"{Path.Join(_root, "seen-choices.txt")}\" >nul",
          version is null ? "rem" : $"echo [INFO]     Package Version: {version}>> \"{_log}\"",
          $"echo [INFO] Extracting Update.exe...>> \"{_log}\"",
          sleepSeconds > 0 ? $"ping -n {sleepSeconds + 1} 127.0.0.1 >nul" : "rem",
          $"echo [INFO] Starting process install hook>> \"{_log}\"",
          acknowledge ? $"type nul > \"{ack}\"" : "rem",
          $"echo [INFO] Installation completed successfully!>> \"{_log}\"",
          $"type nul > \"{Path.Join(_root, "finished.txt")}\"",
          $"exit /b {exitCode}");
    }

    private string Acknowledgement() {
      return Path.Join(_data.Local, _choices.AcknowledgementName);
    }

    private string AppExe() {
      return Path.Join(_choices.InstallFolder, "current", "Navpaky.App.exe");
    }

    // What Velopack's setup leaves behind even when it stopped the hook; the version file is
    // the package manifest Velopack keeps beside the app.
    private void Installed(string? version = null) {
      Directory.CreateDirectory(Path.GetDirectoryName(AppExe())!);
      File.WriteAllText(AppExe(), string.Empty);
      if (version is not null) {
        string manifest = $"<package><metadata><version>{version}</version></metadata></package>";
        File.WriteAllText(Path.Join(Path.GetDirectoryName(AppExe())!, "sq.version"), manifest);
      }
    }

    private sealed class Collect(List<SetupPhase> phases) : IProgress<SetupPhase> {
      public void Report(SetupPhase value) {
        if (phases.Count == 0 || phases[^1] != value) {
          phases.Add(value);
        }
      }
    }

    // Runs the setup stub for real and stands in for the installed app when the runner starts
    // its install hook again, acknowledging like the hook when asked to.
    private sealed class HookLauncher(string? acknowledgement) : ISetupLauncher {
      private readonly ProcessSetupLauncher _setup = new();

      public List<(string Exe, IReadOnlyList<string> Args)> Runs { get; } = [];

      public bool Survives { get; init; }

      public bool DiesWhenKilled { get; init; }

      public bool KillFails { get; init; }

      public bool Killed { get; private set; }

      public ISetupProcess Start(string exe, IReadOnlyList<string> args) {
        if (!exe.EndsWith("Navpaky.App.exe", StringComparison.Ordinal)) {
          return _setup.Start(exe, args);
        }

        Runs.Add((exe, args));
        if (acknowledgement is not null) {
          File.WriteAllText(acknowledgement, string.Empty);
        }

        return new Hook(this);
      }

      private sealed class Hook(HookLauncher launcher) : ISetupProcess {
        public int ExitCode => 0;

        public Task<bool> WaitForExitAsync(TimeSpan timeout) {
          return Task.FromResult(
              !launcher.Survives || (launcher.Killed && launcher.DiesWhenKilled));
        }

        public void KillTree() {
          launcher.Killed = true;
          if (launcher.KillFails) {
            throw new System.ComponentModel.Win32Exception(5);
          }
        }

        public void Dispose() {
        }
      }
    }

    // Every phase as reported, without dropping repeats.
    private sealed class Recorded : IProgress<SetupPhase> {
      public List<SetupPhase> All { get; } = [];

      public void Report(SetupPhase value) {
        All.Add(value);
      }
    }

    // A setup that exits only after two more polls of its finished log.
    private sealed class LateExit : ISetupLauncher {
      public ISetupProcess Start(string exe, IReadOnlyList<string> args) {
        return new Process();
      }

      private sealed class Process : ISetupProcess {
        private int _waits;

        public int ExitCode => 0;

        public Task<bool> WaitForExitAsync(TimeSpan timeout) {
          return Task.FromResult(++_waits > 2);
        }

        public void KillTree() {
        }

        public void Dispose() {
        }
      }
    }

    // The elevated wizard: records how it was started and acknowledges like the hook when asked.
    private sealed class ElevatedFake(int exitCode, string? acknowledgement) : ISetupLauncher {
      public List<(string Exe, IReadOnlyList<string> Args)> Runs { get; } = [];

      public ISetupProcess Start(string exe, IReadOnlyList<string> args) {
        Runs.Add((exe, args));
        if (acknowledgement is not null) {
          File.WriteAllText(acknowledgement, string.Empty);
        }

        return new Done(exitCode);
      }

      private sealed class Done(int exitCode) : ISetupProcess {
        public int ExitCode => exitCode;

        public Task<bool> WaitForExitAsync(TimeSpan timeout) {
          return Task.FromResult(true);
        }

        public void KillTree() {
        }

        public void Dispose() {
        }
      }
    }

    // A setup process that never exits, even when stopped.
    private sealed class StubbornLauncher : ISetupLauncher {
      public bool Killed { get; private set; }

      public bool KillFails { get; init; }

      public ISetupProcess Start(string exe, IReadOnlyList<string> args) {
        return new Stubborn(this);
      }

      private sealed class Stubborn(StubbornLauncher owner) : ISetupProcess {
        // As System.Diagnostics.Process: a running process has no exit code.
        public int ExitCode => throw new InvalidOperationException("Still running.");

        public async Task<bool> WaitForExitAsync(TimeSpan timeout) {
          await Task.Delay(timeout);
          return false;
        }

        public void KillTree() {
          owner.Killed = true;
          if (owner.KillFails) {
            throw new AggregateException(new System.ComponentModel.Win32Exception(5));
          }
        }

        public void Dispose() {
        }
      }
    }
  }
}
