using System.Drawing;
using Navpaky.Core.Languages;

namespace Navpaky.DesktopChecks {
  // The Layouts a set loads for the Windows session only (design D1 of add-typing-desktop-checks).
  internal sealed partial class Checks {
    private readonly SessionLayouts _session = new(SessionLayouts.DefaultRecordFile);
    private readonly HashSet<LayoutId> _loaded = [];

    // The boxes a loaded Layout was used in.
    private readonly HashSet<Point> _boxesWithLoaded = [];
    private LayoutId[] _own = [];

    // Before the worker starts, so that it never lists what a stopped run left loaded.
    private void UnloadLayoutsOfStoppedRun() {
      if (_session.IsWaiting) {
        Step("Layouts of a stopped run", _session.Restore);
      }
    }

    // Returns whether Layouts may be loaded: without the note of what was there, none may.
    private bool CanLoadLayouts() {
      bool ready = false;
      Step("Layouts for the session", () => {
        BeginSessionLayouts();
        ready = true;
      });
      return ready;
    }

    // Notes the Layouts and the language list, and checks at the very end that both are as they
    // were: what is deferred first is undone last.
    private void BeginSessionLayouts() {
      if (_session.IsWaiting) {
        throw new RecoveryException("the Layouts of a stopped run are still loaded");
      }

      _own = [.. InstalledLayouts()];
      LanguageList languages = SystemState.ReadLanguages();
      _session.Begin(Environment.ProcessPath!, Environment.ProcessId);
      _restorer.Defer("loaded Layouts and language list, the same as before the run", () => {
        _session.Restore();
        if (!SystemState.ReadLanguages().SameAs(languages)) {
          throw new RecoveryException(
              "the language list differs from the one before the run; compare it in Settings > "
              + "Time & language > Language & region");
        }
      });
    }

    // Leaves these Layouts loaded beside the PC's own, and waits until Navpaky's list has exactly
    // them: a further one could change what it decides.
    private void UseLayouts(params LayoutId[] wanted) {
      LayoutId[] unneeded = [.. _loaded.Except(wanted)];
      if (unneeded.Length > 0) {
        foreach (Point box in _boxesWithLoaded) {
          FocusBox(box);
          SwitchHere(SpecWords.EnglishUs);
        }

        _boxesWithLoaded.Clear();
      }

      foreach (LayoutId layout in unneeded) {
        _session.Unload(layout);
        _loaded.Remove(layout);
      }

      foreach (LayoutId layout in wanted.Except(_own).Except(_loaded).ToArray()) {
        _session.Load(layout);
        _loaded.Add(layout);
      }

      HashSet<LayoutId> expected = [.. _own, .. wanted];
      if (!EventLog.WaitFor(
          () => expected.SetEquals(InstalledLayouts()), _layoutListWait)) {
        throw new RecoveryException("Navpaky's Layout list does not show the loaded Layout");
      }
    }

    private void ExpectWithLoaded(
        string item, Point box, Func<WordFinder, Scenario> create) {
      _boxesWithLoaded.Add(box);
      ExpectScenario(item, box, create);
    }
  }
}
