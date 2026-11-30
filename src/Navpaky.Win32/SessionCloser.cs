using System.Diagnostics;
using System.IO;
using System.Security;

namespace Navpaky.Win32 {
  /// <summary>
  /// Closes every other Navpaky of an all-users install, in every session, before an elevated step
  /// changes its files (add-machine-wide-install, design D6).
  /// </summary>
  public sealed class SessionCloser {
    // Design decision: inside the 15 s Velopack gives the obsolete hook.
    private static readonly TimeSpan _closeWait = TimeSpan.FromSeconds(10);

    // Kill returns before the process is gone; 10 s + 3 s stays inside the 15 s limit.
    private static readonly TimeSpan _stopWait = TimeSpan.FromSeconds(3);

    private readonly Func<IDisposable> _raiseClose;
    private readonly IOtherSessions _others;

    internal SessionCloser(Func<IDisposable> raiseClose, IOtherSessions others) {
      _raiseClose = raiseClose;
      _others = others;
    }

    /// <summary>
    /// Returns the closer for the Navpaky processes of an install root on this PC.
    /// </summary>
    /// <param name="root">The install root.</param>
    /// <returns>The closer, which needs an elevated process.</returns>
    public static SessionCloser For(string root) {
      return new SessionCloser(
          () => CloseSignal.Raise(CloseSignal.ThisPc), new OtherSessions(root));
    }

    /// <summary>
    /// Asks the others to close, which saves their data, stops the ones still running after the
    /// wait, and ends the request. When the request can't be raised, nobody was asked to close:
    /// this throws what raising it threw and stops nobody.
    /// </summary>
    /// <returns>
    /// <see langword="true" /> if all of them exited; otherwise, <see langword="false" />.
    /// </returns>
    public bool Close() {
      using IDisposable raised = _raiseClose();
      return _others.WaitForExit(_closeWait) || StopOthers();
    }

    /// <summary>
    /// Closes the others for a Velopack hook, which can't cancel Velopack: when the request can't
    /// be raised, they are stopped at once, and what they had not saved is lost.
    /// </summary>
    public void CloseOrStop() {
      using IDisposable? raised = TryRaise();
      if (raised is null || !_others.WaitForExit(_closeWait)) {
        StopOthers();
      }
    }

    private bool StopOthers() {
      _others.Stop();
      return _others.WaitForExit(_stopWait);
    }

    private IDisposable? TryRaise() {
      try {
        return _raiseClose();
      } catch (Exception e) when (e is UnauthorizedAccessException or SecurityException
          or IOException or InvalidOperationException) {
        Trace.WriteLine($"Navpaky close request not raised: {e.GetType().Name}");
        return null;
      }
    }
  }
}
