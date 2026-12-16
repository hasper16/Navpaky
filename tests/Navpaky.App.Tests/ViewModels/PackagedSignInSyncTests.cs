using System.Runtime.InteropServices;
using Navpaky.App.ViewModels;
using Navpaky.Win32.Store;
using Xunit;

namespace Navpaky.App.Tests.ViewModels {
  public sealed class PackagedSignInSyncTests {
    private readonly List<(bool Wanted, SignInTaskState? State)> _settled = [];

    [Fact]
    public async Task QuickOnThenOffLeavesTheTaskOff() {
      var task = new SlowTask();
      var sync = new PackagedSignInSync(new PackagedSignInLaunch(task), Record);

      Task on = sync.ApplyAsync(true);
      Task off = sync.ApplyAsync(false);
      task.Release();
      await Task.WhenAll(on, off);

      Assert.Equal(SignInTaskState.Off, task.State);
      Assert.Equal([(false, (SignInTaskState?)SignInTaskState.Off)], _settled);
    }

    [Fact]
    public async Task AFailedChangeReportsWhatWindowsHolds() {
      var task = new SlowTask { FailEnable = true };
      task.Release();
      var sync = new PackagedSignInSync(new PackagedSignInLaunch(task), Record);

      await sync.ApplyAsync(true);

      Assert.Equal([(true, (SignInTaskState?)SignInTaskState.Off)], _settled);
    }

    [Fact]
    public async Task AnUnreadableTaskReportsNoState() {
      var task = new SlowTask { FailEnable = true, FailRead = true };
      task.Release();
      var sync = new PackagedSignInSync(new PackagedSignInLaunch(task), Record);

      await sync.ApplyAsync(true);

      Assert.Equal([(true, default(SignInTaskState?))], _settled);
    }

    private void Record(bool wanted, SignInTaskState? state) {
      _settled.Add((wanted, state));
    }

    // Holds every call until released, like a slow Windows reply.
    private sealed class SlowTask : IStartupTaskHandle {
      private readonly TaskCompletionSource _released = new();
      private int _reads;

      public SignInTaskState State { get; private set; } = SignInTaskState.Off;

      public bool FailEnable { get; init; }

      public bool FailRead { get; init; }

      public void Release() {
        _released.TrySetResult();
      }

      public async Task<SignInTaskState> ReadAsync() {
        await _released.Task;

        // The first read belongs to SetAsync; only a later one is the re-read after a failure.
        if (FailRead && ++_reads > 1) {
          throw Failure();
        }

        return State;
      }

      public async Task<SignInTaskState> EnableAsync() {
        await _released.Task;
        if (FailEnable) {
          throw Failure();
        }

        State = SignInTaskState.On;
        return State;
      }

      public async Task DisableAsync() {
        await _released.Task;
        State = SignInTaskState.Off;
      }

      // E_FAIL as Windows reports it, a COMException.
      private static Exception Failure() {
        return Marshal.GetExceptionForHR(unchecked((int)0x80004005))!;
      }
    }
  }
}
