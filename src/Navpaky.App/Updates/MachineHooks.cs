namespace Navpaky.App.Updates {
  // Velopack's hooks for an all-users install, which run elevated as the approving administrator
  // (design D4 and D6 of add-machine-wide-install).
  internal sealed class MachineHooks {
    // Design decision: inside the 15 s Velopack gives the obsolete hook.
    public static readonly TimeSpan CloseWait = TimeSpan.FromSeconds(10);

    // Kill returns before the process is gone; 10 s + 3 s stays inside the 15 s limit.
    public static readonly TimeSpan StopWait = TimeSpan.FromSeconds(3);

    private readonly Action<string> _refreshEntry;
    private readonly Action _unregister;
    private readonly Func<IDisposable> _raiseClose;
    private readonly IOtherSessions _others;

    public MachineHooks(
        Action<string> refreshEntry,
        Action unregister,
        Func<IDisposable> raiseClose,
        IOtherSessions others) {
      _refreshEntry = refreshEntry;
      _unregister = unregister;
      _raiseClose = raiseClose;
      _others = others;
    }

    // Velopack has just rewritten its entry in the administrator's profile; ours takes it over.
    public void AfterUpdate(string version) {
      _refreshEntry(version);
    }

    // Velopack's own stop can miss other sessions, where a running Navpaky makes the update fail.
    public void BeforeUpdate() {
      CloseOrStopOthers();
    }

    // Closes again what started after the uninstall closed them, or when Velopack's uninstall
    // was run directly; by then Velopack has killed the ones it found. It can't cancel that
    // uninstall, so it unregisters even when one is still running.
    public void BeforeUninstall() {
      CloseOrStopOthers();
      _unregister();
    }

    // Before Velopack's uninstall starts: its own stop saves nothing. Each Navpaky saves its data
    // as it closes; only the ones still running after the wait are stopped. Returns whether all
    // of them exited. When the request can't be raised, nobody was asked to close: this throws
    // and stops nobody.
    public bool CloseOthers() {
      using IDisposable raised = _raiseClose();
      return _others.WaitForExit(CloseWait) || StopOthers();
    }

    private bool StopOthers() {
      _others.Stop();
      return _others.WaitForExit(StopWait);
    }

    // For the hooks, which can't cancel Velopack: without a request, the others are stopped at
    // once, and what they had not saved is lost.
    private void CloseOrStopOthers() {
      using IDisposable? raised = TryRaise();
      if (raised is null || !_others.WaitForExit(CloseWait)) {
        StopOthers();
      }
    }

    private IDisposable? TryRaise() {
      try {
        return _raiseClose();
      } catch (Exception e) when (e is UnauthorizedAccessException
          or System.Security.SecurityException or System.IO.IOException
          or InvalidOperationException) {
        System.Diagnostics.Trace.WriteLine($"Navpaky close request not raised: {e.GetType().Name}");
        return null;
      }
    }
  }
}
