using System.Diagnostics;

namespace Navpaky.App.Updates {
  // What each start does with the per-user install's Installed apps entry before it looks for two
  // installs: puts it back, then saves it (design D9 of resolve-duplicate-install). It all runs on
  // the thread pool; Start and FindAsync are called on the UI thread.
  internal sealed class InstallEntryStartup {
    private readonly Action _putBack;
    private readonly Action _save;
    private readonly Func<InstallPair?> _find;
    private Task? _prepared;

    public InstallEntryStartup(Action putBack, Action save, Func<InstallPair?> find) {
      _putBack = putBack;
      _save = save;
      _find = find;
    }

    // Once per start, and only by the Navpaky that holds the claim.
    public void Start() {
      _prepared ??= Task.Run(() => {
        Try(_putBack);
        Try(_save);
      });
    }

    // Both installs, if the all-users one may take over. Waits for the start's own work; an error
    // counts as nothing found.
    public async Task<InstallPair?> FindAsync() {
      await (_prepared ?? throw new InvalidOperationException("Start comes first."));
      return await Task.Run(() => {
        InstallPair? found = null;
        Try(() => found = _find());
        return found;
      });
    }

    // Any error: none may stop Navpaky. The type only, since messages can name a path inside the
    // user profile.
    private static void Try(Action step) {
      try {
        step();
      } catch (Exception e) {
        Trace.WriteLine($"Navpaky could not check its installs: {e.GetType().Name}");
      }
    }
  }
}
