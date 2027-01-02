using Navpaky.Core;
using Navpaky.Core.Detection;
using Navpaky.Core.Languages;
using Navpaky.Core.Words;
using Xunit;

namespace Navpaky.DesktopChecks.Tests {
  // The dry run of the desktop sets: every scenario through the engine, on the recorded Key Maps.
  public sealed class ScenariosTests {
    public static TheoryData<uint, uint> Pairs { get; } =
        new(TypingLanguages.All.Select(pair => (pair.Layout.Value, pair.Beside.Value)));

    public static TheoryData<string> GuideTexts { get; } = new(Scenarios.GuideTexts);

    [Theory]
    [MemberData(nameof(Pairs))]
    public void EachLanguageIsCorrectedBothWaysAndUndone(uint klid, uint beside) {
      Run(finder => Scenarios.BothWays(finder, new(klid), new(beside)), new LayoutId(klid));
    }

    [Theory]
    [MemberData(nameof(GuideTexts))]
    public void TheGuideTextsGoBackWordByWord(string typed) {
      Run(finder => Scenarios.GoingBack(finder, typed));
    }

    [Fact]
    public void ThreeDoubleTapsOfShiftReachTheFirstWord() {
      Rehearsal run = Run(Scenarios.GoingBackWithShift);

      Assert.Equal("привет не мир", run.Text);
    }

    [Fact]
    public void TenWordsAreReachedFromTheLastToTheFirst() {
      Rehearsal run = Run(Scenarios.TenWordsButTheFirst);

      Assert.StartsWith("ghbdtn ", run.Text, StringComparison.Ordinal);
      Assert.StartsWith("привет ", run.Hotkey().Text, StringComparison.Ordinal);
    }

    [Fact]
    public void TheOtherEarlierWordScenariosChangeWhatTheySay() {
      Run(Scenarios.UndoOfOneStep);
      Run(Scenarios.HotkeyAfterCorrection);
    }

    [Fact]
    public void HebrewStandsAtTheStartInTheMiddleAndAtTheEnd() {
      Run(Scenarios.HebrewAroundEnglish, TypingLanguages.Hebrew);
      Run(Scenarios.HebrewBetweenEnglish, TypingLanguages.Hebrew);
      Run(Scenarios.HebrewGoingBack, TypingLanguages.Hebrew);
    }

