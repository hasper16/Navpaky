using Navpaky.Core;
using Navpaky.Win32.Replacement;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using Xunit;
using static Navpaky.Win32.Tests.Replacement.VerifiedReplacementTests;

namespace Navpaky.Win32.Tests.Replacement {
  // Design D3: how a ReplaceText reaches the application.
  public sealed class TextReplacerTests {
    private const string _editor = @"C:\Apps\Editor.exe";
    private readonly List<INPUT[]> _sent = [];

    [Fact]
    public void VerifiedMatchTypesOnlyTheReplacement() {
      TextReplacer replacer = Replacer(new FakeControl("ghbdtn"), verify: true);

      ReplacementResult result = replacer.Replace(new ReplaceText("ghbdtn", "привет"), _editor);

      Assert.Equal(ReplacementResult.Verified, result);
      Assert.Equal(12, Assert.Single(_sent).Length);
    }

    [Fact]
    public void VerifiedReplacementOffRetypesWithoutReading() {
      var control = new FakeControl("ghbdtn");
      TextReplacer replacer = Replacer(control, verify: false);

      ReplacementResult result = replacer.Replace(new ReplaceText("ghbdtn", "привет"), _editor);

      Assert.Equal(ReplacementResult.Retyped, result);
      Assert.Equal(0, control.AskedLength);
      Assert.Equal(24, Assert.Single(_sent).Length);
    }

    [Fact]
    public void MismatchSendsNothing() {
      TextReplacer replacer = Replacer(new FakeControl("dtnxyz"), verify: true);

      ReplacementResult result = replacer.Replace(new ReplaceText("ghbdtn", "привет"), _editor);

      Assert.Equal(ReplacementResult.Mismatch, result);
      Assert.Empty(_sent);
    }

    [Fact]
    public void AppThatRanOutOfTimeTwiceIsRetypedWithoutReading() {
      var control = new FakeControl(null) { TimedOut = true };
      TextReplacer replacer = Replacer(control, verify: true);
      replacer.Replace(new ReplaceText("ghbdtn", "привет"), _editor);
      replacer.Replace(new ReplaceText("ghbdtn", "привет"), _editor);
      control.AskedLength = 0;

      replacer.Replace(new ReplaceText("ghbdtn", "привет"), _editor);

      Assert.Equal(0, control.AskedLength);
    }

    [Fact]
    public void SelectionThatTimedOutIsCollapsedThroughTheAppAndNothingSent() {
      var control = new FakeControl("ghbdtn") {
        CanSelect = false,
        TimedOut = true,
        SelectionPending = true,
      };
      TextReplacer replacer = Replacer(control, verify: true);

      ReplacementResult result = replacer.Replace(new ReplaceText("ghbdtn", "привет"), _editor);

      // The app handles this request after the pending selection, in the control that was
      // read, whatever has focus now.
      Assert.Equal(ReplacementResult.TimedOut, result);
      Assert.Equal(Deselection.Always, control.Deselected);
      Assert.Empty(_sent);
    }

    [Fact]
    public void HoldThatTurnedStaleAfterSelectingTypesNothing() {
      TextReplacer replacer = Replacer(new FakeControl("ghbdtn"), verify: true);
      int checks = 0;

      ReplacementResult result = replacer.Replace(
          new ReplaceText("ghbdtn", "привет"),
          _editor,
          () => ++checks == 1 ? null : ReplacementResult.TooLate);

      // The Word was already selected, so the selection is collapsed back to the caret.
      Assert.Equal(ReplacementResult.TooLate, result);
      Assert.Equal(
          [VIRTUAL_KEY.VK_RIGHT, VIRTUAL_KEY.VK_RIGHT],
          Assert.Single(_sent).Select(input => input.Anonymous.ki.wVk));
    }

