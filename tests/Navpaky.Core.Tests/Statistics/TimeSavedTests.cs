using Navpaky.Core.Statistics;
using Xunit;

namespace Navpaky.Core.Tests.Statistics {
  // Spec statistics-and-diagnostics: the estimate of the time saved.
  public sealed class TimeSavedTests {
    [Theory]
    [InlineData(0, 0, 0, 0)]
    [InlineData(10, 2, 2, 50)]
    [InlineData(1, 0, 3, 0)]
    public void FiveSecondsForEachCorrectionKept(int auto, int manual, int undos, int seconds) {
      var counts = new Dictionary<StatCounter, long> {
        [StatCounter.AutoCorrections] = auto,
        [StatCounter.ManualCorrections] = manual,
        [StatCounter.Undos] = undos,
      };

      var totals = new StatsTotals(counts, DurationStats.Empty);

      Assert.Equal(TimeSpan.FromSeconds(seconds), totals.EstimatedTimeSaved);
    }
  }
}
