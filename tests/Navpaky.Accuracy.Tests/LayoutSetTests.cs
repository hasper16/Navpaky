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

    [Theory]
    [InlineData("uk+pl", 941)]
    [InlineData("ru+cs(00020405)", 932)]
    [InlineData("ru+ro(00020418)", 946)]
    public void LayoutWithAccentsOnAltGrHasItsOwnFloor(string name, int floor) {
      LayoutSet set = LayoutSet.Others.Single(set => set.Name == name);

      Assert.True(set.IsMetBy(Report(floor, falseInRussian: 0, falseInUkrainian: 0)));
      Assert.False(set.IsMetBy(Report(floor - 1, falseInRussian: 0, falseInUkrainian: 0)));
      Assert.False(set.IsMetBy(Report(floor, falseInRussian: 0, falseInUkrainian: 6)));
    }

    [Fact]
    public void OnlyThreePairsMayCorrectFewerThanTheLimit() {
      AccuracyReport report = Report(corrected: 949, falseInRussian: 0, falseInUkrainian: 0);

      Assert.Equal(
          ["uk+pl", "ru+cs(00020405)", "ru+ro(00020418)"],
          LayoutSet.Others.Where(set => set.LimitsCorrections && set.IsMetBy(report))
              .Select(set => set.Name));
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