    [Fact]
    public void HoldThatTurnedStaleBeforeSelectingSendsNothing() {
      var control = new FakeControl("ghbdtn");
      TextReplacer replacer = Replacer(control, verify: true);

      ReplacementResult result = replacer.Replace(
          new ReplaceText("ghbdtn", "привет"), _editor, () => ReplacementResult.TooLate);

      Assert.Equal(ReplacementResult.TooLate, result);
      Assert.False(control.Selected);
      Assert.Empty(_sent);
    }

    [Fact]
    public void ClickBeforeSelectingSelectsNothing() {
      var control = new FakeControl("ghbdtn");
      TextReplacer replacer = Replacer(control, verify: true);

      ReplacementResult result = replacer.Replace(
          new ReplaceText("ghbdtn", "привет"), _editor, () => ReplacementResult.Interrupted);

      Assert.Equal(ReplacementResult.Interrupted, result);
      Assert.False(control.Selected);
      Assert.Empty(_sent);
    }

    [Fact]
    public void FocusThatMovedAfterSelectingIsCleanedUpInTheReadControl() {
      // Right would land in the newly focused control, so the read control's selection is
      // collapsed through UI Automation instead.
      var control = new FakeControl("ghbdtn");
      TextReplacer replacer = Replacer(control, verify: true);
      int checks = 0;

      ReplacementResult result = replacer.Replace(
          new ReplaceText("ghbdtn", "привет"),
          _editor,
          () => ++checks == 1 ? null : ReplacementResult.FocusMoved);

      Assert.Equal(ReplacementResult.FocusMoved, result);
      Assert.Equal(Deselection.IfStillSelected, control.Deselected);
      Assert.Empty(_sent);
    }

    [Fact]
    public void ClickAfterSelectingCollapsesOnlyASelectionThatIsStillTheWord() {
      // A selection that landed after the click would let the held Space replace the Word; a
      // caret the click placed elsewhere is left where it is.
      var control = new FakeControl("ghbdtn");
      TextReplacer replacer = Replacer(control, verify: true);
      int checks = 0;

      ReplacementResult result = replacer.Replace(
          new ReplaceText("ghbdtn", "привет"),
          _editor,
          () => ++checks == 1 ? null : ReplacementResult.Interrupted);

      Assert.Equal(ReplacementResult.Interrupted, result);
      Assert.Equal(Deselection.IfStillSelected, control.Deselected);
      Assert.Empty(_sent);
    }

    [Fact]
    public void FocusMovedInsideTheWindowDuringTheCheckSendsNothing() {
      TextReplacer replacer = Replacer(new FakeControl("ghbdtn") { FocusMoved = true }, true);

      ReplacementResult result = replacer.Replace(new ReplaceText("ghbdtn", "привет"), _editor);

      Assert.Equal(ReplacementResult.FocusMoved, result);
      Assert.Empty(_sent);
    }

    [Fact]
    public void SelectionThatLandedLateStillTypesAndCountsTowardsSlow() {
      var control = new FakeControl("ghbdtn") { TimedOut = true };
      TextReplacer replacer = Replacer(control, verify: true);

      ReplacementResult first = replacer.Replace(new ReplaceText("ghbdtn", "привет"), _editor);
      replacer.Replace(new ReplaceText("ghbdtn", "привет"), _editor);
      control.AskedLength = 0;
      replacer.Replace(new ReplaceText("ghbdtn", "привет"), _editor);

      Assert.Equal(ReplacementResult.Verified, first);
      Assert.Equal(0, control.AskedLength);
    }

    [Fact]
    public void RefusedInputAfterSelectingCollapsesTheSelection() {
      var control = new FakeControl("ghbdtn");
      var replacer = new TextReplacer(control, true, () => [], _ => false);

      ReplacementResult result = replacer.Replace(new ReplaceText("ghbdtn", "привет"), _editor);

      Assert.Equal(ReplacementResult.Blocked, result);
      Assert.Equal(Deselection.IfStillSelected, control.Deselected);
    }

