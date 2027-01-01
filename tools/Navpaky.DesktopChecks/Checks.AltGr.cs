using System.Drawing;
using System.Runtime.InteropServices;
using Navpaky.Core;
using Navpaky.Core.Detection;
using Navpaky.Core.Languages;
using Navpaky.Win32.Replacement;
using Windows.Win32;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using Windows.Win32.UI.WindowsAndMessaging;

namespace Navpaky.DesktopChecks {
  // The checks of change support-altgr-and-dead-keys, and the one about AltGr of
  // add-more-typing-languages.
  internal sealed partial class Checks {
    private const ushort _aScan = 0x1E;

    public int RunAltGrAndDeadKeys() {
      UnloadLayoutsOfStoppedRun();
      Begin(minutes: 3);
      if (!CanPlay() || !CanLoadLayouts()) {
        return End();
      }

      Point box = First().Ordinary;
      Step("Polish AltGr", () => CheckPolish(box));
      Step("Spanish dead keys", () => CheckSpanish(box));
      Step("Space after a dead key", () => {
        UseLayouts(TypingLanguages.UsInternational);
        ExpectWithLoaded(
            "Space after a dead key, US-International: the first completes the apostrophe, the "
                + "second ends the Word",
            box,
            Scenarios.ApostropheThenSpace);
      });
      Step("Russian - Mnemonic", () => {
        UseLayouts(TypingLanguages.RussianMnemonic);
        ExpectWithLoaded(
            "Russian - Mnemonic: a Russian Word typed in English (US), then Ctrl+Z",
            box,
            Scenarios.ToMnemonic);
        ExpectWithLoaded(
            "Russian - Mnemonic: an English Word that ends with a dead key, then Ctrl+Z",
            box,
            Scenarios.FromMnemonic);
      });
      Step("Layouts unloaded", () => UseLayouts());
      return End();
    }

    // Left Ctrl+left Alt+A, which a Layout with AltGr could take for AltGr+A.
    private static void CtrlAltA() {
      Input.Key(VIRTUAL_KEY.VK_LCONTROL, _ctrlScan, up: false);
      Input.Key(VIRTUAL_KEY.VK_LMENU, _altScan, up: false);
      Input.Press(VIRTUAL_KEY.VK_A, _aScan);
      Input.Key(VIRTUAL_KEY.VK_LMENU, _altScan, up: true);
      Input.Key(VIRTUAL_KEY.VK_LCONTROL, _ctrlScan, up: true);
    }

    private static bool IsMenuOpen() {
      var info = new GUITHREADINFO { cbSize = (uint)Marshal.SizeOf<GUITHREADINFO>() };
      uint thread = PInvoke.GetWindowThreadProcessId(PInvoke.GetForegroundWindow());
      return !PInvoke.GetGUIThreadInfo(thread, ref info)
          || (info.flags & GUITHREADINFO_FLAGS.GUI_INMENUMODE) != 0;
    }

    private void CheckPolish(Point box) {
      UseLayouts(TypingLanguages.Polish);
      ExpectWithLoaded(
          "AltGr letters, test window: Words that begin and end with one arrive whole after a "
              + "Correction",
          box,
          Scenarios.PolishAltGr);
      Step("AltGr pressed during a Correction", () => CheckAltGrDuringCorrection(box));
      Step("Letter behind AltGr", () => CheckLetterBehindAltGr(box));
      Step("Own Ctrl+Alt Hotkey", () => CheckOwnCtrlAltHotkey(box));
      Step("AltGr letters, Notepad", () => ExpectWithLoaded(
          "AltGr letters, Notepad: the same",
          OpenNotepad() ?? throw new RecoveryException("Notepad did not open the test file"),
          Scenarios.PolishAltGr));
      Step("AltGr letters, browser", () => ExpectWithLoaded(
          "AltGr letters, browser: the same",
          OpenTypingPage() ?? throw new RecoveryException("no browser showed the page's box"),
          Scenarios.PolishAltGr));
    }

