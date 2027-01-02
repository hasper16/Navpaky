using System.Diagnostics;
using System.Drawing;
using System.IO;
using Navpaky.Core;
using Navpaky.Core.Languages;
using Navpaky.Win32.Replacement;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using Windows.Win32.UI.WindowsAndMessaging;

namespace Navpaky.DesktopChecks {
  // Plays a scenario on the desktop and in the engine, move by move, and compares the text and
  // the Layout after each. Shared by the sets of change add-typing-desktop-checks.
  internal sealed partial class Checks {
    private const string _typingPageTitle = _pageTitle + " typing";

    private static readonly TimeSpan _textWait = TimeSpan.FromSeconds(1);

    // One text can be a Word of several Languages, and an undone one is a Protected Word, so no
    // Word is used twice in a run.
    private readonly HashSet<string> _usedWords = [];

    // The window each box was in when it was first used, just after it opened.
    private readonly Dictionary<Point, HWND> _windows = [];

    private readonly Lazy<LanguageSet> _bundled = new(() => LanguageSet.Bundled(_ => { }));
    private (LayoutsInstalledChanged Installed, WordFinder Finder)? _finder;
    private Point? _boxInUse;

    private static bool IsFirstOfItsLanguage(
        LayoutId layout, IReadOnlyList<LayoutId> installed) {
      return installed.FirstOrDefault(other => other.LanguageCode == layout.LanguageCode)
          == layout;
    }

    private static ushort WindowsLanguage() {
      HKL layout = PInvoke.GetKeyboardLayout(
          PInvoke.GetWindowThreadProcessId(FocusedWindow()));
      return unchecked((ushort)(nint)layout);
    }

    private static HWND WindowAt(Point at) {
      return PInvoke.GetAncestor(PInvoke.WindowFromPoint(at), GET_ANCESTOR_FLAGS.GA_ROOT);
    }

    private static void CloseTypingPage(HWND window, Point at) {
      if (!ClosePageTab(window, at)) {
        throw new RecoveryException(_tabLeftOpen);
      }
    }

    // What every new set needs before it types.
    private bool CanPlay() {
      if (IsAppRunning()) {
        Expect("prerequisites", false, "close the running Navpaky, then run again");
        return false;
      }

      IReadOnlyList<LayoutId> installed = InstalledLayouts();

      // First of its Language: Navpaky corrects to the first, and the lines name these two.
      bool enough = IsFirstOfItsLanguage(SpecWords.EnglishUs, installed)
          && IsFirstOfItsLanguage(SpecWords.Russian, installed);
      if (!enough) {
        Expect(
            "prerequisites",
            false,
            "make English (US) and Russian the first Layouts of their languages, then run again");
      }

      return enough;
    }

    // Chooses Words for the Layouts the worker reported last.
    private WordFinder Finder() {
      LayoutsInstalledChanged installed = _log.EventsSince(default)
          .Select(seen => seen.Event)
          .OfType<LayoutsInstalledChanged>()
          .Last();
      if (_finder is not { } current || !ReferenceEquals(current.Installed, installed)) {
        current = (installed, new WordFinder(_bundled.Value, installed, _usedWords));
        _finder = current;
      }

      return current.Finder;
    }

    // Presses Ctrl+Alt+K unless the scenario has another Hotkey.
    private void ExpectScenario(
        string item, Point box, Func<WordFinder, Scenario> create, Action? hotkey = null) {
      ExpectInTime(item, () => {
        (Outcome outcome, _) = Play(
            box, create(Finder()), hotkey ?? (() => ScanInput.Hotkey()));
        string down = ScanInput.ModifiersDown();
        bool clean = down == "none";
        return new LineTry(
            outcome.Passed && clean, outcome.Late && clean, $"{outcome}, modifiers down {down}");
      });
    }

    // Each try must begin with an empty box and take new Words where the line allows any.
    private void ExpectInTime(string item, Func<LineTry> play) {
      var line = LineTry.UntilInTime(play);
      _report.Add(item, line.Passed, line.ToString(), line.LateTries);
    }

