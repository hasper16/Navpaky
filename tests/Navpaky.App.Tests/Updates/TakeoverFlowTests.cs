using System.IO;
using Navpaky.App.Updates;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  // Who removes the per-user install, in both start orders.
  public sealed class TakeoverFlowTests : IDisposable {
    private readonly List<string> _steps = [];
    private readonly List<RemovalResult> _shown = [];
    private readonly TaskCompletionSource<RemovalResult> _result = new();
    private CancellationToken _stopping;
    private bool _hasHooks = true;
    private TakeoverFlow? _flow;

    public void Dispose() {
      _flow?.Dispose();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ANormalStartOffersAndRemovesNothing(bool machine) {
      Flow(machine).Started(takesOver: false);

      Assert.Equal(["offer"], _steps);
    }

    [Fact]
    public void AgreeingInThePersonalInstallOnlyHandsOver() {
      TakeoverFlow flow = Flow(machine: false);
      flow.Started(takesOver: false);

      flow.Agreed();

      Assert.Equal(["offer", "take over"], _steps);
    }

    [Fact]
    public void AgreeingInTheAllUsersInstallRemovesThere() {
      TakeoverFlow flow = Flow(machine: true);
      flow.Started(takesOver: false);

      flow.Agreed();
      _result.SetResult(RemovalResult.Removed);

      Assert.Equal(["offer", "remove"], _steps);
      Assert.Equal([RemovalResult.Removed], _shown);
    }

    [Fact]
    public void ATakeoverRemovesOnceStartedAndMakesNoOffer() {
      TakeoverFlow flow = Flow(machine: true);
      Assert.Empty(_steps);

      flow.Started(takesOver: true);
      _result.SetResult(RemovalResult.Removed);

      Assert.Equal(["remove"], _steps);
      Assert.Equal([RemovalResult.Removed], _shown);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WithoutKeyboardHooksNothingIsRemoved(bool takesOver) {
      _hasHooks = false;
      TakeoverFlow flow = Flow(machine: true);
      flow.Started(takesOver);
      if (!takesOver) {
        flow.Agreed();
      }

      Assert.DoesNotContain("remove", _steps);
      Assert.Equal([RemovalResult.Changed], _shown);
    }

    [Fact]
    public void OnlyOneRemovalRunsAndShowsOneResult() {
      TakeoverFlow flow = Flow(machine: true);

      flow.Started(takesOver: true);
      flow.Agreed();
      _result.SetResult(RemovalResult.StillRunning);
      flow.Agreed();

      Assert.Equal(["remove"], _steps);
      Assert.Equal([RemovalResult.StillRunning], _shown);
    }

    [Fact]
    public void AnExitStopsARemovalThatHasNotStartedAndShowsNothing() {
      using TakeoverFlow flow = Flow(machine: true);
      flow.Started(takesOver: true);

      flow.Dispose();
      Assert.True(_stopping.IsCancellationRequested);
      _result.SetResult(RemovalResult.Removed);

      Assert.Empty(_shown);
    }

    [Fact]
    public void NothingStartsAfterAnExit() {
      TakeoverFlow flow = Flow(machine: true);
      flow.Dispose();

      flow.Agreed();

      Assert.Empty(_steps);
      Assert.Empty(_shown);
    }

    [Fact]
    public void AnUnexpectedErrorIsNeverShownAsRemoved() {
      Flow(machine: true).Started(takesOver: true);

      _result.SetException(new IOException("invented"));

      Assert.Equal([RemovalResult.Unconfirmed], _shown);
    }

    private TakeoverFlow Flow(bool machine) {
      _flow = new TakeoverFlow(
          machine,
          () => _steps.Add("offer"),
          () => {
            _steps.Add("take over");
            return Task.CompletedTask;
          },
          () => _hasHooks,
          stopping => {
            _steps.Add("remove");
            _stopping = stopping;
            return _result.Task;
          },
          _shown.Add);
      return _flow;
    }
  }
}