    // The letter may arrive just before the window has the new Layout, where AltGr types nothing,
    // so the Word before it and the modifiers are what counts.
    private void CheckAltGrDuringCorrection(Point box) {
      ExpectInTime(
          "AltGr pressed during a Correction: the Word is right and no modifier stays pressed",
          () => PressAltGrDuringCorrection(box));
    }

    private LineTry PressAltGrDuringCorrection(Point box) {
      Scenario scenario = Scenarios.PolishByHotkey(Finder());
      Scenario typing = scenario with { Changes = 0, Moves = [scenario.Moves[0]] };
      (Outcome outcome, Rehearsal rehearsal) = Play(box, typing, () => ScanInput.Hotkey());
      string corrected = rehearsal.Hotkey().Text;
      var letter = new Keystroke(_aScan, false, false, AltGr: true);
      EventLog.Position mark = _log.Mark();
      ScanInput.HotkeyThenHoldAltGr(letter);
      bool untilDone = EventLog.WaitFor(
          () => _log.ReplacementsSince(mark).Count > 0, _replaceWait);
      Thread.Sleep(_quiet);
      ScanInput.ReleaseAltGr();
      Thread.Sleep(_quiet);
      string? text = FocusedText();
      string withLetter = corrected
          + Finder().TextOf(TypingLanguages.Polish, [letter]);
      bool during = _log.KeyDownsSince(mark).Exists(
          key => key.Held && key.Keystroke.AltGr && key.Keystroke.ScanCode == _aScan);
      List<ReplacementResult> results = _log.ReplacementsSince(mark);
      string down = ScanInput.ModifiersDown();
      bool passed = outcome.Passed && during && untilDone && results.Count == 1
          && Attempt.IsReplaced(results[0])
          && (text == corrected || text == withLetter) && down == "none";
      string detail = $"{outcome}; the key waited for the Correction {during}, replacements "
          + $"[{string.Join('/', results)}], letter typed {text == withLetter}, "
          + $"{Compare(text, withLetter)}, modifiers down {down}";
      bool late = outcome.Passed && during && down == "none" && PlayedMove.IsLate(true, results);
      return new LineTry(passed, late, detail);
    }

    // In the Russian Layout that key types nothing, as the user guide says.
    private void CheckLetterBehindAltGr(Point box) {
      WrongWord word = Finder().Kept(TypingLanguages.Polish, keys => keys[^1].AltGr);

      // The Hotkey would also leave a Word with an unconfirmed key alone, which proves nothing.
      var outcome = Outcome.UntilConfirmed(() => {
        Apply(Scenarios.ByHotkey);
        OpenLine(box, SpecWords.Russian);
        KeyChecks before = KeysChecked();
        EventLog.Position mark = _log.Mark();
        ScanInput.Type(word.Keys);
        bool menuAfterKeys = IsMenuOpen();

        // AltGr reports keys of its own, so the number of keys alone does not show the last letter.
        ushort last = word.Keys[^1].ScanCode;
        bool arrived = EventLog.WaitFor(
            () => _log.KeyDownsSince(mark).Count(key => key.Keystroke.ScanCode == last)
                >= word.Keys.Count(key => key.ScanCode == last),
            _eventWait);
        KeyChecks checks = KeysChecked().Since(before);
        EventLog.Position pressed = _log.Mark();
        ScanInput.Hotkey();
        bool requested = EventLog.WaitFor(() => HasArrived(Move.Hotkey, pressed), _eventWait);
        Thread.Sleep(_quiet);
        int keys = _log.KeyDownsSince(mark).Count;
        int replaced = _log.ReplacementsSince(pressed).Count;
        bool switched = CurrentLayout() != SpecWords.Russian;
        string? text = FocusedText();
        bool stayed = !string.IsNullOrEmpty(text)
            && !text.Contains(word.Corrected, StringComparison.Ordinal);
        bool menu = menuAfterKeys || IsMenuOpen();
        string detail = $"keys seen {keys} for {word.Keys.Count}, last letter {arrived}, "
            + $"Hotkey seen {requested}, replacements {replaced}, Layout switched {switched}, "
            + $"characters {text?.Length}, menu open {menu}, {checks}";
        return new Outcome(
            [
                new PlayedMove(
                    MoveKind.Hotkey,
                    Seen: requested && arrived && keys >= word.Keys.Count && !menu,
                    TextAsExpected: stayed,
                    LayoutAsExpected: true,
                    HasResult: replaced > 0,
                    Unconfirmed: checks.AnyUnconfirmed,
                    Detail: detail),
            ],
            1);
      });
      string down = ScanInput.ModifiersDown();
      Expect(
          "Letter behind AltGr, Russian current: the Hotkey does not make the Polish Word, no "
              + "menu opens and no modifier stays pressed",
          outcome.Passed && down == "none",
          $"{outcome}, modifiers down {down}");
    }

