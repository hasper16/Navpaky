namespace Navpaky.App.Updates {
  // Velopack's hooks for an all-users install, which run elevated as the approving administrator
  // (design D4 and D6 of add-machine-wide-install).
  internal sealed class MachineHooks {
    private readonly Action<string> _refreshEntry;
    private readonly Action _unregister;
    private readonly Action _closeOthers;

    // closeOthers is SessionCloser.CloseOrStop: a hook can't cancel Velopack.
    public MachineHooks(
        Action<string> refreshEntry, Action unregister, Action closeOthers) {
      _refreshEntry = refreshEntry;
      _unregister = unregister;
      _closeOthers = closeOthers;
    }

    // Velopack has just rewritten its entry in the administrator's profile; ours takes it over.
    public void AfterUpdate(string version) {
      _refreshEntry(version);
    }

    // Velopack's own stop can miss other sessions, where a running Navpaky makes the update fail.
    public void BeforeUpdate() {
      _closeOthers();
    }

    // Closes again what started after the uninstall closed them, or when Velopack's uninstall
    // was run directly; by then Velopack has killed the ones it found. It can't cancel that
    // uninstall, so it unregisters even when one is still running.
    public void BeforeUninstall() {
      _closeOthers();
      _unregister();
    }
  }
}
