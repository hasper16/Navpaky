using System.IO;
using System.Security;
using Xunit;

namespace Navpaky.Win32.Tests {
  public sealed class SessionCloserTests {
    private readonly List<string> _steps = [];
    private bool _othersExit;
    private bool _othersStop;
    private Exception? _raiseFails;

    public static TheoryData<Exception> RaiseFailures => [
        new UnauthorizedAccessException(),
        new SecurityException(),
        new IOException(),
        new InvalidOperationException(),
    ];

    [Fact]
    public void AsksOthersToCloseWaitsAndEndsTheRequest() {
      _othersExit = true;

      Assert.True(Closer().Close());

      Assert.Equal(["raise", "wait 10", "lower"], _steps);
    }

    // Kill returns before the process is gone; nothing may start on a locked folder.
    [Fact]
    public void StopsTheOnesThatDidNotCloseAndWaitsForThemToGo() {
      _othersStop = true;

      Assert.True(Closer().Close());

      Assert.Equal(["raise", "wait 10", "stop", "wait 3", "lower"], _steps);
    }

    [Fact]
    public void ReportsTheOnesStillRunningAfterTheStop() {
      Assert.False(Closer().Close());
    }

    // Nobody was asked to close, so nobody may be stopped: the caller doesn't go on.
    [Theory]
    [MemberData(nameof(RaiseFailures))]
    public void ARequestThatCannotBeRaisedClosesNobody(Exception failure) {
      _raiseFails = failure;

      Assert.Throws(failure.GetType(), () => Closer().Close());

      Assert.Empty(_steps);
    }

    [Fact]
    public void ForAHookItAsksOthersToClose() {
      _othersExit = true;

      Closer().CloseOrStop();

      Assert.Equal(["raise", "wait 10", "lower"], _steps);
    }

    [Fact]
    public void ForAHookItStopsTheOnesThatDidNotClose() {
      Closer().CloseOrStop();

      Assert.Equal(["raise", "wait 10", "stop", "wait 3", "lower"], _steps);
    }

    // Velopack goes on whatever its hooks do, so they still stop the others.
    [Theory]
    [MemberData(nameof(RaiseFailures))]
    public void ForAHookItStopsOthersWhenTheRequestCannotBeRaised(Exception failure) {
      _raiseFails = failure;

      Closer().CloseOrStop();

      Assert.Equal(["stop", "wait 3"], _steps);
    }

    private SessionCloser Closer() {
      return new SessionCloser(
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
