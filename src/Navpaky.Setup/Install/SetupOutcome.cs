namespace Navpaky.Setup.Install {
  // How a run of Velopack's setup ended (design D3 of add-install-wizard).
  internal enum SetupOutcome {
    // Exit code 0 and the install hook's acknowledgement for this attempt.
    Succeeded,

    // Anything else, including a setup stopped after the time limit.
    Failed,

    // The setup ran out of time and could not be confirmed stopped: no Retry.
    MayStillRun,

    // The all-users setup didn't start, and nothing changed: a Navpaky is still running.
    StillRunning,

    // The same, but closing Navpaky failed, so no one knows whether one is running.
    NotStarted,

    // The all-users setup put the new files in place, but the install isn't registered.
    NotRegistered,

    // The install failed, and the kept data can't be put back now: no Retry (design D9 of
    // add-machine-wide-install).
    DataNotRestored,

    // Nothing was started: a Start-fresh backup of an earlier attempt is left, or the check for
    // one failed. No Retry (design D9).
    BackupLeft,

    // Nothing was started: a user of this PC has the Microsoft Store copy.
    StoreCopyFound,
  }
}