    // The Rehearsal is that of the last try, for what a check does after the scenario.
    private (Outcome Outcome, Rehearsal Rehearsal) Play(
        Point box, Scenario scenario, Action hotkey) {
      Rehearsal? last = null;
      var outcome = Outcome.UntilConfirmed(() => {
        Rehearsal rehearsal = Finder().Rehearse(scenario.Start, scenario.Settings);
        last = rehearsal;
        Apply(scenario.Settings);
        OpenLine(box, scenario.Start);
        var played = new List<PlayedMove>();
        do {
          played.Add(PlayMove(
              scenario.Moves[played.Count],
              rehearsal,
              hotkey,
              scenario.Settings.AutoCorrectionEnabled));
        } while (played[^1].Passed && played.Count < scenario.Moves.Count);

        return new Outcome(played, scenario.Moves.Count);
      });
      if (outcome.Passed && last!.Replacements != scenario.Changes) {
        throw new RecoveryException("the engine does not do what this line is about");
      }

      return (outcome, last!);
    }

    // Empties the box at the point, with the Layout current; clicks only when the box of the line
    // before was another one or is no longer in front.
    private void OpenLine(Point box, LayoutId layout) {
      if (_boxInUse != box || WindowAt(box) != PInvoke.GetForegroundWindow()) {
        FocusBox(box);
      }

      SwitchHere(layout);
      EmptyBox();
    }

    // Another window may have opened over the box since, and a click would land in that one.
    private void FocusBox(Point box) {
      _windows.TryAdd(box, WindowAt(box));
      HWND window = _windows[box];
      if (WindowAt(box) != window) {
        const SET_WINDOW_POS_FLAGS onlyOrder = SET_WINDOW_POS_FLAGS.SWP_NOMOVE
            | SET_WINDOW_POS_FLAGS.SWP_NOSIZE | SET_WINDOW_POS_FLAGS.SWP_NOACTIVATE;

        // HWND_TOPMOST, then HWND_NOTOPMOST: this raises a window of another process.
        var topmost = new HWND(new nint(-1));
        var notTopmost = new HWND(new nint(-2));
        PInvoke.SetWindowPos(window, topmost, 0, 0, 0, 0, onlyOrder);
        PInvoke.SetWindowPos(window, notTopmost, 0, 0, 0, 0, onlyOrder);
        Thread.Sleep(_settle);
      }

      if (WindowAt(box) != window) {
        throw new RecoveryException("another window covers the text box");
      }

      Focus(box);
      _boxInUse = box;
    }

    private void SwitchHere(LayoutId target) {
      EventLog.Position mark = _log.Mark();
      _worker.SwitchLayout(target);
      bool reported = EventLog.WaitFor(
          () => _log.EventsSince(mark).Exists(
              seen => seen.Event is LayoutChanged changed && changed.Layout == target),
          TimeSpan.FromSeconds(2));
      if (!reported || !EventLog.WaitFor(() => HasLayout(target), _textWait)) {
        throw new RecoveryException("the window did not take the Layout");
      }
    }

    private bool HasLayout(LayoutId layout) {
      return CurrentLayout() == layout && WindowsLanguage() == layout.LanguageId;
    }

