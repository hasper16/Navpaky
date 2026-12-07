namespace Navpaky.Win32 {
  /// <summary>
  /// Waits for the running Navpaky processes of an install, without stopping any
  /// (resolve-duplicate-install, design D3).
  /// </summary>
  public static class RunningCopies {
    /// <summary>
    /// Waits until no Navpaky of an install runs in any session, apart from this process. One
    /// whose path can't be read isn't found; unelevated, that includes other users' processes.
    /// </summary>
    /// <param name="root">The install root.</param>
    /// <param name="timeout">The longest time to wait.</param>
    /// <returns>
    /// <see langword="true" /> if none is running any more; otherwise, <see langword="false" />.
    /// </returns>
    public static bool WaitForExit(string root, TimeSpan timeout) {
      return new OtherSessions(root).WaitForExit(timeout);
    }
  }
}
