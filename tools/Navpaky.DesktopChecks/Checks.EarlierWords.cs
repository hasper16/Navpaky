using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text.Json;
using Navpaky.Core;
using Navpaky.Core.Detection;
using Navpaky.Core.Languages;
using Navpaky.Win32.Replacement;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Input.KeyboardAndMouse;

namespace Navpaky.DesktopChecks {
  // The checks of change fix-earlier-words-by-hotkey: "Fix the previous word" in the test window,
  // Notepad, a browser's multi-line box and VS Code.
  internal sealed partial class Checks {
    private const ushort _leftScan = 0x4B;
    private const int _mostWarmUps = 6;

    // Longer than the 10 s for which Navpaky keeps earlier Words.
    private static readonly TimeSpan _forgotten = TimeSpan.FromSeconds(11);

    public int RunEarlierWords() {
      UnloadLayoutsOfStoppedRun();
      Begin(minutes: 4);
      if (!CanPlay()) {
        return End();
      }

      uint clipboard = PInvoke.GetClipboardSequenceNumber();
      Point box = First().Ordinary;
      Step("Several Words, test window", () => ExpectGuideTexts("test window", box));
      Step("Every Hotkey", () => CheckEveryHotkey(box));
      Step("What ends it", () => CheckWhatEndsIt(box));
      Step("Typing during a long step", () => CheckKeyDuringLongStep(box));
      Step("Notepad", () => {
        Point notepad = OpenNotepad()
            ?? throw new RecoveryException("Notepad did not open the test file");
        ExpectGuideTexts("Notepad", notepad);

        // Notepad lost the middle Words with this Hotkey more often than with the other one.
        ExpectScenario(
            "Several Words, Notepad, double tap of Shift: one Word further back with each of "
                + "three presses",
            notepad,
            Scenarios.GoingBackWithShift,
            DoubleTapShift);
        ExpectScenario(
            "Ctrl+Z, Notepad: takes back one step, and the next press goes on from there",
            notepad,
            Scenarios.UndoOfOneStep);
      });
      Step("browser", () => {
        Point page = OpenTypingPage()
            ?? throw new RecoveryException("no browser showed the page's box");
        ExpectGuideTexts("browser", page);
      });
      Step("App that doesn't show its text", CheckVsCodeEarlierWords);

      // Last, as an Undo makes its Words Protected Words.
      Step("Leaving during the Undo of a long step", () => CheckLeavingDuringUndo(box));
      Step("Ctrl+Z, after an Auto Correction", () => ExpectScenario(
          "Ctrl+Z, test window: after an Auto Correction the Hotkey undoes it",
          box,
          Scenarios.HotkeyAfterCorrection));
      ExpectClipboardUntouched("the clipboard is untouched after every check", clipboard);
      return End();
    }

    private static void Hold(VIRTUAL_KEY key, ushort scanCode, bool up) {
      Input.Key(key, scanCode, up);
      Thread.Sleep(_tapGap);
    }

    private void ExpectGuideTexts(string where, Point box) {
      string[] variants = [string.Empty, ", a Space at the end", ", two spaces between two Words"];
      foreach ((string typed, string variant) in Scenarios.GuideTexts.Zip(variants)) {
        ExpectScenario(
            $"Several Words, {where}{variant}: one Word further back with each of three presses, "
                + "nothing with the fourth",
            box,
            finder => Scenarios.GoingBack(finder, typed));
      }
    }

    // Each with its modifiers held from the first press to the last.
    private void CheckEveryHotkey(Point box) {
      (string Name, Hotkey Hotkey, (VIRTUAL_KEY Key, ushort Scan)[] Held, VIRTUAL_KEY Key,
          ushort Scan)[] ways = [
              ("Win+Space", Hotkey.WinSpace, [(VIRTUAL_KEY.VK_LWIN, _winScan)],
                  VIRTUAL_KEY.VK_SPACE, _spaceScan),
              ("Ctrl+Space", Hotkey.CtrlSpace, [(VIRTUAL_KEY.VK_LCONTROL, _ctrlScan)],
                  VIRTUAL_KEY.VK_SPACE, _spaceScan),
              ("Ctrl+Alt+K", Scenarios.Hotkey,
                  [(VIRTUAL_KEY.VK_LCONTROL, _ctrlScan), (VIRTUAL_KEY.VK_LMENU, _altScan)],
                  VIRTUAL_KEY.VK_K, _kScan)];
      foreach ((string name, Hotkey hotkey, var held, VIRTUAL_KEY key, ushort scan) in ways) {
        ExpectInTime(
            $"Every Hotkey, {name} with the modifier held: the same, and Start stays closed",
            () => PressHeld(box, hotkey, held, key, scan));
      }
    }