    [Fact]
    public void UnprovenTargetIsLeftUntouched() {
      // Nothing is erased where typing the Rendering is not proven to arrive.
      var control = new FakeControl("ghbdtn");
      var replacer = new TextReplacer(
          control, true, () => [], Send, () => TextTarget.Unsupported);

      ReplacementResult result = replacer.Replace(new ReplaceText("ghbdtn", "привет"), _editor);

      Assert.Equal(ReplacementResult.Unsupported, result);
      Assert.Equal(0, control.AskedLength);
      Assert.Empty(_sent);
    }

    [Fact]
    public void ConsoleIsCheckedThenRetypedNeverSelected() {
      // A console's UI Automation selection is the terminal's own, which typing ignores.
      var control = new FakeControl("ghbdtn");
      var replacer = new TextReplacer(control, true, () => [], Send, () => TextTarget.Console);

      ReplacementResult result = replacer.Replace(new ReplaceText("ghbdtn", "привет"), _editor);

      Assert.Equal(ReplacementResult.Retyped, result);
      Assert.Equal(6, control.AskedLength);
      Assert.False(control.Selected);
      Assert.Equal(24, Assert.Single(_sent).Length);
    }

    [Fact]
    public void MismatchLeavesATraceOfHowTheReadDiffered() {
      TextReplacer replacer = Replacer(new FakeControl("ghbxyz"), verify: true);

      replacer.Replace(new ReplaceText("ghbdtn", "привет"), _editor);

      Assert.Equal(6, replacer.DescribeMismatch()?.ExpectedLength);
      Assert.Equal(3, replacer.DescribeMismatch()?.SameStart);
    }

    [Fact]
    public void ReplacementThatMatchedLeavesNoMismatchTrace() {
      TextReplacer replacer = Replacer(new FakeControl("ghbdtn"), verify: true);

      replacer.Replace(new ReplaceText("ghbdtn", "привет"), _editor);

      Assert.Null(replacer.DescribeMismatch());
    }

    [Fact]
    public void AppWhoseReadsAreUnrelatedTwiceIsRetypedWithoutReading() {
      var control = new FakeControl("abcdef") { Context = "qwe abcdef" };
      TextReplacer replacer = Replacer(control, verify: true);

      ReplacementResult first = replacer.Replace(new ReplaceText("ghbdtn", "привет"), _editor);
      ReplacementResult second = replacer.Replace(new ReplaceText("ghbdtn", "привет"), _editor);
      control.AskedLength = 0;
      ReplacementResult third = replacer.Replace(new ReplaceText("ghbdtn", "привет"), _editor);

      Assert.Equal(
          (ReplacementResult.Mismatch, ReplacementResult.Mismatch, ReplacementResult.Retyped),
          (first, second, third));
      Assert.Equal(0, control.AskedLength);
    }

    // Design D6 of fix-earlier-words-by-hotkey: a Word with text after it changes only after a
    // matching read.
    [Fact]
    public void TextThatMustMatchIsReadEvenWithTheCheckOff() {
      var control = new FakeControl("ghbdtn vbh");
      TextReplacer replacer = Replacer(control, verify: false);

      ReplacementResult result = replacer.Replace(
          new ReplaceText("ghbdtn vbh", "привет vbh", MustMatch: true), _editor);

      Assert.Equal(ReplacementResult.Verified, result);
      Assert.True(control.Selected);
    }

    [Fact]
    public void TextThatMustMatchIsLeftWhereTheControlShowsNone() {
      TextReplacer replacer = Replacer(new FakeControl(null), verify: true);

      ReplacementResult result = replacer.Replace(
          new ReplaceText("ghbdtn vbh", "привет vbh", MustMatch: true), _editor);

      Assert.Equal(ReplacementResult.Unread, result);
      Assert.Empty(_sent);
    }

    [Fact]
    public void TextThatMustMatchIsReadInAnAppFoundUnreadable() {
      var control = new FakeControl("abcdef") { Context = "qwe abcdef" };
      TextReplacer replacer = Replacer(control, verify: true);
      replacer.Replace(new ReplaceText("ghbdtn", "привет"), _editor);
      replacer.Replace(new ReplaceText("ghbdtn", "привет"), _editor);

      ReplacementResult result = replacer.Replace(
          new ReplaceText("ghbdtn", "привет", MustMatch: true), _editor);

      Assert.Equal(ReplacementResult.Mismatch, result);
      Assert.Empty(_sent);
    }

