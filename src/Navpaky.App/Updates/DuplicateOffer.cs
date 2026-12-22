using System.Diagnostics;

namespace Navpaky.App.Updates {
  // Offers, once per start, to remove the per-user install beside the all-users one (design D6 of
  // resolve-duplicate-install). Its state belongs to the thread `post` returns to, the UI thread
  // in the app, where the awaits also continue.
  internal sealed class DuplicateOffer : IDisposable {
    // Design decisions, approved by the owner.
    public static readonly TimeSpan Delay = TimeSpan.FromSeconds(30);
    public static readonly TimeSpan Postponed = TimeSpan.FromDays(7);

    private readonly Func<Task<InstallPair?>> _find;
    private readonly Func<bool> _isWelcomeDueOrOpen;
    private readonly Func<DateTimeOffset?> _postponedUntil;
    private readonly Action<DateTimeOffset> _postpone;
    private readonly Func<Task<bool>> _ask;
    private readonly Action<InstallPair> _remove;
    private readonly Func<Task<bool>> _explain;
    private readonly TimeProvider _time;
    private readonly Action<Action> _post;
    private ITimer? _timer;
    private bool _stopped;

    // ask shows the offer and says whether the user agreed; "Not now" and closing it don't.
    // explain shows the window for an older all-users install and says whether the releases page
    // was opened, which sets no wait (design D8 of update-all-users-beside-own-install).
    public DuplicateOffer(
        Func<Task<InstallPair?>> find,
        Func<bool> isWelcomeDueOrOpen,
        Func<DateTimeOffset?> postponedUntil,
        Action<DateTimeOffset> postpone,
        Func<Task<bool>> ask,
        Action<InstallPair> remove,
        Func<Task<bool>> explain,
        TimeProvider time,
        Action<Action> post) {
      _find = find;
      _isWelcomeDueOrOpen = isWelcomeDueOrOpen;
      _postponedUntil = postponedUntil;
      _postpone = postpone;
      _ask = ask;
      _remove = remove;
      _explain = explain;
      _time = time;
      _post = post;
    }

    public void Start() {
      _timer ??= _time.CreateTimer(
          _ => _post(() => _ = OfferAsync()), null, Delay, Timeout.InfiniteTimeSpan);
    }

    public void Dispose() {
      _stopped = true;
      _timer?.Dispose();
    }

    // Any error: nothing was agreed to, and none may stop Navpaky. The type only, since messages
    // can name a path inside the user profile.
    private async Task OfferAsync() {
      try {
        if (!MayOfferNow() || await _find() is not { } pair || !MayOfferNow()) {
          return;
        }

        if (!pair.MayTakeOver) {
          if (!await _explain()) {
            _post(() => Answer(pair, agreed: false));
          }

          return;
        }

        bool agreed = await _ask();

        // A shutdown closes the window before the app's exit code runs. Nothing posted runs after
        // it, so it never counts as an answer.
        _post(() => Answer(pair, agreed));
      } catch (Exception e) {
        // Best effort: a failed offer must never stop Navpaky; the install stays as it is.
        Trace.WriteLine($"Navpaky could not offer to remove an install: {e.GetType().Name}");
      }
    }

    // Welcome only holds the offer back: the check runs again until Welcome has closed.
    private bool MayOfferNow() {
      if (_stopped || _postponedUntil() > _time.GetUtcNow()) {
        return false;
      }

      if (!_isWelcomeDueOrOpen()) {
        return true;
      }

      _timer?.Change(Delay, Timeout.InfiniteTimeSpan);
      return false;
    }

    private void Answer(InstallPair pair, bool agreed) {
      if (_stopped) {
        return;
      }

      if (agreed) {
        _remove(pair);
      } else {
        _postpone(_time.GetUtcNow() + Postponed);
      }
    }
  }
}
