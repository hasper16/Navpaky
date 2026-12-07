namespace Navpaky.App.Updates {
  // How removing the per-user install ended (design D3 and D7 of resolve-duplicate-install). Each
  // has a text, named after it.
  internal enum RemovalResult {
    // The updater has exited, and the entry, the app and the launcher are gone.
    Removed,

    // A check failed or the keyboard hooks aren't installed; nothing was removed.
    Changed,

    // Windows couldn't start the all-users Navpaky; the per-user one keeps running.
    NotStarted,

    // Another Navpaky kept the claim, so the all-users one couldn't take over.
    NotSwitched,

    // A Navpaky of the per-user install is still running; nothing was removed.
    StillRunning,

    // No uninstall is running, and the per-user install is still usable.
    NotRemoved,

    // Anything else: files may be left, or the uninstall may still be running.
    Unconfirmed,
  }
}
