using System.Diagnostics;

namespace Navpaky.App.Updates {
  // What each start does with the per-user install's entries before it looks for two installs
  // (design D9 of resolve-duplicate-install, D1 and D5 of tidy-install-leftovers). It all runs on
  // the thread pool; Start and FindAsync are called on the UI thread.
  internal sealed class InstallEntryStartup {
    private readonly IReadOnlyList<Action> _steps;
    private readonly Func<InstallPair?> _find;
    private Task? _prepared;

    // The steps run in the given order, and an error in one doesn't stop the next.
    public InstallEntryStartup(IReadOnlyList<Action> steps, Func<InstallPair?> find) {
      _steps = steps;
      _find = find;
    }

    // Once per start, and only by the Navpaky that holds the claim.
    public void Start() {
      _prepared ??= Task.Run(() => {
        foreach (Action step in _steps) {
          Try(step);
        }
      });
    }

    // Both installs, if the all-users one may take over. Waits for the start's own work; an error
    // counts as nothing found.
    public async Task<InstallPair?> FindAsync() {
      return await FindBothAsync() is { MayTakeOver: true } pair ? pair : null;
    }

    // Both installs, whatever their versions, for the offer (design D8 of
    // update-all-users-beside-own-install).
    public async Task<InstallPair?> FindBothAsync() {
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
