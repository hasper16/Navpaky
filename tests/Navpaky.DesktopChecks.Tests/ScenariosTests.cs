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
    [InlineData("tala ")]
    [InlineData("\u00B4 ")]
    public void TheEngineLeavesWhatBackspaceLeaves(string text) {
      Rehearsal run = Run(
          finder => new Scenario(
              TypingLanguages.Spanish,
              Scenarios.Correcting,
              0,
              Move.Type(finder.KeysOf(TypingLanguages.Spanish, text))),
          TypingLanguages.Spanish);

      Assert.Equal(text, run.Text);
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
      Run(
          finder => Scenarios.RareWord(finder, FixtureLayouts.UkrainianEnhanced),
          TypingLanguages.Belarusian);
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

    private static Func<WordFinder, Scenario> AsGoingBack(string typed) {
      return finder => Scenarios.GoingBack(finder, typed);
    }

    private static Scenario WholeLongStepUndone(WordFinder finder) {
      Scenario scenario = Scenarios.TenWordsButTheFirst(finder);
      return scenario with { Moves = [.. scenario.Moves, Move.Hotkey, Move.Undo] };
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
      Scenario scenario = create(finder);
      Rehearsal run = finder.Rehearse(scenario.Start, scenario.Settings);
      foreach (Move move in scenario.Moves) {
        run.Play(move);
        Assert.DoesNotContain("\uFFFD", run.Text, StringComparison.Ordinal);
      }

      Assert.Equal(scenario.Changes, run.Replacements);
      return run;
    }
  }
}
