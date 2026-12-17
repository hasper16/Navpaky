namespace Navpaky.Core.Statistics {
  /// <summary>
  /// Holds the stored daily counters, oldest day first.
  /// </summary>
  /// <param name="Days">The days with counters, oldest first, one entry per date.</param>
  public sealed record StatsDocument(IReadOnlyList<DayStats> Days) {
    /// <summary>
    /// Gets the counters of no day.
    /// </summary>
    public static StatsDocument Empty { get; } = new([]);

    /// <summary>
    /// Returns these counters with the days of <paramref name="other" /> that they lack.
    /// </summary>
    /// <remarks>
    /// A day both hold keeps these counters, so merging the same document again changes nothing.
    /// </remarks>
    /// <param name="other">The counters to take missing days from.</param>
    /// <returns>The merged counters, oldest day first.</returns>
    public StatsDocument WithDaysFrom(StatsDocument other) {
      HashSet<DateOnly> own = [.. Days.Select(day => day.Day)];
      return new([.. Days.Concat(other.Days.Where(day => !own.Contains(day.Day)))
          .OrderBy(day => day.Day)]);
    }
  }
}
