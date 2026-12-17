using Navpaky.Core.Statistics;
using Xunit;

namespace Navpaky.Core.Tests.Statistics {
  // Design D5 of close-release-followups: the import adds the other copy's days and never
  // overwrites a day this copy counted, so importing twice changes nothing.
  public sealed class StatsDocumentTests {
    private static readonly DateOnly _monday = new(2026, 11, 16);

    [Fact]
    public void AddsMissingDaysOldestFirstAndKeepsOwnCountersOfADayBothCounted() {
      var own = new StatsDocument([Day(_monday.AddDays(1), undos: 1), Day(_monday.AddDays(3), 2)]);
      var other = new StatsDocument([
          Day(_monday, undos: 5), Day(_monday.AddDays(1), undos: 7), Day(_monday.AddDays(2), 9),
      ]);

      StatsDocument merged = own.WithDaysFrom(other);

      (DateOnly, long)[] expected = [
          (_monday, 5), (_monday.AddDays(1), 1), (_monday.AddDays(2), 9), (_monday.AddDays(3), 2),
      ];
      Assert.Equal(
          expected,
          merged.Days.Select(day => (day.Day, day.Count(StatCounter.Undos))));
    }

    [Fact]
    public void MergingTwiceEqualsMergingOnce() {
      var own = new StatsDocument([Day(_monday.AddDays(1), undos: 1)]);
      var other = new StatsDocument([Day(_monday, undos: 5), Day(_monday.AddDays(1), undos: 7)]);

      StatsDocument once = own.WithDaysFrom(other);
      StatsDocument twice = once.WithDaysFrom(other);

      Assert.Equal(once.Days, twice.Days);
    }

    private static DayStats Day(DateOnly day, int undos) {
      DayStats stats = DayStats.Empty(day);
      for (int i = 0; i < undos; i++) {
        stats = stats.Add(StatCounter.Undos);
      }

      return stats;
    }
  }
}
