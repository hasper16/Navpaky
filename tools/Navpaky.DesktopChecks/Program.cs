using System.Globalization;
using System.IO;
using Navpaky.Core;
using Navpaky.Win32;

namespace Navpaky.DesktopChecks {
  /// <summary>
  /// Runs the desktop checks of change add-keyboard-capture-and-layouts on this machine, or with
  /// <c>text-replacement</c> those of change add-text-replacement, or with
  /// <c>auto-correction</c> those of change add-auto-correction, or with
  /// <c>tray-and-settings</c> those of change add-tray-and-settings-ui, or with
  /// <c>onboarding</c> those of change add-onboarding, or with
  /// <c>typo-correction</c> those of change correct-typos. <c>earlier-words</c>,
  /// <c>altgr-and-dead-keys</c> and <c>typing-languages</c> check how the desktop takes what
  /// 1.1.0 added (change add-typing-desktop-checks).
  /// </summary>
  /// <remarks>
  /// Output carries counts, kinds and codes only, never typed text. With <c>host</c> it instead
  /// shows one of the test windows the checks drive. <c>restore-data</c> and
  /// <c>restore-languages</c> put back what a run that was stopped half-way had changed;
  /// <c>discard-data</c> deletes the saved data files instead, and <c>restore-layouts</c> unloads
  /// the Layouts such a run had loaded.
  /// </remarks>
  internal static class Program {
    // Two runs would type into each other's windows and overwrite each other's copy of
    // Navpaky's data files. The name is global because a console and a remote session of one user
    // share that copy. Windows drops it when the process ends, also when killed.
    internal static Mutex SingleRun(out bool first) {
      return new Mutex(false, @"Global\navpaky-desktop-checks", out first);
    }

    [STAThread]
    private static int Main(string[] args) {
      if (HostWindow.IsHostCommand(args)) {
        return HostWindow.Run(args[1]);
      }

      if (SessionLayouts.IsGuardCommand(args)) {
        return SessionLayouts.RunGuard(args);
      }

      using Mutex only = SingleRun(out bool first);
      if (!first) {
        Console.WriteLine("The desktop checks are already running; wait until they end.");
        return 1;
      }

      return Run(args);
    }

    private static int Run(string[] args) {
      if (args is ["restore-languages"]) {
        return RestoreLanguages();
      }

      if (args is ["restore-data"]) {
        return RestoreData();
      }

      if (args is ["discard-data"]) {
        return DiscardData();
      }

      if (args is ["restore-layouts"]) {
        return RestoreLayouts();
      }

      if (args is ["earlier-words"]) {
        using var earlierWords = new Checks(Scenarios.FixingEarlierWords);
        return earlierWords.RunEarlierWords();
      }

      if (args is ["altgr-and-dead-keys"]) {
        using var altGr = new Checks(Scenarios.Correcting);
        return altGr.RunAltGrAndDeadKeys();
      }

      if (args is ["typing-languages"]) {
        using var languages = new Checks(Scenarios.Correcting);
        return languages.RunTypingLanguages();
      }

      if (args is ["text-replacement"]) {
        using var replacement = new Checks(new Settings(), new SpecWords().Evaluate);
        return replacement.RunTextReplacement();
      }

      if (args is ["auto-correction"]) {
        // No evaluator: the worker evaluates Words itself, as the app does.
        using var autoCorrection = new Checks(new Settings());
        return autoCorrection.RunAutoCorrection();
      }

      if (args is ["manual-correction"]) {
        // No evaluator: the worker evaluates Words itself, as the app does.
        using var manualCorrection = new Checks(new Settings());
        return manualCorrection.RunManualCorrection();
      }

      if (args is ["typo-correction"]) {
        // No evaluator: the worker evaluates Words itself, as the app does.
        using var typoCorrection = new Checks(new Settings());
        return typoCorrection.RunTypoCorrection();
      }

      if (args is ["tray-and-settings"]) {
        // The checks' worker only watches; the Debug app under test corrects.
        using var trayAndSettings = new Checks();
        return trayAndSettings.RunTrayAndSettings();
      }

      if (args is ["onboarding"]) {
        // The checks' worker only watches; the Debug app under test corrects.
        using var onboarding = new Checks();
        return onboarding.RunOnboarding();
      }

      if (args is ["console-probe"]) {
        using var probe = new Checks();
        return probe.RunConsoleProbe();
      }

      if (args is ["try-corrections"]) {
        return TryCorrections();
      }

      using var checks = new Checks();
      return checks.Run();
    }

