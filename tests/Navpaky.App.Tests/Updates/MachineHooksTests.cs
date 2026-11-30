using Navpaky.App.Updates;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  public sealed class MachineHooksTests {
    private readonly List<string> _steps = [];
    private bool _othersExit;
    private bool _othersStop;
    private Exception? _raiseFails;

    public static TheoryData<Exception> RaiseFailures => [
        new UnauthorizedAccessException(),
        new System.Security.SecurityException(),
        new System.IO.IOException(),
        new InvalidOperationException(),
    ];

    [Fact]
    public void AfterUpdateRefreshesTheEntryWithTheNewVersion() {
      Hooks().AfterUpdate("0.2.0");

      Assert.Equal(["entry 0.2.0"], _steps);
    }

    [Fact]
    public void AsksOthersToCloseAndWaits() {
      _othersExit = true;

      Assert.True(Hooks().CloseOthers());

      Assert.Equal(["raise", "wait 10", "lower"], _steps);
    }

    // Kill returns before the process is gone; the update must not start on a locked folder.
    [Fact]
    public void StopsTheOnesThatDidNotCloseAndWaitsForThemToGo() {
      _othersStop = true;

      Assert.True(Hooks().CloseOthers());

      Assert.Equal(["raise", "wait 10", "stop", "wait 3", "lower"], _steps);
    }

    [Fact]
    public void ReportsTheOnesStillRunningAfterTheStop() {
      Assert.False(Hooks().CloseOthers());
    }

    // Velopack's uninstall goes on whatever this hook does; keeping the entry would leave one
    // that points to removed files.
    [Fact]
    public void BeforeUninstallUnregistersEvenWhenOneIsStillRunning() {
      Hooks().BeforeUninstall();

      Assert.Equal(
          ["raise", "wait 10", "stop", "wait 3", "lower", "unregister"], _steps);
    }

    [Fact]
    public void BeforeUninstallClosesOthersThenUnregisters() {
      _othersExit = true;

      Hooks().BeforeUninstall();

      Assert.Equal(["raise", "wait 10", "lower", "unregister"], _steps);
    }

    // Nobody was asked to close, so nobody may be stopped: the caller doesn't go on.
    [Theory]
    [MemberData(nameof(RaiseFailures))]
    public void ARequestThatCannotBeRaisedClosesNobody(Exception failure) {
      _raiseFails = failure;

      Assert.Throws(failure.GetType(), () => Hooks().CloseOthers());

      Assert.Empty(_steps);
    }

    // Velopack goes on whatever its hooks do, so they still stop the others.
    [Theory]
    [MemberData(nameof(RaiseFailures))]
    public void BeforeUninstallStopsOthersWhenTheRequestCannotBeRaised(Exception failure) {
      _raiseFails = failure;

      Hooks().BeforeUninstall();

      Assert.Equal(["stop", "wait 3", "unregister"], _steps);
    }

    [Fact]
    public void BeforeUpdateStopsOthersWhenTheRequestCannotBeRaised() {
      _raiseFails = new UnauthorizedAccessException();

      Hooks().BeforeUpdate();

      Assert.Equal(["stop", "wait 3"], _steps);
    }

    [Fact]
    public void BeforeUpdateAsksOthersToCloseAndWaits() {
      _othersExit = true;

      Hooks().BeforeUpdate();

      Assert.Equal(["raise", "wait 10", "lower"], _steps);
    }

    private MachineHooks Hooks() {
      return new MachineHooks(
          version => _steps.Add($"entry {version}"),
          () => _steps.Add("unregister"),
          () => {
            if (_raiseFails is not null) {
              throw _raiseFails;
            }

            _steps.Add("raise");
            return new Lowered(_steps);
          },
          new FakeOthers(_steps, () => _othersExit, () => _othersStop));
    }

    private sealed class Lowered(List<string> steps) : IDisposable {
      public void Dispose() {
        steps.Add("lower");
      }
    }

    private sealed class FakeOthers(
        List<string> steps, Func<bool> exit, Func<bool> stop) : IOtherSessions {
      private bool _stopped;

      public bool WaitForExit(TimeSpan timeout) {
        steps.Add($"wait {timeout.TotalSeconds}");
        return _stopped ? stop() : exit();
      }

      public void Stop() {
        steps.Add("stop");
        _stopped = true;
      }
    }
  }
}