    private PlayedMove PlayMove(
        Move move, Rehearsal rehearsal, Action hotkey, bool correctsWhileTyping) {
      EventLog.Position mark = _log.Mark();
      KeyChecks keys = KeysChecked();
      int changesBefore = rehearsal.Replacements;
      long rehearsedBefore = rehearsal.Evaluated;
      long evaluatedBefore = EvaluatedWords();
      TimeSpan pausedBefore = GC.GetTotalPauseDuration();
      Do(move, hotkey);
      rehearsal.Play(move);
      bool changes = rehearsal.Replacements > changesBefore;
      bool arrived = EventLog.WaitFor(() => HasArrived(move, mark), _eventWait);
      if (changes) {
        EventLog.WaitFor(() => _log.ReplacementsSince(mark).Count > 0, _replaceWait);
      } else if (move.Kind is not MoveKind.Type || correctsWhileTyping) {
        // Nothing should follow, so a change that comes all the same must have time to show.
        Thread.Sleep(_quiet);
      } else {
        // Typing alone changes nothing with Auto Correction off.
      }

      bool layout = EventLog.WaitFor(() => HasLayout(rehearsal.Layout), _textWait);
      EventLog.WaitFor(() => FocusedText() == rehearsal.Text, _textWait);

      // Read once more: a late key would still change it.
      Thread.Sleep(TimeSpan.FromMilliseconds(100));
      string? text = FocusedText();
      List<ReplacementResult> results = _log.ReplacementsSince(mark);
      bool replaced = results.Count == rehearsal.Replacements - changesBefore
          && results.TrueForAll(result => Attempt.IsReplaced(result));
      KeyChecks checks = KeysChecked().Since(keys);
      long evaluated = EvaluatedWords() - evaluatedBefore;

      // The worker shares this process, so a collection can make it late.
      double paused = (GC.GetTotalPauseDuration() - pausedBefore).TotalMilliseconds;
      long rehearsed = rehearsal.Evaluated - rehearsedBefore;
      string detail = $"reached Navpaky {arrived}, replacements [{string.Join('/', results)}], "
          + $"one expected {changes}, Words evaluated {evaluated} (engine alone {rehearsed}), "
          + $"Layout as expected {layout}, "
          + $"{Compare(text, rehearsal.Text)}, {checks}, garbage collection {paused:F0} ms";
      return new PlayedMove(
          move.Kind,
          Seen: arrived && replaced,
          TextAsExpected: text == rehearsal.Text,
          LayoutAsExpected: layout,
          HasResult: results.Count > 0,
          Unconfirmed: move.Keys.Count > 0 && checks.AnyUnconfirmed,
          WordsEvaluated: evaluated == rehearsed,
          Late: PlayedMove.IsLate(move.Kind, arrived, changes, results),
          Detail: detail);
    }

    private long EvaluatedWords() {
      return Volatile.Read(ref _counts)?.Words.Evaluated ?? 0;
    }

    private void Do(Move move, Action hotkey) {
      switch (move.Kind) {
        case MoveKind.Type:
          ScanInput.Type(move.Keys);
          break;
        case MoveKind.TypeAtOnce:
          ScanInput.TypeAtOnce(move.Keys);
          break;
        case MoveKind.HotkeyOnAllText:
          Input.Control('a');
          Thread.Sleep(_settle);
          hotkey();
          break;
        case MoveKind.Undo:
          Input.Control('z');
          break;
        case MoveKind.SwitchLayout:
          SwitchHere(move.Layout);
          break;
        default:
          hotkey();
          break;
      }
    }

    // Whether the worker saw what the move sent; an AltGr key must have been seen as one.
    private bool HasArrived(Move move, EventLog.Position mark) {
      switch (move.Kind) {
        case MoveKind.Type or MoveKind.TypeAtOnce:
          List<KeyDown> seen = [.. _log.KeyDownsSince(mark)
              .Where(key => key.Kind is KeyKind.Character or KeyKind.Space)];
          return seen.Select(key => (key.Keystroke.ScanCode, key.Keystroke.AltGr))
              .SequenceEqual(move.Keys.Select(key => (key.ScanCode, key.AltGr)));
        case MoveKind.Undo:
          return _log.UndosSince(mark) > 0;
        case MoveKind.SwitchLayout:
          return true;
        default:
          return _log.EventsSince(mark).Exists(
              seen => seen.Event is ManualCorrectionRequested);
      }
    }

    // Opens the page with the multi-line box in the default browser, or in Edge when that one
    // does not show the box to UI Automation.
    private Point? OpenTypingPage() {
      if (Desktop.FindWindow(_pageTitle, TimeSpan.Zero) is not null) {
        throw new RecoveryException(
            $"close the browser tab titled \"{_pageTitle}\" of an earlier run, then run again");
      }

      string page = Path.Join(AppContext.BaseDirectory, "typing-page.html");
      string[] targets = [page, "microsoft-edge:" + new Uri(page).AbsoluteUri];
      foreach (string target in targets) {
        Process.Start(new ProcessStartInfo(target) { UseShellExecute = true })?.Dispose();
        if (Desktop.FindWindow(_typingPageTitle, TimeSpan.FromSeconds(20)) is not { } window) {
          continue;
        }

        if (FindBox(window, "check-text", "Text") is { } box) {
          _restorer.Defer("typing page tab", () => CloseTypingPage(window, box));
          return box;
        }

        CloseTypingPage(window, Desktop.Center(window));
        Thread.Sleep(_settle);
      }

      return null;
    }
  }
}
