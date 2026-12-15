using System.Diagnostics;

namespace Navpaky.App.Updates {
  // What a start and an agreement lead to, in both start orders. Only a running all-users Navpaky
  // with its keyboard hooks removes the per-user install (design D2 of resolve-duplicate-install).
  // Runs on the UI thread, where the await continues.
  internal sealed class TakeoverFlow : IDisposable {
    private readonly bool _machine;
    private readonly Action _startOffer;
    private readonly Func<Task> _takeOver;
    private readonly Func<bool> _hasHooks;
    private readonly Func<CancellationToken, Task<RemovalResult>> _remove;
    private readonly Action<RemovalResult> _show;
    private readonly CancellationTokenSource _stopping = new();
    private bool _busy;
    private bool _stopped;

    public TakeoverFlow(
        bool machine,
        Action startOffer,
        Func<Task> takeOver,
        Func<bool> hasHooks,
        Func<CancellationToken, Task<RemovalResult>> remove,
        Action<RemovalResult> show) {
      _machine = machine;
      _startOffer = startOffer;
      _takeOver = takeOver;
      _hasHooks = hasHooks;
      _remove = remove;
      _show = show;
    }

    // Called last in a normal start. After a takeover, the user has already agreed.
    public void Started(bool takesOver) {
      if (takesOver) {
        Agreed();
      } else {
        _startOffer();
      }
    }

    // One takeover or removal per start.
    public void Agreed() {
      if (_busy || _stopped) {
        return;
      }

      _busy = true;
      _ = _machine ? RemoveAsync() : _takeOver();
    }

    // A removal that has not started its updater yet no longer does.
    public void Dispose() {
      if (!_stopped) {
        _stopped = true;
        _stopping.Cancel();
        _stopping.Dispose();
      }
    }

    private async Task RemoveAsync() {
      RemovalResult result;
      try {
        result = _hasHooks() ? await _remove(_stopping.Token) : RemovalResult.Changed;
      } catch (Exception e) {
        // Any failure leaves the outcome open; it is shown as unconfirmed, never as a crash.
        Trace.WriteLine($"Navpaky could not finish the removal: {e.GetType().Name}");
        result = RemovalResult.Unconfirmed;
      }

      if (!_stopped) {
        _show(result);
      }
    }
  }
}