    private LineTry PressHeld(
        Point box,
        Hotkey hotkey,
        (VIRTUAL_KEY Key, ushort Scan)[] held,
        VIRTUAL_KEY key,
        ushort scan) {
      Scenario scenario = Scenarios.GoingBack(Finder(), Scenarios.GuideTexts[0]);
      bool down = false;
      Outcome outcome;
      try {
        (outcome, _) = Play(
            box,
            scenario with { Settings = scenario.Settings with { Hotkey = hotkey } },
            () => {
              if (!down) {
                Array.ForEach(held, modifier => Hold(modifier.Key, modifier.Scan, up: false));
                down = true;
              }

              Input.Press(key, scan);
            });
      } finally {
        // Also after a fault: a modifier left down would change what the user types.
        if (down) {
          Array.ForEach(held, modifier => Hold(modifier.Key, modifier.Scan, up: true));
        }
      }

      Thread.Sleep(_quiet);
      string left = ScanInput.ModifiersDown();
      bool inFront = IsTestWindow(PInvoke.GetForegroundWindow());
      bool clean = left == "none" && inFront;
      return new LineTry(
          outcome.Passed && clean,
          outcome.Late && clean,
          $"{outcome}, modifiers down {left}, test window in front {inFront}");
    }

    private void CheckWhatEndsIt(Point box) {
      ExpectEnded("a click", box, () => Did(
          () => Input.Click(box), seen => seen.Event is MouseClick));
      ExpectEnded("an arrow key", box, () => Did(
          () => Input.Press(VIRTUAL_KEY.VK_LEFT, _leftScan),
          seen => seen.Event is KeyDown { Kind: KeyKind.Navigation }));
      ExpectEnded("11 seconds", box, () => {
        Thread.Sleep(_forgotten);
        return true;
      });
      ExpectEnded("a Layout Switch by the user", box, () => SwitchAsUser(SpecWords.EnglishUs));
    }

    private bool Did(Action act, Predicate<EventLog.Seen> seen) {
      EventLog.Position mark = _log.Mark();
      act();
      return EventLog.WaitFor(() => _log.EventsSince(mark).Exists(seen), _eventWait);
    }

    // After one press the act comes, and the next press must be a new request: it leaves the
    // text alone and goes to the next Layout.
    private void ExpectEnded(string what, Point box, Func<bool> act) {
      ExpectInTime(
          $"What ends it, {what}: the next press leaves the earlier Words and switches Layout",
          () => EndAfterOneStep(box, act));
    }

    private LineTry EndAfterOneStep(Point box, Func<bool> act) {
      Scenario scenario = Scenarios.GoingBack(Finder(), Scenarios.GuideTexts[0]);
      Scenario oneStep = scenario with { Changes = 1, Moves = [.. scenario.Moves.Take(2)] };
      (Outcome outcome, Rehearsal rehearsal) = Play(box, oneStep, () => ScanInput.Hotkey());
      if (outcome.Late) {
        return LineTry.LateIn(outcome);
      }

      bool happened = act();
      LayoutId? before = CurrentLayout();
      EventLog.Position mark = _log.Mark();
      ScanInput.Hotkey();
      bool requested = EventLog.WaitFor(() => HasArrived(Move.Hotkey, mark), _eventWait);
      Thread.Sleep(_quiet);
      int replaced = _log.ReplacementsSince(mark).Count;
      bool switched = CurrentLayout() != before;
      string? text = FocusedText();
      bool passed = outcome.Passed && happened && requested && replaced == 0 && switched
          && text == rehearsal.Text;
      string detail = $"{outcome}; seen {happened}, next press seen {requested}, "
          + $"replacements {replaced}, Layout switched {switched}, {Compare(text, rehearsal.Text)}";
      return new LineTry(passed, Late: false, detail);
    }

    private void CheckKeyDuringLongStep(Point box) {
      ExpectInTime(
          "Typing during a long step: with ten Words the letter comes after the whole text",
          () => TypeDuringLongStep(box));
    }

