using System.Drawing;
using System.Globalization;
using Navpaky.Core.Languages;

namespace Navpaky.DesktopChecks {
  // The checks of changes add-typing-languages and add-more-typing-languages: each new Language
  // against the Layout its by-hand item names, one loaded at a time.
  internal sealed partial class Checks {
    private Point? _notepadBox;
    private Point? _typingBox;

    // Written on the worker thread, read by the checks.
    private int _learnedWords;

    public int RunTypingLanguages() {
      _worker.WordListsChanged +=
          lists => Volatile.Write(ref _learnedWords, lists.Learned.Count);
      UnloadLayoutsOfStoppedRun();
      Begin(minutes: 4);
      if (!CanPlay() || !CanLoadLayouts()) {
        return End();
      }

      Point box = First().Ordinary;
      foreach ((LayoutId layout, LayoutId beside) in TypingLanguages.All) {
        string name = layout.LanguageCode + " "
            + layout.Value.ToString("X8", CultureInfo.InvariantCulture);
        Step($"Each new Language, {name}", () => CheckLanguage(box, name, layout, beside));
      }

      Step("Rare word learned", () => CheckRareWord(box));
      Step("Layouts unloaded", () => UseLayouts());
      return End();
    }

    private void CheckLanguage(Point box, string name, LayoutId layout, LayoutId beside) {
      UseLayouts(layout);
      ExpectLanguage($"{name}, test window", box, layout, beside);
      if (layout == TypingLanguages.Hebrew) {
        ExpectWithLoaded(
            "Right-to-left text, test window: at the start and the end of a line with an "
                + "English Word",
            box,
            Scenarios.HebrewAroundEnglish);
        ExpectWithLoaded(
            "Right-to-left text, test window: in the middle of a line, then Ctrl+Z",
            box,
            Scenarios.HebrewBetweenEnglish);
        ExpectWithLoaded(
            "Right-to-left text, test window: \"Fix the previous word\" over three Words",
            box,
            Scenarios.HebrewGoingBack);
      }

      if (layout == TypingLanguages.Armenian) {
        ExpectWithLoaded(
            "Letters on the number row, Armenian: a Word that begins with one, then Ctrl+Z",
            box,
            Scenarios.ArmenianOnNumberRow);
        ExpectWithLoaded(
            "Letters on the number row, Armenian: numbers in English (US) stay",
            box,
            Scenarios.NumbersInEnglish);
      }

      // Right to left, and with dead keys: the two kinds most likely to differ between apps.
      if (layout == TypingLanguages.Hebrew || layout == TypingLanguages.Greek) {
        CheckOtherApps(name, layout, beside);
      }
    }

    private void CheckOtherApps(string name, LayoutId layout, LayoutId beside) {
      _notepadBox ??= OpenNotepad()
          ?? throw new RecoveryException("Notepad did not open the test file");
      ExpectLanguage($"{name}, Notepad", _notepadBox.Value, layout, beside);
      _typingBox ??= OpenTypingPage()
          ?? throw new RecoveryException("no browser showed the page's box");
      ExpectLanguage($"{name}, browser", _typingBox.Value, layout, beside);
    }

    private void ExpectLanguage(string where, Point box, LayoutId layout, LayoutId beside) {
      ExpectWithLoaded(
          $"Each new Language, {where}: corrected both ways, the Layout switches, Ctrl+Z puts "
              + "the Word back",
          box,
          finder => Scenarios.BothWays(finder, layout, beside));
    }

    private void CheckRareWord(Point box) {
      LayoutId ukrainian = TypingLanguages.UkrainianAmong(_own);
      UseLayouts(TypingLanguages.Belarusian, ukrainian);
      ExpectInTime(
          "Rare word learned: left as typed, corrected by the Hotkey, then at once; Ctrl+Z "
              + "forgets it",
          () => LearnRareWord(box, ukrainian));
    }

    private LineTry LearnRareWord(Point box, LayoutId ukrainian) {
      int before = Volatile.Read(ref _learnedWords);
      Scenario scenario = Scenarios.RareWord(Finder(), ukrainian);
      Scenario untilLearned = scenario with {
        Changes = scenario.Changes - 1,
        Moves = [.. scenario.Moves.SkipLast(1)],
      };
      _boxesWithLoaded.Add(box);
      (Outcome outcome, Rehearsal rehearsal) =
          Play(box, untilLearned, () => ScanInput.Hotkey());
      if (outcome.Late) {
        return LineTry.LateIn(outcome);
      }

      int learned = Volatile.Read(ref _learnedWords);
      PlayedMove undo = PlayMove(
          Move.Undo, rehearsal, () => ScanInput.Hotkey(), correctsWhileTyping: true);
      int after = Volatile.Read(ref _learnedWords);
      string detail = $"{outcome}; Undo: {undo.Detail}; Learned Words before {before}, "
          + $"then {learned}, after the Undo {after}";
      bool taught = outcome.Passed && learned == before + 1;
      return new LineTry(
          taught && undo.Passed && after == before,
          taught && undo.Late && after == learned,
          detail);
    }
  }
}