    [Theory]
    [InlineData("abcdef", false)]
    [InlineData(null, true)]
    public void TextThatMustMatchNeverTurnsTheCheckOff(string? shown, bool timedOut) {
      var control = new FakeControl(shown) { Context = "qwe abcdef", TimedOut = timedOut };
      TextReplacer replacer = Replacer(control, verify: true);
      var stretch = new ReplaceText("ghbdtn", "привет", MustMatch: true);
      replacer.Replace(stretch, _editor);
      replacer.Replace(stretch, _editor);
      control.AskedLength = 0;

      replacer.Replace(new ReplaceText("ghbdtn", "привет"), _editor);

      Assert.Equal(6, control.AskedLength);
    }

    [Fact]
    public void AutocompleteNeverMarksTheAppUnreadable() {
      var control = new FakeControl("dtnxyz") { Context = "w ghbdtnxyz" };
      TextReplacer replacer = Replacer(control, verify: true);

      replacer.Replace(new ReplaceText("ghbdtn", "привет"), _editor);
      replacer.Replace(new ReplaceText("ghbdtn", "привет"), _editor);
      ReplacementResult third = replacer.Replace(new ReplaceText("ghbdtn", "привет"), _editor);

      Assert.Equal(ReplacementResult.Mismatch, third);
      Assert.Empty(_sent);
    }

    [Fact]
    public void FailedContextReadNeverMarksTheAppUnreadable() {
      // Without the wider read Navpaky cannot tell an edited Word from unrelated text.
      var control = new FakeControl("dtnxyz") { ContextUnavailable = true };
      TextReplacer replacer = Replacer(control, verify: true);

      replacer.Replace(new ReplaceText("ghbdtn", "привет"), _editor);
      replacer.Replace(new ReplaceText("ghbdtn", "привет"), _editor);
      ReplacementResult third = replacer.Replace(new ReplaceText("ghbdtn", "привет"), _editor);

      Assert.Equal(ReplacementResult.Mismatch, third);
      Assert.Empty(_sent);
    }

    [Fact]
    public void LongAutocompleteThatFillsTheContextWindowNeverMarksTheAppUnreadable() {
      var control = new FakeControl("xxxxxx") { Context = "ghbdtn" + new string('x', 40) };
      TextReplacer replacer = Replacer(control, verify: true);

      replacer.Replace(new ReplaceText("ghbdtn", "привет"), _editor);
      replacer.Replace(new ReplaceText("ghbdtn", "привет"), _editor);
      ReplacementResult third = replacer.Replace(new ReplaceText("ghbdtn", "привет"), _editor);

      Assert.Equal(ReplacementResult.Mismatch, third);
      Assert.Empty(_sent);
    }

    [Fact]
    public void MismatchIsDescribedOnlyWhenAskedSoTypingIsNotDelayed() {
      var control = new FakeControl("ghbxyz");
      TextReplacer replacer = Replacer(control, verify: true);

      replacer.Replace(new ReplaceText("ghbdtn", "привет"), _editor);

      Assert.Equal(0, control.Describes);
      Assert.NotNull(replacer.DescribeMismatch());
      Assert.Equal(1, control.Describes);
    }

    [Fact]
    public void InputThatWindowsRefusesIsReportedAsBlocked() {
      var replacer = new TextReplacer(new FakeControl("ghbdtn"), true, () => [], _ => false);

      ReplacementResult result = replacer.Replace(new ReplaceText("ghbdtn", "привет"), _editor);

      Assert.Equal(ReplacementResult.Blocked, result);
    }

