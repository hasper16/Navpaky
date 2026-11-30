namespace Navpaky.App.Updates {
  /// <summary>
  /// Finds updates, and downloads and applies them in an install for one user;
  /// <see cref="UpdateScheduler" /> decides when.
  /// </summary>
  internal interface IUpdateService {
    /// <summary>
    /// Gets a value indicating whether Navpaky was installed by its installer and so can be
    /// updated.
    /// </summary>
    bool IsAvailable { get; }

    /// <summary>
    /// Checks the release feed and, in an install for one user, downloads a newer, verified
    /// version.
    /// </summary>
    /// <returns>
    /// <see cref="UpdateStatus.UpToDate" />, <see cref="UpdateStatus.ReadyToRestart" />,
    /// <see cref="UpdateStatus.NewVersion" /> when the wizard has to install it, or
    /// <see cref="UpdateStatus.Failed" /> when the feed could not be read or the download was
    /// discarded; the task never faults.
    /// </returns>
    Task<UpdateStatus> CheckAndDownloadAsync();

    /// <summary>
    /// Exits Navpaky, applies the downloaded update and starts the new version.
    /// </summary>
    void RestartToUpdate();
  }
}