    // Corrects the spec's example Words in any app until Enter is pressed here, for the checks
    // by hand; prints kinds only, never text.
    private static int TryCorrections() {
      using var worker = new InputWorker(
          new Settings(),
          incident => Console.WriteLine($"Incident {incident.Type}"),
          TimeProvider.System,
          new SpecWords().Evaluate);
      worker.Replaced += result => Console.WriteLine($"Replacement {result}");
      worker.Mismatched += trace => Console.WriteLine($"Mismatch {trace}");
      var tracer = new WordEndTracer();
      worker.Observed += inputEvent => {
        if (inputEvent is FocusChanged or FocusLost) {
          Console.WriteLine($"Focus report: {worker.LastFocusMove}");
        }

        if (tracer.Add(inputEvent, worker.WordLength) is { } line) {
          string slowest = worker.SlowestKeyCheckMilliseconds.ToString(
              "F0", CultureInfo.InvariantCulture);
          Console.WriteLine($"{line}; keys rejected so far {worker.KeyRejects}, slowest "
              + $"Password Field check {slowest} ms");
        }
      };
      worker.Undone += _ => Console.WriteLine("Undo");
      worker.Start();
      Console.WriteLine("Navpaky now corrects the spec's example Words typed in English (US).");
      Console.WriteLine("Press Enter in this window to stop.");
      Console.ReadLine();
      return 0;
    }

    // Puts back Navpaky's data files saved by a run that stopped before it could restore them.
    private static int RestoreData() {
      if (!SystemState.AppData.Exists) {
        SystemState.AppData.DeleteUnfinished();
        Console.WriteLine("No saved data files; nothing to restore.");
        return 0;
      }

      Console.WriteLine(SystemState.WaitingAppData);

      // A running Navpaky would save its own data over the restored files.
      if (RefuseWhileAppRuns()) {
        return 1;
      }

      Console.WriteLine("Press Enter to put the files back, or Ctrl+C to stop.");
      if (Console.ReadLine() is null) {
        Console.WriteLine("Nobody pressed Enter; nothing was put back.");
        return 1;
      }

      // It may have been started while this waited for Enter.
      if (RefuseWhileAppRuns()) {
        return 1;
      }

      SystemState.RestoreAppData();
      Console.WriteLine("Navpaky's data files are as they were before the stopped run.");
      return 0;
    }

    private static bool RefuseWhileAppRuns() {
      bool running = Checks.IsAppRunning();
      if (running) {
        Console.WriteLine("Close the running Navpaky first, then run restore-data again.");
      }

      return running;
    }

    // For a user who used Navpaky after a run was killed and wants to keep what they did since.
    private static int DiscardData() {
      if (SystemState.AppData.Exists) {
        SystemState.AppData.Discard();
      } else {
        SystemState.AppData.DeleteUnfinished();
      }

      Console.WriteLine("No saved data files are left; Navpaky's own files were not touched.");
      return 0;
    }

    // Unloads the Layouts of a run that was killed together with its guard.
    private static int RestoreLayouts() {
      var layouts = new SessionLayouts(SessionLayouts.DefaultRecordFile);
      if (!layouts.IsWaiting) {
        Console.WriteLine("No Layouts of a stopped run are noted; nothing to unload.");
        return 0;
      }

      try {
        layouts.Restore();
      } catch (RecoveryException e) {
        Console.WriteLine(e.Message);
        return 1;
      }

      Console.WriteLine("The loaded Layouts are as they were before the stopped run.");
      return 0;
    }

    // Puts back the language list saved by a run that stopped before it could restore it.
    private static int RestoreLanguages() {
      if (!File.Exists(SystemState.LanguageSnapshot)) {
        Console.WriteLine("No saved language list; nothing to restore.");
        return 0;
      }

      string saved = File.ReadAllText(SystemState.LanguageSnapshot);
      SystemState.RestoreLanguages(LanguageSnapshot.Parse(saved));
      File.Delete(SystemState.LanguageSnapshot);
      Console.WriteLine("The added language is removed; the list matches the saved one.");
      return 0;
    }
  }
}
