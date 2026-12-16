using Navpaky.Win32.Store;
using Windows.ApplicationModel;
using Xunit;

namespace Navpaky.Win32.Tests.Store {
  public sealed class PackagedSignInLaunchTests {
    [Theory]
    [InlineData(StartupTaskState.Enabled, SignInTaskState.On)]
    [InlineData(StartupTaskState.EnabledByPolicy, SignInTaskState.OnByPolicy)]
    [InlineData(StartupTaskState.Disabled, SignInTaskState.Off)]
    [InlineData(StartupTaskState.DisabledByUser, SignInTaskState.OffByUser)]
    [InlineData(StartupTaskState.DisabledByPolicy, SignInTaskState.OffByPolicy)]
    public void WindowsStatesMapToSignInStates(StartupTaskState windows, SignInTaskState ours) {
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
