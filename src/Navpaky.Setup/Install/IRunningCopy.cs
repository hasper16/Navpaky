namespace Navpaky.Setup.Install {
  /// <summary>
  /// This user's Navpaky of an install root, which a failed install may have stopped (design D1 of
  /// fix-failed-install-restart).
  /// </summary>
  internal interface IRunningCopy {
    /// <summary>Says whether a Navpaky of the root runs in this session.</summary>
    /// <param name="root">The install root.</param>
    /// <returns><see langword="true" /> when one runs.</returns>
    bool Runs(string root);

    /// <summary>Starts the root's Navpaky unelevated, as this user, when that is safe.</summary>
    /// <param name="root">The install root.</param>
    /// <returns><see langword="true" /> when it was started.</returns>
    bool Start(string root);
  }
}