    [Fact]
    public void SelectionIsTypedOverWithoutErasing() {
      TextReplacer replacer =
          Replacer(new FakeControl(null) { Selection = "ghbdtn vbh" }, verify: true);

      ReplacementResult result =
          replacer.TypeOver(new TypeOverSelection("ghbdtn vbh", "привет мир"), () => null);

      Assert.Equal(ReplacementResult.Verified, result);
      Assert.Equal(20, _sent.Sum(inputs => inputs.Length));
    }

    [Fact]
    public void SelectionInAControlFocusLeftIsLeftAlone() {
      TextReplacer replacer = Replacer(new FakeControl(null) { FocusMoved = true }, verify: true);

      ReplacementResult result =
          replacer.TypeOver(new TypeOverSelection("vbh", "мир"), () => null);

      Assert.Equal(ReplacementResult.FocusMoved, result);
      Assert.Empty(_sent);
    }

    [Fact]
    public void SelectionChangedInsideTheControlIsLeftAlone() {
      var control = new FakeControl(null) { Selection = "vb" };
      TextReplacer replacer = Replacer(control, verify: true);

      ReplacementResult result =
          replacer.TypeOver(new TypeOverSelection("vbh", "мир"), () => null);

      Assert.Equal(ReplacementResult.Mismatch, result);
      Assert.Empty(_sent);
    }

    [Fact]
    public void StaleSelectionIsLeftAlone() {
      TextReplacer replacer = Replacer(new FakeControl(null) { Selection = "vbh" }, verify: true);

      ReplacementResult result = replacer.TypeOver(
          new TypeOverSelection("vbh", "мир"), () => ReplacementResult.Interrupted);

      Assert.Equal(ReplacementResult.Interrupted, result);
      Assert.Empty(_sent);
    }

    [Fact]
    public void RefusedTypingOverIsReportedAsBlocked() {
      var control = new FakeControl(null) { Selection = "vbh" };
      var replacer = new TextReplacer(control, true, () => [], _ => false);

      ReplacementResult result =
          replacer.TypeOver(new TypeOverSelection("vbh", "мир"), () => null);

      Assert.Equal(ReplacementResult.Blocked, result);
    }

    [Fact]
    public void TextWithASpaceIsTypedInPartsWithAPauseBetween() {
      // Design D4 of add-manual-correction: Notepad garbles what follows a space in one burst.
      var pauses = new List<TimeSpan>();
      var control = new FakeControl(null) { Selection = "ghbdtn vbh" };
      var replacer =
          new TextReplacer(control, true, () => [], Send, () => TextTarget.Editable, pauses.Add);

      ReplacementResult result =
          replacer.TypeOver(new TypeOverSelection("ghbdtn vbh", "привет мир"), () => null);

      Assert.Equal(ReplacementResult.Verified, result);
      Assert.Equal(2, _sent.Count);
      Assert.Equal([TextReplacer.PauseAfterSpace], pauses);
    }

    [Fact]
    public void RunOfWordsIsRetypedInParts() {
      var control = new FakeControl("ghbdtn vbh");
      var replacer =
          new TextReplacer(control, false, () => [], Send, () => TextTarget.Editable, _ => { });

      replacer.Replace(new ReplaceText("ghbdtn vbh", "привет мир"), _editor);

      Assert.Equal(2, _sent.Count);
    }

    [Fact]
    public void HeldModifiersArePressedAgainWhenALaterPartIsRefused() {
      int calls = 0;
      var control = new FakeControl(null) { Selection = "ghbdtn vbh" };
      var replacer = new TextReplacer(
          control,
          true,
          () => [VIRTUAL_KEY.VK_LSHIFT],
          inputs => {
            _sent.Add(inputs);
            return ++calls != 2;
          },
          () => TextTarget.Editable,
          _ => { });

      ReplacementResult result =
          replacer.TypeOver(new TypeOverSelection("ghbdtn vbh", "привет мир"), () => null);

      Assert.Equal(ReplacementResult.Blocked, result);
      Assert.Equal(3, _sent.Count);
      Assert.Contains(_sent[^1], input => IsPress(input, VIRTUAL_KEY.VK_LSHIFT));
    }