    [Fact]
    public void ArmenianLettersAndEnglishNumbersShareTheNumberRow() {
      Run(Scenarios.ArmenianOnNumberRow, TypingLanguages.Armenian);
      Rehearsal run = Run(Scenarios.NumbersInEnglish, TypingLanguages.Armenian);

      Assert.Contains("12:30 ", run.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void PolishAltGrWordsFollowACorrection() {
      Run(Scenarios.PolishAltGr, TypingLanguages.Polish);
    }

    [Fact]
    public void TheHotkeyGoesFromRussianToPolish() {
      Rehearsal run = Run(Scenarios.PolishByHotkey, TypingLanguages.Polish);

      Assert.Equal(TypingLanguages.Polish, run.Layout);
    }

    // The lines about a waiting dead key need texts the engine leaves alone.
    [Theory]
    [InlineData("tal\u00B4", "tal", "a ", "tala ", 1)]
    [InlineData("\u00B4x", "\u00B4", " ", "\u00B4 ", 0)]
    public void TheEngineLeavesWhatBackspaceLeaves(
        string typed, string left, string after, string text, int evaluated) {
      var finder = new WordFinder(
          FixtureLayouts.Languages, FixtureLayouts.With(TypingLanguages.Spanish), []);
      IReadOnlyList<Keystroke> accented = finder.KeysOf(TypingLanguages.Spanish, "\u00E1");
      Rehearsal run = finder.Rehearse(TypingLanguages.Spanish, Scenarios.Correcting);
      foreach (char letter in typed) {
        run.Type(letter == '\u00B4'
            ? [accented[0]]
            : finder.KeysOf(TypingLanguages.Spanish, letter.ToString()));
      }

      run.Backspace(left);
      foreach (char letter in after) {
        run.Type(finder.KeysOf(TypingLanguages.Spanish, letter.ToString()));
      }

      Assert.Equal(text, run.Text);
      Assert.Equal(0, run.Replacements);
      Assert.Equal(evaluated, run.Evaluated);
    }

    [Fact]
    public void SpanishDeadKeysComeBackWhole() {
      Rehearsal run = Run(Scenarios.SpanishDeadKey, TypingLanguages.Spanish);

      Assert.Equal("talá", run.Text);
      Run(Scenarios.SpanishDeadKeySelected, TypingLanguages.Spanish);
    }

    [Fact]
    public void TheSpaceOfAnApostropheBelongsToTheWord() {
      Rehearsal run = Run(
          Scenarios.ApostropheThenSpace, TypingLanguages.UsInternational);

      Assert.Equal("dogs' ", run.Text);
    }

    [Fact]
    public void RussianMnemonicIsCorrectedBothWays() {
      Run(Scenarios.ToMnemonic, TypingLanguages.RussianMnemonic);
      Run(Scenarios.FromMnemonic, TypingLanguages.RussianMnemonic);
    }

    [Fact]
    public void ARareWordIsLearned() {
      LayoutId ukrainian = TypingLanguages.UkrainianAmong(
          [SpecWords.EnglishUs, FixtureLayouts.UkrainianEnhanced, SpecWords.Russian]);

      Run(finder => Scenarios.RareWord(finder, ukrainian), TypingLanguages.Belarusian);
    }

    // On a PC without one, both are loaded.
    [Fact]
    public void ARareWordIsLearnedWithTheLoadedUkrainianLayout() {
      var finder = new WordFinder(
          FixtureLayouts.Languages,
          FixtureLayouts.Of(
              SpecWords.EnglishUs,
              SpecWords.Russian,
              TypingLanguages.Belarusian,
              TypingLanguages.Ukrainian),
          []);

      Run(finder, Scenarios.RareWord(finder, TypingLanguages.Ukrainian));
    }

    // The line compared the code of the Layout's language in the wrong case once, and was skipped
    // on every PC.
    [Theory]
    [InlineData(0x00020422)]
    [InlineData(0x00000422)]
    public void TheUkrainianLayoutOfThePcIsFound(uint klid) {
      Assert.Equal(
          new LayoutId(klid),
          TypingLanguages.UkrainianAmong([SpecWords.EnglishUs, new(klid), SpecWords.Russian]));
    }

    [Fact]
    public void WithoutAUkrainianLayoutOneIsNamedToLoad() {
      Assert.Equal(new LayoutId(0x00000422), TypingLanguages.UkrainianAmong([SpecWords.Russian]));
    }

    // The sets compare this with what the worker evaluated.
    [Fact]
    public void WordsThatStayAreEvaluatedToo() {
      Rehearsal run = Run(Scenarios.NumbersInEnglish, TypingLanguages.Armenian);

      Assert.True(run.Evaluated >= 3);
    }

    // The worker keeps its Protected Words and Learned Words for a whole run, while every line is
    // compared with an engine that has none. So a line may not teach what a later one notices.
    [Fact]
    public void AnEarlierLineOfTheSetDoesNotChangeALaterOne() {
      AssertLinesAreIndependent(
          [],
          [
              .. Scenarios.GuideTexts.Select(AsGoingBack),
              Scenarios.UndoOfOneStep,
              .. Scenarios.GuideTexts.Select(AsGoingBack),
              WholeLongStepUndone,
              Scenarios.HotkeyAfterCorrection
          ]);
      AssertLinesAreIndependent(
          [TypingLanguages.Spanish],
          [Scenarios.SpanishDeadKey, Scenarios.SpanishDeadKeySelected]);
      AssertLinesAreIndependent(
          [TypingLanguages.RussianMnemonic], [Scenarios.ToMnemonic, Scenarios.FromMnemonic]);
      AssertLinesAreIndependent(
          [TypingLanguages.Hebrew],
          [
              finder => Scenarios.BothWays(finder, TypingLanguages.Hebrew, SpecWords.EnglishUs),
              Scenarios.HebrewAroundEnglish,
              Scenarios.HebrewBetweenEnglish,
              Scenarios.HebrewGoingBack
          ]);
    }

    // A late line is played again, with what the tries before it taught the worker.
    [Theory]
    [MemberData(nameof(Pairs))]
    public void EachLanguageHasWordsForThreeTries(uint klid, uint beside) {
      AssertThreeTries(
          [new(klid)], finder => Scenarios.BothWays(finder, new(klid), new(beside)));
    }

    [Fact]
    public void TheOtherLinesCanBePlayedThreeTimes() {
      AssertThreeTries([], Scenarios.UndoOfOneStep);

      // Its Undo is the last move: a late one is not applied, so it protects no Word.
      AssertThreeTries([], WholeLongStep);
      AssertThreeTries([], Scenarios.HotkeyAfterCorrection);
      AssertThreeTries([TypingLanguages.Hebrew], Scenarios.HebrewAroundEnglish);
      AssertThreeTries([TypingLanguages.Hebrew], Scenarios.HebrewBetweenEnglish);
      AssertThreeTries([TypingLanguages.Hebrew], Scenarios.HebrewGoingBack);
      AssertThreeTries([TypingLanguages.Armenian], Scenarios.ArmenianOnNumberRow);
      AssertThreeTries([TypingLanguages.Polish], Scenarios.PolishAltGr);
      AssertThreeTries([TypingLanguages.Polish], Scenarios.PolishByHotkey);
      AssertThreeTries([TypingLanguages.Spanish], Scenarios.SpanishDeadKey);
      AssertThreeTries([TypingLanguages.Spanish], Scenarios.SpanishDeadKeySelected);
      AssertThreeTries([TypingLanguages.RussianMnemonic], Scenarios.ToMnemonic);
      AssertThreeTries([TypingLanguages.RussianMnemonic], Scenarios.FromMnemonic);
      AssertThreeTries(
          [TypingLanguages.Belarusian],
          finder => Scenarios.RareWord(finder, FixtureLayouts.UkrainianEnhanced));
    }

    private static void AssertThreeTries(
        LayoutId[] more, Func<WordFinder, Scenario> create) {
      AssertLinesAreIndependent(more, [create, create, create]);
    }

    private static Func<WordFinder, Scenario> AsGoingBack(string typed) {
      return finder => Scenarios.GoingBack(finder, typed);
    }

    private static Scenario WholeLongStep(WordFinder finder) {
      Scenario scenario = Scenarios.TenWordsButTheFirst(finder);
      return scenario with { Moves = [.. scenario.Moves, Move.Hotkey] };
    }

    private static Scenario WholeLongStepUndone(WordFinder finder) {
      Scenario scenario = WholeLongStep(finder);
      return scenario with { Moves = [.. scenario.Moves, Move.Undo] };
    }

    private static void AssertLinesAreIndependent(
        LayoutId[] more, IReadOnlyList<Func<WordFinder, Scenario>> lines) {
      var finder = new WordFinder(
          FixtureLayouts.Languages, FixtureLayouts.With(more), []);
      var words = new WordLists();
      for (int line = 0; line < lines.Count; line++) {
        Scenario scenario = lines[line](finder);
        Rehearsal alone = finder.Rehearse(scenario.Start, scenario.Settings);
        Rehearsal inTheRun = finder.Rehearse(scenario.Start, scenario.Settings, words);
        foreach (Move move in scenario.Moves) {
          Assert.True(
              alone.Play(move).Text == inTheRun.Play(move).Text
                  && alone.Layout == inTheRun.Layout,
              $"line {line}, {move.Kind}");
        }
      }
    }

    // Plays the scenario in the engine alone and checks that its subject happens there.
    private static Rehearsal Run(
        Func<WordFinder, Scenario> create, params LayoutId[] more) {
      var finder = new WordFinder(FixtureLayouts.Languages, FixtureLayouts.With(more), []);
      return Run(finder, create(finder));
    }

    private static Rehearsal Run(WordFinder finder, Scenario scenario) {
      Rehearsal run = finder.Rehearse(scenario.Start, scenario.Settings);
      foreach (Move move in scenario.Moves) {
        int before = run.Replacements;
        run.Play(move);

        // The privacy guard, which the engine alone does not have, drops these Words.
        Assert.True(move.Kind != MoveKind.TypeAtOnce || run.Replacements == before);
        Assert.DoesNotContain("\uFFFD", run.Text, StringComparison.Ordinal);
      }

      Assert.Equal(scenario.Changes, run.Replacements);
      return run;
    }
  }
}
