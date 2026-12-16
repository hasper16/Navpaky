using System.Diagnostics;

namespace Navpaky.App.Updates {
  // The Store copy's offer to remove a GitHub installed copy (design D6), timed like the
  // duplicate-install offer. Its state belongs to the thread `post` returns to.
  internal sealed class StoreConflict : IDisposable {
    public static readonly TimeSpan Delay = DuplicateOffer.Delay;

    private readonly Func<GitHubCopy?> _find;
    private readonly Func<bool> _isWelcomeDueOrOpen;
    private readonly Func<DateTimeOffset?> _postponedUntil;
    private readonly Action<DateTimeOffset> _postpone;
    private readonly Func<GitHubCopy, Task<StoreConflictAnswer>> _ask;
    private readonly Action<bool> _remove;
    private readonly TimeProvider _time;
    private readonly Action<Action> _post;
    private ITimer? _timer;
    private bool _stopped;

    // remove gets whether to import first.
    public StoreConflict(
        Func<GitHubCopy?> find,
        Func<bool> isWelcomeDueOrOpen,
        Func<DateTimeOffset?> postponedUntil,
        Action<DateTimeOffset> postpone,
        Func<GitHubCopy, Task<StoreConflictAnswer>> ask,
        Action<bool> remove,
        TimeProvider time,
        Action<Action> post) {
      _find = find;
      _isWelcomeDueOrOpen = isWelcomeDueOrOpen;
      _postponedUntil = postponedUntil;
      _postpone = postpone;
      _ask = ask;
      _remove = remove;
      _time = time;
      _post = post;
    }

    // The per-user copy is named first: it is the one the user installed themselves.
    public static GitHubCopy? Which(InstalledCopy? personal, bool allUsersUsable) {
      if (personal is not null) {
        return GitHubCopy.PerUser;
      }

      return allUsersUsable ? GitHubCopy.AllUsers : null;
    }

    public void Start() {
      _timer ??= _time.CreateTimer(
          _ => _post(() => _ = OfferAsync()), null, Delay, Timeout.InfiniteTimeSpan);
    }

    public void Dispose() {
      _stopped = true;
      _timer?.Dispose();
    }

    private async Task OfferAsync() {
      try {
        if (!MayOffer() || _find() is not { } copy) {
          return;
        }

        StoreConflictAnswer answer = await _ask(copy);
        _post(() => Answer(answer));
      } catch (Exception e) {
        // Best effort: a failed offer must never stop Navpaky; both copies stay as they are.
        Trace.WriteLine($"Navpaky could not offer to remove the GitHub copy: {e.GetType().Name}");
      }
    }

    private bool MayOffer() {
      return !_stopped
          && !_isWelcomeDueOrOpen()
          && !(_postponedUntil() > _time.GetUtcNow());
    }

    private void Answer(StoreConflictAnswer answer) {
      if (_stopped) {
        return;
      }

      if (answer == StoreConflictAnswer.NotNow) {
        _postpone(_time.GetUtcNow() + DuplicateOffer.Postponed);
      } else {
        _remove(answer == StoreConflictAnswer.RemoveWithImport);
      }
    }
  }
}
