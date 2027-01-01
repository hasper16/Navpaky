using System.Drawing;
using Navpaky.Core.Languages;

namespace Navpaky.DesktopChecks {
  // The Layouts a set loads for the Windows session only (design D1 of add-typing-desktop-checks).
  internal sealed partial class Checks {
    // Navpaky reads the list every 2 s, and later when its thread is busy. Waited for twice.
    private static readonly TimeSpan _sessionListWait = TimeSpan.FromSeconds(8);

    private readonly SessionLayouts _session = new(SessionLayouts.DefaultRecordFile);
    private readonly HashSet<LayoutId> _loaded = [];

    // The boxes a loaded Layout was used in.
    private readonly HashSet<Point> _boxesWithLoaded = [];
    private LayoutId[] _own = [];

    // Written on the worker thread.
    private Thread? _workerThread;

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

      _worker.Observed += _ => Volatile.Write(ref _workerThread, Thread.CurrentThread);
      _own = [.. InstalledLayouts()];
      LanguageList languages = SystemState.ReadLanguages();
      _session.Begin(Environment.ProcessPath!, Environment.ProcessId);
      _restorer.Defer("loaded Layouts and language list, the same as before the run", () => {
        // A read still going on could load a Layout again after the note is gone.
        _worker.Dispose();
        if (Volatile.Read(ref _workerThread)?.Join(_sessionListWait) != true) {
          throw new RecoveryException(
              "Navpaky's worker did not stop; the Layouts are unloaded once this run has ended");
        }

        _session.Restore();
        if (!SystemState.ReadLanguages().SameAs(languages)) {
          throw new RecoveryException(
              "the language list differs from the one before the run; compare it in Settings > "
              + "Time & language > Language & region");
        }
      });
    }

    // Leaves these Layouts loaded beside the PC's own, and waits until Navpaky's list shows it.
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

      IReadOnlyList<LayoutId> staying = LayoutListWait.Until(
          [.. _own.Union(wanted)], InstalledLayouts, _session.Unload, _sessionListWait);
      foreach (LayoutId layout in staying) {
        // Unloaded again before the next Language; the last line of the run still fails for it.
        _loaded.Add(layout);
        Console.WriteLine(
            $"   {LayoutListWait.KlidOf(layout)} stays loaded after two tries; the run goes on");
      }
    }

    private void ExpectWithLoaded(
        string item, Point box, Func<WordFinder, Scenario> create) {
      _boxesWithLoaded.Add(box);
      ExpectScenario(item, box, create);
    }
  }
}
