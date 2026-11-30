namespace Navpaky.App.Updates {
  // Velopack's uninstall hook for an all-users install, which runs elevated as the approving
  // administrator (design D4 and D6 of add-machine-wide-install).
  internal sealed class MachineHooks {
    private readonly Action _unregister;
    private readonly Action _closeOthers;

    // closeOthers is SessionCloser.CloseOrStop: the hook can't cancel Velopack.
    public MachineHooks(Action unregister, Action closeOthers) {
      _unregister = unregister;
      _closeOthers = closeOthers;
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
