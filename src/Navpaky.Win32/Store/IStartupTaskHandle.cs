namespace Navpaky.Win32.Store {
  /// <summary>
  /// The Store copy's startup task in Windows.
  /// </summary>
  public interface IStartupTaskHandle {
    /// <summary>
    /// Reads the task's state.
    /// </summary>
    /// <returns>The state.</returns>
    Task<SignInTaskState> ReadAsync();

    /// <summary>
    /// Asks Windows to turn the task on; desktop apps get no consent dialog.
    /// </summary>
    /// <returns>The state afterwards.</returns>
    Task<SignInTaskState> EnableAsync();

    /// <summary>
    /// Turns the task off.
    /// </summary>
    /// <returns>A task that completes when Windows has turned it off.</returns>
    Task DisableAsync();
  }
}
