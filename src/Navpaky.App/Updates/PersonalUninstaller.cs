using System.Diagnostics;

namespace Navpaky.App.Updates {
  // The uninstall hook of a per-user install (design D5 of resolve-duplicate-install). The data and
  // the sign-in entry are shared with an all-users install, so they stay while one is left, even a
  // damaged one: repairing it can't bring them back. Velopack goes on whatever happens here.
  internal sealed class PersonalUninstaller {
    // Set by the removal that the user agreed to. Any value keeps the data, also when the
    // all-users install disappears meanwhile; none can delete it.
    public const string KeepDataVariable = "NAVPAKY_KEEP_DATA";

    private readonly Action _forgetEntry;
    private readonly Func<bool> _isAllUsersLeft;
    private readonly Action _passOn;
    private readonly Action _clearMark;
    private readonly Uninstaller _uninstaller;
    private readonly bool _keepData;

    public PersonalUninstaller(
        Action forgetEntry,
        Func<bool> isAllUsersLeft,
        Action passOn,
        Action clearMark,
        Uninstaller uninstaller,
        bool keepData) {
      _forgetEntry = forgetEntry;
      _isAllUsersLeft = isAllUsersLeft;
      _passOn = passOn;
      _clearMark = clearMark;
      _uninstaller = uninstaller;
      _keepData = keepData;
    }

    // Any error in the check means that no one can tell, so everything stays.
    public void Run() {
      Try(_forgetEntry);
      bool left;
      try {
        left = _isAllUsersLeft();
      } catch (Exception e) {
        Trace.WriteLine($"Navpaky could not look for an all-users install: {e.GetType().Name}");
        return;
      }

      if (left) {
        Try(_passOn);
        return;
      }

      _uninstaller.CleanUp();
      Try(_clearMark);
      if (!_keepData) {
        _uninstaller.AskAboutData();
      }
    }

    // The type only: the message can name a path inside the user profile.
    private static void Try(Action step) {
      try {
        step();
      } catch (Exception e) {
        // Each step is best effort: one failed step must not skip the others.
        Trace.WriteLine($"Navpaky could not finish a step of its uninstall: {e.GetType().Name}");
      }
    }
  }
}
