using Navpaky.Core.Detection;
using Navpaky.Core.Languages;
using Xunit;

namespace Navpaky.Accuracy.Tests {
  // Real words, because the rules ask the bundled word lists.
  public sealed class TypoHarnessTests {
    private static readonly string _keyMaps =
        Path.Join(AppContext.BaseDirectory, "fixtures", "keymaps");

    [Fact]
    public void ARightWordThatIsChangedCounts() {
      TypoMeasure measure = Measure(
          "right Words changed", new Passage(Language.English, "the wrold wrold the other"));

      // The second "wrold" follows no common Word.
      Assert.Equal((5, 1), (measure.Words, measure.Hits));
      Assert.False(measure.IsMet);
    }

    [Fact]
    public void TextOfARelatedLanguageIsMeasuredApart() {
      IReadOnlyList<TypoMeasure> measures = Run([], [new(Language.Polish, "the wrold")]);

      Assert.Equal(0, Find(measures, "right Words changed").Words);
      Assert.Equal(1, Find(measures, "right Words of pl changed").Hits);
    }

    [Fact]
    public void ProseIsMeasuredApart() {
      Assert.Equal(
          1, Find(Run(["the wrold"], []), "right Words of technical prose changed").Hits);
    }

    [Fact]
    public void TyposAreMadeInEachLowerCaseWordAndCorrectedAfterACommonOne() {
      TypoMeasure measure = Measure(
          "typos corrected", new Passage(Language.English, "Zorbit world The world"));

      // The capitals get no typo, and only the last word follows a common one.
      Assert.Equal(2, measure.Words);
      Assert.Equal(1, measure.Hits);
    }

    [Fact]
    public void OtherTyposAreMadeAfterTheFirstWordOnly() {
      TypoMeasure measure = Measure(
          "a letter left out: changed to another word",
          new Passage(Language.English, "because the because of"));

      Assert.Equal(2, measure.Words);
    }

    // One of the three swaps in "from" gives "form", a word that stays.
    [Fact]
    public void AWordCountsInPartWhenItsTyposEndDifferently() {
      TypoMeasure measure = Measure(
          "typos corrected", new Passage(Language.English, "The from"));

      Assert.Equal(1, measure.Words);
      Assert.Equal(2.0 / 3, measure.Hits, 9);
    }

    [Fact]
    public void UkrainianHasEveryKindAndOtherLanguagesHaveSwapsOnly() {
      Assert.Equal(3, Run([], [], "uk").Select(measure => measure.Kind).Distinct().Count());
      Assert.Equal([TypoKinds.SwappedLetters],
          Run([], [], "pl").Select(measure => measure.Kind).Distinct());
    }

    [Theory]
    [InlineData(5, 10_000, 0.0005, false, true)]
    [InlineData(6, 10_000, 0.0005, false, false)]
    [InlineData(30, 100, 0.30, true, true)]
    [InlineData(29, 100, 0.30, true, false)]
    [InlineData(0, 0, 0.0005, false, false)]
    public void ALimitIsACeilingOrAFloor(
        int hits, int words, double limit, bool isFloor, bool expected) {
      var measure = new TypoMeasure(
          "uk", TypoKinds.SwappedLetters, "x", words, hits, limit, isFloor);

      Assert.Equal(expected, measure.IsMet);
    }

    [Fact]
    public void WithTyposOnTheWrongLayoutDecisionComesFirst() {
      Passage[] text = [new(Language.English, "the wrold")];
      AccuracyReport without = Baseline(TypoKinds.None).Run(text, [], Sensitivity.Balanced);
      AccuracyReport with = Baseline(TypoKinds.SwappedLetters)
          .Run(text, [], Sensitivity.Balanced);

      Assert.Equal(0, without.FalseCorrections);
      Assert.Equal(1, with.FalseCorrections);
      Assert.Equal(without.Corrected, with.Corrected);
      Assert.Equal(1, with.Streams.Sum(stream => stream.TypoCorrections));
    }

    private static TypoMeasure Measure(string name, params Passage[] natural) {
      return Find(Run([], natural), name);
    }

    private static TypoMeasure Find(IEnumerable<TypoMeasure> measures, string name) {
      return measures.Single(measure =>
          measure.Kind == TypoKinds.SwappedLetters && measure.Name == name);
    }

    private static IReadOnlyList<TypoMeasure> Run(
        IReadOnlyList<string> prose, IReadOnlyList<Passage> natural, string code = "en") {
      KeyMap keyMap = AccuracyHarness.ReadKeyMap(_keyMaps, LayoutSet.DefaultOf(code).Klid);
      return new TypoHarness(code, keyMap, LanguageSet.Bundled(_ => { }), natural).Run(prose);
    }

    private static AccuracyHarness Baseline(TypoKinds kinds) {
      return AccuracyHarness.Create(
          LayoutSet.Baseline, LanguageSet.Bundled(_ => { }), _keyMaps, kinds);
    }
  }
}
