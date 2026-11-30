namespace Navpaky.App.Updates {
  // What the tray's update item shows.
  internal enum UpdateStatus {
    // No check has run yet in this session.
    Idle,

    // Navpaky was not installed by its installer, so it cannot update itself.
    Unavailable,
    Checking,
    UpToDate,

    // A verified newer version is downloaded and applies on restart.
    ReadyToRestart,

    // All users: a newer version exists; the wizard installs it.
    NewVersion,

    // The feed could not be read, or the download was discarded.
    Failed,
  }
}
