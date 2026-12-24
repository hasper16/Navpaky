using Navpaky.Core.Detection;
using Xunit;

namespace Navpaky.Accuracy.Tests {
  public sealed class LayoutSetTests {
    // 0.35% of all Words, but 0.6% of the Ukrainian ones.
    [Fact]
    public void OneLanguageOverTheFalseCorrectionLimitBreaksEverySet() {
      AccuracyReport report = Report(corrected: 1000, falseInRussian: 1, falseInUkrainian: 6);

      Assert.All(
          LayoutSet.Others.Prepend(LayoutSet.Baseline),
          set => Assert.False(set.IsMetBy(report), set.Name));
    }

    [Fact]
    public void EveryLanguageAtTheFalseCorrectionLimitMeetsIt() {
      AccuracyReport report = Report(corrected: 950, falseInRussian: 5, falseInUkrainian: 5);

      Assert.True(LayoutSet.Baseline.IsMetBy(report));
    }

    [Fact]
    public void TooFewCorrectionsBreakTheBaseline() {
      AccuracyReport report = Report(corrected: 949, falseInRussian: 0, falseInUkrainian: 0);

      Assert.False(LayoutSet.Baseline.IsMetBy(report));
    }

    private static AccuracyReport Report(int corrected, int falseInRussian, int falseInUkrainian) {
      return new AccuracyReport(
          Sensitivity.Balanced,
          [
              new StreamResult("ru", false, 1000, falseInRussian, 0),
              new StreamResult("uk", false, 1000, falseInUkrainian, 0),
              new StreamResult("ru typed in en", true, 1000, corrected, 0),
          ],
          TimeSpan.Zero,
          TimeSpan.Zero,
          []);
    }
  }
}