    private void CheckOwnCtrlAltHotkey(Point box) {
      Apply(Scenarios.ByHotkey with {
        Hotkey = Hotkey.Custom(KeyModifiers.Control | KeyModifiers.Alt, (ushort)VIRTUAL_KEY.VK_A),
      });
      OpenLine(box, TypingLanguages.Polish);
      var letter = new Keystroke(_aScan, false, false, AltGr: true);
      var typing = Move.Type(letter);
      EventLog.Position mark = _log.Mark();
      ScanInput.Type(typing.Keys);
      bool typed = EventLog.WaitFor(() => HasArrived(typing, mark), _eventWait);
      Thread.Sleep(_quiet);
      bool taken = HasArrived(Move.Hotkey, mark);
      string? text = FocusedText();
      string expected = Finder().TextOf(TypingLanguages.Polish, [letter]);
      bool letterCame = text == expected;
      mark = _log.Mark();
      CtrlAltA();
      bool requested = EventLog.WaitFor(() => HasArrived(Move.Hotkey, mark), _eventWait);
      Thread.Sleep(_quiet);
      bool same = FocusedText() == expected;
      string down = ScanInput.ModifiersDown();
      string detail = $"AltGr key seen {typed}, taken for the Hotkey {taken}, "
          + $"{Compare(text, expected)}, Hotkey seen {requested}, no further letter {same}, "
          + $"modifiers down {down}";
      Expect(
          "Own Ctrl+Alt Hotkey, Polish: AltGr+A types its letter, left Ctrl+left Alt+A is the "
              + "Hotkey",
          typed && !taken && letterCame && requested && same && down == "none",
          detail);
    }

    private void CheckSpanish(Point box) {
      UseLayouts(TypingLanguages.Spanish);
      ExpectWithLoaded(
          "Hotkey after combined letters, Spanish: the whole Word turns, and comes back whole",
          box,
          Scenarios.SpanishDeadKey);
      ExpectWithLoaded(
          "Hotkey after combined letters, Spanish, text selected: the whole Word turns",
          box,
          Scenarios.SpanishDeadKeySelected);

      IReadOnlyList<Keystroke> word = Finder().KeysOf(TypingLanguages.Spanish, "talá");
      Keystroke[] waiting = [.. word.Take(word.Count - 1)];
      CheckHotkeyWhileDeadKeyWaits(box, waiting);

      // The Correction is on here, so that nothing changes is Navpaky's doing.
      Keystroke letter = word[^1];
      Keystroke accent = word[^2];
      Keystroke space = new(_spaceScan, false, false);
      ExpectAfterBackspace(
          "Waiting dead key, Spanish: Backspace takes the accent alone",
          box,
          waiting,
          "tal",
          [letter, space]);
      ExpectAfterBackspace(
          "Waiting dead key, Spanish: after a letter it does not combine with, nothing is "
              + "corrected",
          box,
          [accent, Finder().KeysOf(TypingLanguages.Spanish, "x")[0]],
          "\u00B4",
          [space]);
    }

