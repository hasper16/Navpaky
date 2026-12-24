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
    /// Returns the form in which the profile of a Language stores a word: the form of
    /// <see cref="Normalise(string)" />, by the letters of that Language.
    /// </summary>
    /// <remarks>
    /// Turkish "I" is the capital of "ı" and "İ" of "i". Greek capitals have no accents, and "ς" is
    /// "σ". German capitals and Swiss texts write "ss" for "ß". The
    /// French Layout has no "œ" and "æ", so people type "oe" and "ae".
    /// </remarks>
    /// <param name="word">The word to normalise.</param>
    /// <param name="language">The Language of the word.</param>
    /// <returns>The normalised word.</returns>
    public static string Normalise(string word, Language language) {
      return language switch {
        Language.Turkish => Normalise(word.Replace('I', 'ı').Replace('İ', 'i')),
        Language.Greek => WithoutGreekAccents(Normalise(word)),
        Language.German => Normalise(word).Replace("ß", "ss", StringComparison.Ordinal),
        Language.French => Normalise(word)
            .Replace("œ", "oe", StringComparison.Ordinal)
            .Replace("æ", "ae", StringComparison.Ordinal),
        Language.Romanian => Normalise(word).Replace('ş', 'ș').Replace('ţ', 'ț'),
        _ => Normalise(word),
      };
    }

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

    private static string WithoutGreekAccents(string word) {
      return word
          .Replace('ά', 'α')
          .Replace('έ', 'ε')
          .Replace('ή', 'η')
          .Replace('ί', 'ι').Replace('ϊ', 'ι').Replace('ΐ', 'ι')
          .Replace('ό', 'ο')
          .Replace('ύ', 'υ').Replace('ϋ', 'υ').Replace('ΰ', 'υ')
          .Replace('ώ', 'ω')
          .Replace('ς', 'σ');
    }
  }
}