    [Fact]
    public void FocusMovedBetweenPartsStopsTypingAndSaysItWasCut() {
      var control = new FakeControl(null) { Selection = "ghbdtn vbh" };
      var replacer = new TextReplacer(
          control, true, () => [VIRTUAL_KEY.VK_LSHIFT], Send, () => TextTarget.Editable, _ => { });

      ReplacementResult result = replacer.TypeOver(
          new TypeOverSelection("ghbdtn vbh", "привет мир"),
          () => null,
          betweenParts: () => ReplacementResult.FocusMoved);

      Assert.Equal(ReplacementResult.Cut, result);
      Assert.Equal(2, _sent.Count);
      Assert.Contains(_sent[^1], input => IsPress(input, VIRTUAL_KEY.VK_LSHIFT));
      Assert.DoesNotContain(_sent[^1], input => input.Anonymous.ki.wScan == 'м');
    }

    // Design D1 of fix-typing-into-notepad: Notepad loses letters that arrive in one burst.
    [Fact]
    public void SelectionInNotepadIsTypedLetterByLetter() {
      var pauses = new List<TimeSpan>();
      var control = new FakeControl(null) { Selection = "yt vb" };
      TextReplacer replacer = InNotepad(control, pauses.Add);

      ReplacementResult result =
          replacer.TypeOver(new TypeOverSelection("yt vb", "не ми"), () => null);

      Assert.Equal(ReplacementResult.Verified, result);
      Assert.Equal([2, 2, 2, 2, 2], _sent.Select(inputs => inputs.Length));
      TimeSpan letter = TextReplacer.PauseAfterLetter;
      Assert.Equal(
          [letter, letter, letter, TextReplacer.PauseAfterSpace, letter, letter], pauses);
    }

    // The Undo of an Auto Correction is a Word and its Space.
    [Fact]
    public void WordWithItsSpaceInNotepadIsCheckedAndTypedLetterByLetter() {
      var control = new FakeControl("не ");
      TextReplacer replacer = InNotepad(control, _ => { });

      ReplacementResult result = replacer.Replace(new ReplaceText("не ", "yt "), _editor);

      Assert.Equal(ReplacementResult.Verified, result);
      Assert.True(control.Selected);
      Assert.Equal(3, _sent.Count);
    }

    [Theory]
    [InlineData("не", "yt")]
    [InlineData("не\t", "yt\t")]
    public void WordWithoutASpaceInNotepadIsTypedLetterByLetter(string expected, string typed) {
      var pauses = new List<TimeSpan>();
      TextReplacer replacer = InNotepad(new FakeControl(expected), pauses.Add);

      replacer.Replace(new ReplaceText(expected, typed), _editor);

      Assert.Equal(typed.Length, _sent.Count);
      Assert.Equal(Enumerable.Repeat(TextReplacer.PauseAfterLetter, typed.Length), pauses);
    }

    [Fact]
    public void ClickBetweenTwoLettersStopsTypingInNotepad() {
      var control = new FakeControl(null) { Selection = "ghbdtn vbh" };
      TextReplacer replacer = InNotepad(control, _ => { }, VIRTUAL_KEY.VK_LSHIFT);

      ReplacementResult result = replacer.TypeOver(
          new TypeOverSelection("ghbdtn vbh", "привет мир"),
          () => null,
          betweenParts: () => _sent.Count == 2 ? ReplacementResult.Interrupted : null);

      Assert.Equal(ReplacementResult.Cut, result);
      Assert.Equal(3, _sent.Count);
      Assert.True(IsPress(Assert.Single(_sent[^1]), VIRTUAL_KEY.VK_LSHIFT));
    }

    // Asking for the focus can take 50 ms, so only a new Word is worth it.
    [Fact]
    public void FocusIsAskedOncePerPartInNotepad() {
      var control = new FakeControl(null) { Selection = "ghbdtn vbh" };
      TextReplacer replacer = InNotepad(control, _ => control.FocusMoved = true);

      ReplacementResult result =
          replacer.TypeOver(new TypeOverSelection("ghbdtn vbh", "привет мир"), () => null);

      Assert.Equal(ReplacementResult.Cut, result);
      Assert.Equal("привет ".Length, _sent.Count);
    }

