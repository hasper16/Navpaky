using Navpaky.Win32.Store;
using Windows.ApplicationModel;

namespace Navpaky.App.Store {
  // The package's startup task, compiled only into the Store build, the one build that carries the
  // Windows SDK projection (add-store-package D3). The start-up read blocks the UI thread once, so
  // no continuation may need it. A package without the task in its manifest yields no task, which
  // reads as off.
  internal sealed class WindowsStartupTask(string taskId) : IStartupTaskHandle {
    public async Task<SignInTaskState> ReadAsync() {
      StartupTask? task = await Find().ConfigureAwait(false);
      return task is null ? SignInTaskState.Off : PackagedSignInLaunch.From((int)task.State);
    }

    public async Task<SignInTaskState> EnableAsync() {
      StartupTask? task = await Find().ConfigureAwait(false);
      return task is null
          ? SignInTaskState.Off
          : PackagedSignInLaunch.From(
              (int)await task.RequestEnableAsync().AsTask().ConfigureAwait(false));
    }

    public async Task DisableAsync() {
      StartupTask? task = await Find().ConfigureAwait(false);
      task?.Disable();
    }

    private Task<StartupTask?> Find() {
      return StartupTask.GetAsync(taskId).AsTask()!;
    }
  }
}