    private LineTry TypeDuringLongStep(Point box) {
      (Outcome outcome, Rehearsal rehearsal) = Play(
          box, Scenarios.TenWordsButTheFirst(Finder()), () => ScanInput.Hotkey());
      if (outcome.Late) {
        return LineTry.LateIn(outcome);
      }

      Keystroke letter = Finder().KeysOf(SpecWords.EnglishUs, "f")[0];
      EventLog.Position mark = _log.Mark();
      ScanInput.Hotkey(letter);
      string expected = rehearsal.Hotkey().Type([letter]).Text;
      EventLog.WaitFor(() => _log.ReplacementsSince(mark).Count > 0, _replaceWait);
      EventLog.WaitFor(() => FocusedText() == expected, _textWait);
      Thread.Sleep(_quiet);
      string? text = FocusedText();
      bool during = _log.KeyDownsSince(mark).Exists(
          key => key.Held && key.Keystroke.ScanCode == letter.ScanCode);
      List<ReplacementResult> results = _log.ReplacementsSince(mark);
      bool passed = outcome.Passed && during && text == expected
          && results.Count == 1 && Attempt.IsReplaced(results[0]);
      string detail = $"{outcome}; the letter waited for the step {during}, replacements "
          + $"[{string.Join('/', results)}], {Compare(text, expected)}";
      bool late = outcome.Passed && during && PlayedMove.IsLate(true, results);
      return new LineTry(passed, late, detail);
    }

    private void CheckLeavingDuringUndo(Point box) {
      ExpectInTime(
          "Leaving during the Undo of a long step: the other window gets no text and no Ctrl+Z",
          () => LeaveDuringUndo(box));
    }

    private LineTry LeaveDuringUndo(Point box) {
      Focus(Second().Ordinary);
      EmptyBox();
      int undoKeys = Second().UndoKeysSeen();
      Scenario scenario = Scenarios.TenWordsButTheFirst(Finder());
      Scenario whole = scenario with {
        Changes = scenario.Changes + 1,
        Moves = [.. scenario.Moves, Move.Hotkey],
      };
      (Outcome outcome, _) = Play(box, whole, () => ScanInput.Hotkey());
      if (outcome.Late) {
        return LineTry.LateIn(outcome);
      }

      EventLog.Position mark = _log.Mark();
      Input.Control('z');
      Input.Click(Second().Ordinary);
      Thread.Sleep(TimeSpan.FromSeconds(1));
      List<ReplacementResult> results = _log.ReplacementsSince(mark);
      bool cut = results is [ReplacementResult.Cut];
      bool inFront = WindowAt(Second().Ordinary) == PInvoke.GetForegroundWindow();
      int length = FocusedText()?.Length ?? -1;
      int undoKeysAfter = Second().UndoKeysSeen();
      string down = ScanInput.ModifiersDown();
      bool clean = outcome.Passed && inFront && length == 0 && undoKeysAfter == undoKeys
          && down == "none";
      string detail = $"{outcome}; replacements [{string.Join('/', results)}], "
          + $"the other window in front {inFront}, characters there {length}, Ctrl+Z seen there "
          + $"{undoKeysAfter - undoKeys}, modifiers down {down}";
      return new LineTry(clean && cut, clean && PlayedMove.IsLate(true, results), detail);
    }

    // Navpaky reads this app's text twice in vain before it retypes without a check, and a step
    // back always needs the check.
    private void CheckVsCodeEarlierWords() {
      if (VsCodePath() is not { } code) {
        _report.Skip("App that doesn't show its text", "VS Code is not installed");
        return;
      }

      (Point editor, string file) = OpenVsCode(code);
      Apply(Scenarios.FixingEarlierWords);
      Focus(editor);
      var warmUps = new List<ReplacementResult?>();
      do {
        warmUps.Add(CorrectLastInVsCode("ghbdtn").Result);
      } while (warmUps[^1] != ReplacementResult.Retyped && warmUps.Count < _mostWarmUps);

      ExpectInTime(
          "App that doesn't show its text, VS Code: only the last Word changes, and the next two "
              + "presses change nothing, the Layout included",
          () => GoBackInVsCode(file, warmUps));
    }