    // The Layout Switch and the user's own modifiers must not overtake the last letter.
    [Fact]
    public void HeldModifiersComeBackAfterTheLastWaitInNotepad() {
      int sentAtLastPause = 0;
      var control = new FakeControl(null) { Selection = "yt vb" };
      TextReplacer replacer =
          InNotepad(control, _ => sentAtLastPause = _sent.Count, VIRTUAL_KEY.VK_LSHIFT);

      replacer.TypeOver(new TypeOverSelection("yt vb", "не ми"), () => null);

      Assert.Equal(5, sentAtLastPause);
      Assert.Equal(6, _sent.Count);
      Assert.True(IsPress(Assert.Single(_sent[^1]), VIRTUAL_KEY.VK_LSHIFT));
    }

    // A provider that widens the range is cut to a prefix, whose end need not be the caret.
    [Fact]
    public void TextThatMustMatchIsLeftWhenTheReadIsLonger() {
      TextReplacer replacer = Replacer(new FakeControl(" ghbdtn vbh"), verify: true);
      var replace = new ReplaceText("ghbdtn vbh", "привет vbh");
      Assert.Equal(ReplacementResult.Retyped, replacer.Replace(replace, _editor));
      _sent.Clear();

      ReplacementResult result = replacer.Replace(replace with { MustMatch = true }, _editor);

      Assert.Equal(ReplacementResult.Unread, result);
      Assert.Empty(_sent);
    }

    [Fact]
    public void ForgottenTextsCannotBeDescribed() {
      var control = new FakeControl("dtnxyz");
      TextReplacer replacer = Replacer(control, verify: true);
      replacer.Replace(new ReplaceText("ghbdtn", "привет"), _editor);

      replacer.ForgetTexts();

      Assert.Null(replacer.DescribeMismatch());
      Assert.True(control.TextForgotten);
    }

    // Going back types the text after the Word again; whatever then gets the focus or the caret
    // must not receive the rest of it.
    [Theory]
    [InlineData("click")]
    [InlineData("another window")]
    [InlineData("another control")]
    public void InterruptedStepBackTypesNothingMore(string cause) {
      var control = new FakeControl("ghbdtn yt vbh");
      ReplacementResult? moved = null;
      Action<TimeSpan> interrupt = _ => {
        moved = cause switch {
          "click" => ReplacementResult.Interrupted,
          "another window" => ReplacementResult.FocusMoved,
          _ => null,
        };
        control.FocusMoved = cause == "another control";
      };
      var replacer = new TextReplacer(
          control, true, () => [], Send, () => TextTarget.Editable, interrupt);

      ReplacementResult result = replacer.Replace(
          new ReplaceText("ghbdtn yt vbh", "привет yt vbh", MustMatch: true),
          _editor,
          () => null,
          () => moved);

      Assert.Equal(ReplacementResult.Cut, result);
      Assert.Equal(2 * "привет ".Length, Assert.Single(_sent).Length);
    }

    private static bool IsPress(INPUT input, VIRTUAL_KEY key) {
      return input.Anonymous.ki.wVk == key
          && (input.Anonymous.ki.dwFlags & KEYBD_EVENT_FLAGS.KEYEVENTF_KEYUP) == 0;
    }

    private bool Send(INPUT[] inputs) {
      _sent.Add(inputs);
      return true;
    }

    private TextReplacer InNotepad(
        ITextBeforeCaret control, Action<TimeSpan> pause, params VIRTUAL_KEY[] held) {
      return new TextReplacer(control, true, () => held, Send, () => TextTarget.Notepad, pause);
    }

    private TextReplacer Replacer(ITextBeforeCaret control, bool verify) {
      return new TextReplacer(control, verify, () => [], inputs => {
        _sent.Add(inputs);
        return true;
      });
    }
  }
}
