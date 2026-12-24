using Navpaky.Core.Detection;
using Navpaky.Core.Languages;
using Xunit;

namespace Navpaky.Accuracy.Tests {
  // Spec examples of wrong-layout-detection; real words come from the spec, not from users.
  public sealed class AccuracyHarnessTests {
    private static readonly AccuracyHarness _harness = Create(LayoutSet.Baseline);

    [Fact]
    public void CountsCorrectedWrongLayoutWords() {
      AccuracyReport report = _harness.Run(
          [new Passage(Language.Russian, "привет")], [], Sensitivity.Balanced);

      // Typed in Ukrainian (Enhanced) the keys read the same, so only English (US) counts.
      Assert.Equal(1, report.Positives);
      Assert.Equal(1, report.Corrected);
    }

    [Fact]
    public void CountsCorrectlyTypedWordsThatGetCorrected() {
      AccuracyReport report = _harness.Run(
          [new Passage(Language.English, "hello ghbdtn")], [], Sensitivity.Balanced);

      Assert.Equal(2, report.Negatives);
      Assert.Equal(1, report.FalseCorrections);
      Assert.Contains(report.Worst, line => line.Contains("ghbdtn", StringComparison.Ordinal));
    }

    [Fact]
    public void TypesLatinWordsOfTechnicalTextInEnglish() {
      AccuracyReport report = _harness.Run(
          [], [new Passage(Language.Russian, "привет hello")], Sensitivity.Balanced);

      Assert.Equal(2, report.Negatives);
      Assert.Equal(0, report.FalseCorrections);
    }

    [Fact]
    public void LayoutSwitchDropsTheDeferredWord() {
      // "yt" is typed in English (US) and deferred; switching to Russian for "привыт" (spec
      // example) drops it, so only "привыт" is corrected.
      AccuracyReport report = _harness.Run(
          [], [new Passage(Language.Russian, "yt привыт")], Sensitivity.Balanced);

      Assert.Equal(2, report.Negatives);
      Assert.Equal(1, report.FalseCorrections);
    }

    [Fact]
    public void ConfirmedDeferredWordCountsAsCorrected() {
      AccuracyReport report = _harness.Run(
          [new Passage(Language.Russian, "не знаю")], [], Sensitivity.Balanced);

      Assert.Equal(2, report.Positives);
      Assert.Equal(2, report.Corrected);
    }

    // Armenian (Eastern) has no key for the full stop "։", so people type a colon.
    [Fact]
    public void ArmenianFullStopIsTypedAsAColonWhereItHasNoKey() {
      LayoutSet eastern = LayoutSet.Others.Single(set => set.Name == "en+hy(0000042B)");
      AccuracyReport report = Create(eastern).Run(
          [new Passage(Language.Armenian, "բարի։")], [], Sensitivity.Balanced);

      Assert.Equal(1, report.Negatives);
      Assert.Equal(1, report.Positives);
    }

    // "с" is a dead key in Russian - Mnemonic, so the Space after "ыес" only completes it.
    [Fact]
    public void SpaceThatCompletesADeadKeyJoinsTheNextWord() {
      LayoutSet mnemonic = LayoutSet.Others.Single(set => set.Name == "en+ru(00020419)");
      AccuracyReport report = Create(mnemonic).Run(
          [new Passage(Language.English, "yes hello")], [], Sensitivity.Balanced);

      Assert.Equal(2, report.Positives);
      Assert.Equal(2, report.Corrected);
    }

    [Fact]
    public void WordThatEndsWithADeadKeyIsTypedWithTwoSpaces() {
      LayoutSet mnemonic = LayoutSet.Others.Single(set => set.Name == "en+ru(00020419)");
      AccuracyReport report = Create(mnemonic).Run(
          [new Passage(Language.Russian, "нас привет")], [], Sensitivity.Balanced);

      Assert.Equal(2, report.Negatives);
      Assert.Equal(0, report.FalseCorrections);
    }

    // Russian - Mnemonic types "сходить" as "s hodit'", which is two Words in English (US).
    [Fact]
    public void SpaceInsideAWordEndsItWhereNoDeadKeyWaits() {
      LayoutSet mnemonic = LayoutSet.Others.Single(set => set.Name == "en+ru(00020419)");
      AccuracyReport report = Create(mnemonic).Run(
          [new Passage(Language.Russian, "сходить")], [], Sensitivity.Balanced);

      Assert.Equal(1, report.Positives);
      Assert.Equal(0, report.Corrected);
    }

    // The app decides about a Word only when a held Trigger Key ends it. Here nothing is typed
    // after the Space that completes the last "с", so the deferred "no" is not confirmed.
    [Fact]
    public void WordNoTriggerKeyEndedIsNotDecided() {
      LayoutSet mnemonic = LayoutSet.Others.Single(set => set.Name == "en+ru(00020419)");
      AccuracyReport report = Create(mnemonic).Run(
          [new Passage(Language.English, "no thanks")], [], Sensitivity.Balanced);

      Assert.Equal(2, report.Positives);
      Assert.Equal(0, report.Corrected);
    }

    // The colon needs AltGr, which types nothing in English (US) and so ends the Word there.
    [Fact]
    public void WordTheWrongLayoutCannotShowIsNotCounted() {
      LayoutSet armenian = LayoutSet.Others.Single(set => set.Name == "en+hy");
      AccuracyReport report = Create(armenian).Run(
          [new Passage(Language.Armenian, "ես:")], [], Sensitivity.Balanced);

      Assert.Equal(1, report.Negatives);
      Assert.Equal(0, report.Positives);
    }

    // Right text of a Latin Language is also typed without accents, and English in its Layout.
    [Fact]
    public void TypesEnglishAndTextWithoutAccentsInALatinLayout() {
      LayoutSet czech = LayoutSet.Others.Single(set => set.Name == "ru+cs");
      AccuracyReport report = Create(czech).Run(
          [new(Language.Czech, "zóběr"), new(Language.English, "plimo")],
          [],
          Sensitivity.Balanced);

      Assert.Contains(
          report.Streams, s => s.Name == "cs typed correctly without accents" && s.Words == 1);
      Assert.Contains(report.Streams, s => s.Name == "en typed correctly in cs" && s.Words == 1);
    }

    [Fact]
    public void AllLanguagesTogetherTypeOnlyRightText() {
      LayoutSet all = LayoutSet.Others.Single(set => set.TypesOnlyRight);
      AccuracyReport report = Create(all).Run(
          [new(Language.Russian, "зобар")], [], Sensitivity.Balanced);

      Assert.Equal(Enum.GetValues<Language>().Length, all.Layouts.Count);
      Assert.DoesNotContain(report.Streams, stream => stream.IsPositive);
    }

    [Fact]
    public void MeasuresDecisionLatency() {
      AccuracyReport report = _harness.Run(
          [new Passage(Language.English, "hello")], [], Sensitivity.Balanced);

      Assert.True(report.LatencyP99 >= report.LatencyP50);
      Assert.True(report.LatencyP50 > TimeSpan.Zero);
    }

    private static AccuracyHarness Create(LayoutSet set) {
      return AccuracyHarness.Create(
          set,
          LanguageSet.Bundled(_ => { }),
          Path.Join(AppContext.BaseDirectory, "fixtures", "keymaps"));
    }
  }
}
