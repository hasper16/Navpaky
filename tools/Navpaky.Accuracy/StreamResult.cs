namespace Navpaky.Accuracy {
  /// <summary>
  /// Holds the counts of one stream of Words typed in one Layout.
  /// </summary>
  /// <param name="Name">The stream, such as <c>ru typed in en</c>.</param>
  /// <param name="IsPositive">
  /// <see langword="true" /> if the Words were typed in the wrong Layout; otherwise,
  /// <see langword="false" />.
  /// </param>
  /// <param name="Words">The Words counted.</param>
  /// <param name="Hits">
  /// The Words corrected: to the intended text in a wrong-layout stream, at all in a correctly
  /// typed one.
  /// </param>
  /// <param name="Untypable">
  /// The words left out because the Layout has no key for one of their characters.
  /// </param>
  internal sealed record StreamResult(
      string Name, bool IsPositive, int Words, int Hits, int Untypable) {
    /// <summary>
    /// Gets the number of Typo Corrections among all Corrections of the stream.
    /// </summary>
    public int TypoCorrections { get; init; }

    /// <summary>
    /// Gets the share of the Words that were corrected.
    /// </summary>
    public double Share => Words == 0 ? 0 : (double)Hits / Words;
  }
}
