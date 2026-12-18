using Navpaky.Win32.Store;
using Xunit;

namespace Navpaky.Win32.Tests.Store {
  public sealed class PackagedSignInLaunchTests {
    // The documented StartupTaskState values: Disabled 0, DisabledByUser 1, Enabled 2,
    // DisabledByPolicy 3, EnabledByPolicy 4.
    [Theory]
    [InlineData(2, SignInTaskState.On)]
    [InlineData(4, SignInTaskState.OnByPolicy)]
    [InlineData(0, SignInTaskState.Off)]
    [InlineData(1, SignInTaskState.OffByUser)]
    [InlineData(3, SignInTaskState.OffByPolicy)]
    [InlineData(9, SignInTaskState.Off)]
    public void WindowsStatesMapToSignInStates(int windows, SignInTaskState ours) {
      Assert.Equal(ours, PackagedSignInLaunch.From(windows));
    }

    [Theory]
    [InlineData(SignInTaskState.On, true, false)]
    [InlineData(SignInTaskState.OnByPolicy, true, true)]
    [InlineData(SignInTaskState.Off, false, false)]
    [InlineData(SignInTaskState.OffByUser, false, true)]
    [InlineData(SignInTaskState.OffByPolicy, false, true)]
    public void OnAndLocked(SignInTaskState state, bool on, bool locked) {
      Assert.Equal(on, PackagedSignInLaunch.IsOn(state));
      Assert.Equal(locked, PackagedSignInLaunch.IsLocked(state));
    }

    [Fact]
    public async Task TurningOnAsksWindowsToEnable() {
      var task = new FakeTask(SignInTaskState.Off);

      SignInTaskState result = await new PackagedSignInLaunch(task).SetAsync(true);

      Assert.Equal(SignInTaskState.On, result);
      Assert.Equal(1, task.Enables);
    }

    [Fact]
    public async Task TurningOffDisables() {
      var task = new FakeTask(SignInTaskState.On);

      SignInTaskState result = await new PackagedSignInLaunch(task).SetAsync(false);

      Assert.Equal(SignInTaskState.Off, result);
      Assert.Equal(1, task.Disables);
    }

    [Theory]
    [InlineData(SignInTaskState.OffByUser)]
    [InlineData(SignInTaskState.OffByPolicy)]
    [InlineData(SignInTaskState.OnByPolicy)]
    public async Task LockedStatesAreLeftAlone(SignInTaskState locked) {
      var task = new FakeTask(locked);

      SignInTaskState on = await new PackagedSignInLaunch(task).SetAsync(true);
      SignInTaskState off = await new PackagedSignInLaunch(task).SetAsync(false);

      Assert.Equal(locked, on);
      Assert.Equal(locked, off);
      Assert.Equal(0, task.Enables + task.Disables);
    }

    [Fact]
    public async Task TurningOnCallsEnableOnCallersSynchronizationContextAfterAsyncRead() {
      var context = new RecordingSynchronizationContext();
      var task = new AsyncReadTask(SignInTaskState.Off);
      Task<SignInTaskState> pending;
      SynchronizationContext? previous = SynchronizationContext.Current;
      SynchronizationContext.SetSynchronizationContext(context);
      try {
        pending = new PackagedSignInLaunch(task).SetAsync(true);
      } finally {
        SynchronizationContext.SetSynchronizationContext(previous);
      }

      await Task.Run(() => task.CompleteRead(), TestContext.Current.CancellationToken);
      SignInTaskState result = await pending;

      Assert.Equal(SignInTaskState.On, result);
      Assert.Same(context, task.EnableContext);
    }

    [Fact]
    public async Task TurningOffCallsDisableOnCallersSynchronizationContextAfterAsyncRead() {
      var context = new RecordingSynchronizationContext();
      var task = new AsyncReadTask(SignInTaskState.On);
      Task<SignInTaskState> pending;
      SynchronizationContext? previous = SynchronizationContext.Current;
      SynchronizationContext.SetSynchronizationContext(context);
      try {
        pending = new PackagedSignInLaunch(task).SetAsync(false);
      } finally {
        SynchronizationContext.SetSynchronizationContext(previous);
      }

      await Task.Run(() => task.CompleteRead(), TestContext.Current.CancellationToken);
      SignInTaskState result = await pending;

      Assert.Equal(SignInTaskState.Off, result);
      Assert.Same(context, task.DisableContext);
    }

    private sealed class RecordingSynchronizationContext : SynchronizationContext {
      public override void Post(SendOrPostCallback d, object? state) {
        ThreadPool.QueueUserWorkItem(_ => {
          SynchronizationContext? previous = Current;
          SetSynchronizationContext(this);
          try {
            d(state);
          } finally {
            SetSynchronizationContext(previous);
          }
        });
      }
    }

    private sealed class AsyncReadTask(SignInTaskState state) : IStartupTaskHandle {
      private readonly TaskCompletionSource _read =
          new(TaskCreationOptions.RunContinuationsAsynchronously);

      private SignInTaskState _state = state;

      public SynchronizationContext? EnableContext { get; private set; }

      public SynchronizationContext? DisableContext { get; private set; }

      public async Task<SignInTaskState> ReadAsync() {
        await _read.Task.ConfigureAwait(false);
        return _state;
      }

      public void CompleteRead() {
        _read.TrySetResult();
      }

      public Task<SignInTaskState> EnableAsync() {
        EnableContext = SynchronizationContext.Current;
        _state = SignInTaskState.On;
        return Task.FromResult(_state);
      }

      public Task DisableAsync() {
        DisableContext = SynchronizationContext.Current;
        _state = SignInTaskState.Off;
        return Task.CompletedTask;
      }
    }

    private sealed class FakeTask(SignInTaskState state) : IStartupTaskHandle {
      private SignInTaskState _state = state;

      public int Enables { get; private set; }

      public int Disables { get; private set; }

      public Task<SignInTaskState> ReadAsync() {
        return Task.FromResult(_state);
      }

      public Task<SignInTaskState> EnableAsync() {
        Enables++;
        _state = SignInTaskState.On;
        return Task.FromResult(_state);
      }

      public Task DisableAsync() {
        Disables++;
        _state = SignInTaskState.Off;
        return Task.CompletedTask;
      }
    }
  }
}
