namespace Navpaky.Core.Languages {
  /// <summary>
  /// Brings a word to the form in which Language Profiles store and look up words.
  /// </summary>
  /// <remarks>
  /// The profile generator and the runtime lookup both use this class, so generated data and
  /// lookups cannot drift apart.
  /// </remarks>
  public static class WordNormaliser {
    /// <summary>
    /// Returns the normalised form of a word: lower case, "ё" as "е", Bulgarian "ѝ" as "и",
    /// every apostrophe variant as <c>'</c>, and Armenian "և" as its capitals are written, without
    /// the marks that Armenian puts inside a word.
    /// </summary>
    /// <param name="word">The word to normalise.</param>
    /// <returns>The normalised word.</returns>
    public static string Normalise(string word) {
      return word.ToLowerInvariant()
          .Replace('ё', 'е')
          .Replace('’', '\'')
          .Replace('ʼ', '\'')
          .Replace('׳', '\'')
          .Replace('ѝ', 'и')
          .Replace("և", "եվ", StringComparison.Ordinal)
          .Replace("եւ", "եվ", StringComparison.Ordinal)
          .Replace("՞", string.Empty, StringComparison.Ordinal)
          .Replace("՛", string.Empty, StringComparison.Ordinal)
          .Replace("՜", string.Empty, StringComparison.Ordinal);
    }
  }
}
