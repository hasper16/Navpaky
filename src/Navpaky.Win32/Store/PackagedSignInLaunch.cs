namespace Navpaky.Win32.Store {
  /// <summary>
  /// Launch at sign-in for the Store copy, through its package's startup task: in a package the
  /// Run key would be written to a private copy Windows never reads (add-store-package D3).
  /// </summary>
  public sealed class PackagedSignInLaunch {
    /// <summary>
    /// The task id in the package manifest.
    /// </summary>
    public const string TaskId = "NavpakyStartup";

    private readonly IStartupTaskHandle _task;

    /// <summary>
    /// Initializes a new instance of the <see cref="PackagedSignInLaunch" /> class.
    /// </summary>
    /// <param name="task">The startup task.</param>
    public PackagedSignInLaunch(IStartupTaskHandle task) {
      _task = task;
    }

    /// <summary>
    /// Whether Navpaky starts at sign-in in this state.
    /// </summary>
    /// <param name="state">The task's state.</param>
    /// <returns><see langword="true" /> when it starts.</returns>
    public static bool IsOn(SignInTaskState state) {
      return state is SignInTaskState.On or SignInTaskState.OnByPolicy;
    }

    /// <summary>
    /// Whether only Windows, the user there or a policy, can change this state.
    /// </summary>
    /// <param name="state">The task's state.</param>
    /// <returns><see langword="true" /> when Navpaky can't change it.</returns>
    public static bool IsLocked(SignInTaskState state) {
      return state is SignInTaskState.OffByUser or SignInTaskState.OffByPolicy
          or SignInTaskState.OnByPolicy;
    }

    /// <summary>
    /// Maps a startup task's state, given as its documented <c>StartupTaskState</c> value, so this
    /// code needs no Windows SDK projection (add-store-package D3).
    /// </summary>
    /// <param name="state">The <c>StartupTaskState</c> value.</param>
    /// <returns>The sign-in state.</returns>
    public static SignInTaskState From(int state) {
      return state switch {
        2 => SignInTaskState.On,
        4 => SignInTaskState.OnByPolicy,
        1 => SignInTaskState.OffByUser,
        3 => SignInTaskState.OffByPolicy,
        _ => SignInTaskState.Off,
      };
    }

    /// <summary>
    /// Reads the current state.
    /// </summary>
    /// <returns>The state.</returns>
    public Task<SignInTaskState> ReadAsync() {
      return _task.ReadAsync();
    }

    /// <summary>
    /// Turns launch at sign-in on or off, unless the state is locked.
    /// </summary>
    /// <param name="on">Whether Navpaky should start at sign-in.</param>
    /// <returns>The state afterwards.</returns>
    public async Task<SignInTaskState> SetAsync(bool on) {
      SignInTaskState state = await _task.ReadAsync().ConfigureAwait(false);
      if (IsLocked(state) || IsOn(state) == on) {
        return state;
      }

      if (on) {
        return await _task.EnableAsync().ConfigureAwait(false);
      }

      await _task.DisableAsync().ConfigureAwait(false);
      return await _task.ReadAsync().ConfigureAwait(false);
    }
  }
}
