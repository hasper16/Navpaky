using System.ComponentModel;
using System.IO;
using Navpaky.Setup.Install;
using Xunit;

namespace Navpaky.Setup.Tests {
  // Design D1 and D2 of fix-failed-install-restart.
  public sealed class RunningCopyTests : IDisposable {
    private const int _session = 3;

    private readonly string _root = Directory.CreateTempSubdirectory("navpaky-running").FullName;
    private readonly string _app;
    private readonly List<string> _started = [];

    public RunningCopyTests() {
      _app = Path.Join(_root, "current", "Navpaky.App.exe");
      Directory.CreateDirectory(Path.GetDirectoryName(_app)!);
      File.WriteAllText(_app, string.Empty);
    }

    public void Dispose() {
      Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void ACopyFromTheRootInThisSessionRuns() {
      Assert.True(Copy((_session, _app)).Runs(_root));
    }

    [Fact]
    public void CopiesElsewhereOrInOtherSessionsDoNotRun() {
      RunningCopy copy = Copy(
          (_session + 1, _app),
          (_session, _root + "-other\\current\\Navpaky.App.exe"),
          (_session, string.Empty));

      Assert.False(copy.Runs(_root));
    }

    [Fact]
    public void StartRunsTheCurrentAppOfTheRoot() {
      Assert.True(Copy().Start(_root));
      Assert.Equal([_app], _started);
    }

    [Fact]
    public void AnElevatedWizardStartsNothing() {
      RunningCopy copy = Copy() with { Elevated = true };

      Assert.False(copy.Start(_root));
      Assert.Empty(_started);
    }

    [Fact]
    public void AMissingAppStartsNothing() {
      File.Delete(_app);

      Assert.False(Copy().Start(_root));
      Assert.Empty(_started);
    }

    [Fact]
    public void AFailedStartReportsFalse() {
      RunningCopy copy = Copy() with { StartApp = _ => throw new Win32Exception(5) };

      Assert.False(copy.Start(_root));
    }

    // The real listing: no Navpaky runs from a fresh temporary folder.
    [Fact]
    public void NoNavpakyRunsFromAFreshFolder() {
      Assert.False(new RunningCopy().Runs(_root));
    }

    // The real start of a file that is no program fails without starting anything.
    [Fact]
    public void AnAppThatIsNoProgramReportsFalse() {
      Assert.False(new RunningCopy().Start(_root));
    }

    private RunningCopy Copy(params (int Session, string Path)[] processes) {
      return new RunningCopy {
        Elevated = false,
        Session = _session,
        Processes = () => processes,
        StartApp = _started.Add,
      };
    }
  }
}