    private void CheckHotkeyWhileDeadKeyWaits(Point box, Keystroke[] keys) {
      var outcome = Outcome.UntilConfirmed(() => {
        Apply(Scenarios.ByHotkey);
        OpenLine(box, TypingLanguages.Spanish);
        KeyChecks before = KeysChecked();
        EventLog.Position mark = _log.Mark();
        ScanInput.Type(keys);
        bool typed = EventLog.WaitFor(() => HasArrived(Move.Type(keys), mark), _eventWait);
        KeyChecks checks = KeysChecked().Since(before);
        ScanInput.Hotkey();
        bool requested = EventLog.WaitFor(() => HasArrived(Move.Hotkey, mark), _eventWait);
        Thread.Sleep(_quiet);
        int replaced = _log.ReplacementsSince(mark).Count;
        bool switched = CurrentLayout() != TypingLanguages.Spanish;
        string? text = FocusedText();

        // Ends the dead key that may still wait in the window.
        Input.Space();
        string detail = $"keys seen {typed}, Hotkey seen {requested}, replacements {replaced}, "
            + $"Layout switched {switched}, characters {text?.Length}, {checks}";
        return new Outcome(
            [
                new PlayedMove(
                    MoveKind.Hotkey,
                    Seen: typed && requested && replaced == 0,
                    TextAsExpected: text is "tal" or "tal\u00B4",
                    LayoutAsExpected: switched,
                    HasResult: replaced > 0,
                    Unconfirmed: checks.AnyUnconfirmed,
                    Detail: detail),
            ],
            1);
      });
      Expect(
          "Waiting dead key, Spanish: the Hotkey only switches the Layout",
          outcome.Passed,
          outcome.ToString());
    }

    private void ExpectAfterBackspace(
        string item, Point box, Keystroke[] before, string left, Keystroke[] after) {
      Rehearsal rehearsal = Finder().Rehearse(TypingLanguages.Spanish, Scenarios.Correcting)
          .Type(before).Backspace(left).Type(after);
      string expected = rehearsal.Text;
      var outcome = Outcome.UntilConfirmed(() => {
        Apply(Scenarios.Correcting);
        OpenLine(box, TypingLanguages.Spanish);
        KeyChecks checksBefore = KeysChecked();
        long evaluatedBefore = EvaluatedWords();
        EventLog.Position mark = _log.Mark();
        ScanInput.Type(before);
        Input.Backspaces(1);
        ScanInput.Type(after);
        int sent = before.Length + after.Length + 1;
        int seen = WaitForKeys(mark, sent).Count;
        Thread.Sleep(_quiet);
        KeyChecks checks = KeysChecked().Since(checksBefore);
        int replaced = _log.ReplacementsSince(mark).Count;
        long evaluated = EvaluatedWords() - evaluatedBefore;
        string? text = FocusedText();
        string detail = $"keys seen {seen} of {sent}, replacements {replaced}, "
            + $"Words evaluated {evaluated} (engine alone {rehearsal.Evaluated}), "
            + $"{Compare(text, expected)}, {checks}";
        return new Outcome(
            [
                new PlayedMove(
                    MoveKind.Type,
                    Seen: seen == sent && replaced == 0,
                    TextAsExpected: text == expected,
                    LayoutAsExpected: CurrentLayout() == TypingLanguages.Spanish,
                    HasResult: replaced > 0,
                    Unconfirmed: checks.AnyUnconfirmed,
                    WordsEvaluated: evaluated == rehearsal.Evaluated,
                    Detail: detail),
            ],
            1);
      });
      Expect(item, outcome.Passed, outcome.ToString());
    }
  }
}
