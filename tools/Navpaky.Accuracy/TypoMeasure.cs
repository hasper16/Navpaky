using Navpaky.Core.Detection;

namespace Navpaky.Accuracy {
  /// <summary>
  /// Holds one figure of a kind of Typo Correction in one Language and its limit.
  /// </summary>
  /// <param name="Language">The code of the Language.</param>
  /// <param name="Kind">One of the enumeration values that specifies the kind.</param>
  /// <param name="Name">What is counted.</param>
  /// <param name="Words">The number of Words or typos.</param>
  /// <param name="Hits">
  /// How many of them the kind changed in the way that is counted; a Word whose possible typos end
  /// differently counts in part.
  /// </param>
  /// <param name="Limit">The share allowed, or <see langword="null" /> without a limit.</param>
  /// <param name="IsFloor">
  /// <see langword="true" /> if <paramref name="Limit" /> is the least share;
  /// <see langword="false" /> if it is the greatest.
  /// </param>
  internal sealed record TypoMeasure(
      string Language,
      TypoKinds Kind,
      string Name,
      int Words,
      double Hits,
      double? Limit = null,
      bool IsFloor = false) {
    /// <summary>
    /// Gets the share of the Words that count as hits.
    /// </summary>
    public double Share => Words == 0 ? 0 : Hits / Words;

    /// <summary>
    /// Gets a value indicating whether the share is within its limit; without Words nothing shows
    /// that it is.
    /// </summary>
    public bool IsMet =>
        Limit is not { } limit
        || (Words > 0 && (IsFloor ? Share >= limit : Share <= limit));
  }
}
