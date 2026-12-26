using System.Drawing;
using Navpaky.Core;
using Navpaky.Core.Languages;
using Windows.Win32;

namespace Navpaky.DesktopChecks {
  // The checks of change correct-typos: Typo Corrections in the test window and Notepad, with the
  // Layout that must stay. Only the spec's example Words are typed; reports carry no text.
  internal sealed partial class Checks {
    private const string _typo = "the wrold";
    private const string _fixed = "the world";

    private static readonly Settings _typosOn = new(
        TriggerKeys: TriggerKeys.Space | TriggerKeys.Enter | TriggerKeys.Tab,
        CorrectSwappedLetters: true,
        CorrectNeighbouringKey: true);

    public int RunTypoCorrection() {
      Begin(minutes: 2);
      LayoutId[] installed = [.. InstalledLayouts()];
      if (!installed.Contains(SpecWords.EnglishUs) || !installed.Contains(SpecWords.Russian)) {
        Expect(
            "prerequisites",
            false,
            "install the English (US) and Russian Layouts, then run again");
        return End();
      }

      uint clipboard = PInvoke.GetClipboardSequenceNumber();
      Step("switched off", CheckTyposOff);
      Step("Trigger Keys", CheckTypoTriggerKeys);
      Step("the Word before", CheckTypoWordBefore);
      Step("a wrong-layout Word", CheckTypoAfterWrongLayout);
      Step("Notepad", CheckTypoInNotepad);

      // Last, because an Undo makes the typed Word a Protected Word for the rest of the run.
      Step("Undo", CheckTypoUndo);
      ExpectClipboardUntouched("the clipboard is untouched", clipboard);
      Apply(new Settings());
      return End();
    }

    private void CheckTyposOff() {
      Apply(new Settings());
      Attempt off = TypePhrase(First().Ordinary, _typo, Input.Space, expectReplacement: false);
      ExpectTyped("switched off: the typo stays", off, replaced: false, _typo + " ");
    }

    private void CheckTypoTriggerKeys() {
      Point box = First().Ordinary;
      Apply(_typosOn);
      Attempt space = TypePhrase(box, _typo, Input.Space, expectReplacement: true);
      ExpectTyped("Space corrects the typo", space, replaced: true, _fixed + " ");

      Attempt tab = TypePhrase(box, _typo, () => Input.Tab(), expectReplacement: true);
      bool delivered = PasswordBoxHasFocus();
      Focus(box);
      string? text = FocusedText();
      Expect(
          "Tab corrects the typo and is delivered after it",
          tab.Replaced && delivered && text == _fixed,
          $"{tab}, Tab moved focus on {delivered}, {Compare(text, _fixed)}");

      Attempt enter = TypePhrase(box, _typo, Input.Enter, expectReplacement: false);
      ExpectTyped("Enter leaves the typo", enter, replaced: false, _typo);
    }

    private void CheckTypoWordBefore() {
      Point box = First().Ordinary;
      Apply(_typosOn);
      Attempt first = TypePhrase(box, "wrold", Input.Space, expectReplacement: false);
      ExpectTyped("the first Word of a line stays", first, replaced: false, "wrold ");

      Attempt clicked = Attempt.UntilConfirmed(() => {
        bool landed = SwitchIn(box, SpecWords.EnglishUs);
        EmptyBox();
        Start start = StartTyping(landed);
        Input.Type("the ");
        Thread.Sleep(_quiet);
        Input.Click(box);
        Thread.Sleep(_quiet);
        Input.Type("wrold ");
        Thread.Sleep(_quiet);
        return Read(start, expected: false);
      });
      ExpectTyped("a click forgets the Word before", clicked, replaced: false, _typo + " ");
    }

    private void CheckTypoAfterWrongLayout() {
      Apply(_typosOn);
      Attempt wrong = Corrected(First().Ordinary, Input.Space);
      Expect(
          "a wrong-layout Word is still corrected, with its Layout Switch",
          wrong.Replaced && wrong.Text == "привет " && WaitForLayout(SpecWords.Russian),
          $"{wrong}, {Compare(wrong.Text, "привет ")}");
    }

    private void CheckTypoInNotepad() {
      if (OpenNotepad() is not { } notepad) {
        Expect("Notepad", false, "Notepad did not open the test file");
        return;
      }

      Apply(_typosOn);
      Attempt typo = TypePhrase(notepad, _typo, Input.Space, expectReplacement: true);
      ExpectTyped("Notepad: Space corrects the typo", typo, replaced: true, _fixed + " ");
    }

    private void CheckTypoUndo() {
      Point box = First().Ordinary;
      Apply(_typosOn);
      ExpectTypoUndone("Ctrl+Z", box, _typo, () => Input.Control('z'));
      ExpectTypoUndone("a double tap of Shift", box, "the wprld", DoubleTapShift);
    }

    private void ExpectTypoUndone(string gesture, Point box, string typed, Action undo) {
      Attempt corrected = TypePhrase(box, typed, Input.Space, expectReplacement: true);
      EventLog.Position mark = _log.Mark();
      undo();
      EventLog.WaitFor(() => _log.UndosSince(mark) > 0, _replaceWait);
      Thread.Sleep(_quiet);
      string? text = FocusedText();
      bool stayed = CurrentLayout() == SpecWords.EnglishUs;
      string detail = $"{corrected}, Undos {_log.UndosSince(mark)}, English (US) kept {stayed}, "
          + Compare(text, typed + " ");
      bool undone = corrected.Replaced && text == typed + " " && _log.UndosSince(mark) == 1;
      Expect(
          $"{gesture} right after restores the typed text and switches no Layout",
          undone && stayed,
          detail);
      string again = $"after {gesture} the same typo stays";
      if (!undone) {
        Expect(again, false, "no Undo came before");
        return;
      }

      Attempt second = TypePhrase(box, typed, Input.Space, expectReplacement: false);
      ExpectTyped(again, second, replaced: false, typed + " ");
    }

    // Types the phrase and the key in the emptied box in English (US). It waits after "the ",
    // so that no letter comes while the Space is held back. An unconfirmed key in either Word
    // counts, because the typo is corrected only after a Word that Navpaky knows.
    private Attempt TypePhrase(Point box, string phrase, Action key, bool expectReplacement) {
      return Attempt.UntilConfirmed(() => {
        bool landed = SwitchIn(box, SpecWords.EnglishUs);
        EmptyBox();
        Start start = StartTyping(landed);
        int last = phrase.LastIndexOf(' ') + 1;
        Input.Type(phrase[..last]);
        Thread.Sleep(_quiet);
        start = start with { Mark = _log.Mark() };
        Input.Type(phrase[last..]);
        key();
        if (expectReplacement) {
          EventLog.WaitFor(() => _log.ReplacementsSince(start.Mark).Count > 0, _replaceWait);
        }

        Thread.Sleep(_quiet);
        return Read(start, expectReplacement);
      });
    }

    private void ExpectTyped(string name, Attempt attempt, bool replaced, string text) {
      bool stayed = CurrentLayout() == SpecWords.EnglishUs;
      bool ended = attempt.SeenTriggers > 0 && !attempt.Dropped;
      Expect(
          name,
          ended && attempt.Replaced == replaced && attempt.Text == text && stayed,
          $"{attempt}, English (US) kept {stayed}, {Compare(attempt.Text, text)}");
    }
  }
}