    private LineTry GoBackInVsCode(string file, IReadOnlyList<ReplacementResult?> warmUps) {
      string typed = Scenarios.GuideTexts[0];
      (ReplacementResult? first, KeyChecks keys) = CorrectLastInVsCode(typed, endLine: false);
      if (first == ReplacementResult.TooLate) {
        // The next try begins on a line of its own.
        Input.Enter();
        return new LineTry(Passed: false, Late: true, $"first press {first}, {keys}");
      }

      LayoutId? layout = CurrentLayout();
      EventLog.Position mark = _log.Mark();
      for (int press = 0; press < 2; press++) {
        ScanInput.Hotkey();
        Thread.Sleep(_quiet);
      }

      int requests = _log.EventsSince(mark).Count(
          seen => seen.Event is ManualCorrectionRequested);
      List<ReplacementResult> later = _log.ReplacementsSince(mark);
      bool sameLayout = CurrentLayout() == layout;
      Input.Control('s');
      Thread.Sleep(TimeSpan.FromSeconds(1));
      string last = File.ReadAllText(file).Split('\n')[^1];
      string expected = Finder().Rehearse(SpecWords.EnglishUs, Scenarios.FixingEarlierWords)
          .Play(Scenarios.GoingBack(Finder(), typed).Moves[0])
          .Hotkey().Text;
      bool passed = first == ReplacementResult.Retyped && requests == 2 && sameLayout
          && !later.Exists(result => Attempt.IsReplaced(result)) && last == expected;
      IEnumerable<string> warmed = warmUps.Select(result => result?.ToString() ?? "none");
      string detail = $"first Words [{string.Join('/', warmed)}], first press {first}, {keys}, "
          + $"next presses seen {requests} of 2, their replacements "
          + $"[{string.Join('/', later)}], same Layout {sameLayout}, {Compare(last, expected)}";
      return new LineTry(passed, Late: false, detail);
    }

    // Types the text on a line of its own and presses the Hotkey once. Repeats only when a key
    // could not be confirmed, before the press.
    private (ReplacementResult? Result, KeyChecks Keys) CorrectLastInVsCode(
        string text, bool endLine = true) {
      KeyChecks keys = default;
      for (int attempt = 0; attempt < 3; attempt++) {
        SwitchHere(SpecWords.EnglishUs);
        KeyChecks before = KeysChecked();
        EventLog.Position typed = _log.Mark();
        IReadOnlyList<Keystroke> strokes = Finder().KeysOf(SpecWords.EnglishUs, text);
        ScanInput.Type(strokes);
        EventLog.WaitFor(() => HasArrived(Move.Type(strokes), typed), _eventWait);
        keys = KeysChecked().Since(before);
        if (!keys.AnyUnconfirmed) {
          break;
        }

        Input.Enter();
      }

      EventLog.Position mark = _log.Mark();
      ScanInput.Hotkey();
      EventLog.WaitFor(() => _log.ReplacementsSince(mark).Count > 0, _replaceWait);
      Thread.Sleep(TimeSpan.FromMilliseconds(300));
      List<ReplacementResult> results = _log.ReplacementsSince(mark);
      if (endLine) {
        Input.Enter();
      }

      return (results.Count == 0 ? null : results[^1], keys);
    }

    // A separate VS Code with a throwaway profile, never the user's own. Its text stays hidden
    // from UI Automation, and no suggestion can take the Enter that ends a line.
    private (Point Editor, string File) OpenVsCode(string code) {
      string folder = Path.Join(Path.GetTempPath(), $"navpaky-desktop-check-{Guid.NewGuid():N}");
      string fileName = $"navpaky-check-{Guid.NewGuid():N}.txt";
      string file = Path.Join(folder, fileName);
      string user = Path.Join(folder, "profile", "User");
      Directory.CreateDirectory(user);
      _restorer.Defer("VS Code test folder", () => Directory.Delete(folder, recursive: true));
      File.WriteAllText(file, string.Empty);
      File.WriteAllText(
          Path.Join(user, "settings.json"),
          JsonSerializer.Serialize(new Dictionary<string, object> {
            ["editor.accessibilitySupport"] = "off",
            ["editor.wordBasedSuggestions"] = "off",
            ["editor.acceptSuggestionOnEnter"] = "off",
            ["window.customMenuBarAltFocus"] = false,
            ["workbench.startupEditor"] = "none",
            ["update.mode"] = "none",
          }));
      StartVsCode(code, folder, file);
      HWND window = Desktop.FindWindow(fileName, TimeSpan.FromSeconds(40))
          ?? throw new RecoveryException("the VS Code window did not appear");

      // Below the always-on-top test windows, so clicks reach the editor.
      PInvoke.MoveWindow(window, 80, 320, 900, 500, true);
      Thread.Sleep(TimeSpan.FromSeconds(2));
      return (Desktop.Center(window), file);
    }
  }
}
