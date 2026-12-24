using System.Collections.Frozen;
using System.Text.Json;

namespace Navpaky.Core.Languages {
  /// <summary>
  /// Loads a Language Profile file into lookup structures.
  /// </summary>
  public static class LanguageProfileLoader {
    /// <summary>
    /// Reads, validates and normalises a Language Profile file.
    /// </summary>
    /// <param name="stream">The stream that holds the file.</param>
    /// <returns>The loaded profile.</returns>
    /// <exception cref="ProfileLoadException">
    /// The stream does not hold valid format 1 JSON, misses a field, or holds an invalid value.
    /// </exception>
    public static LanguageProfile Load(Stream stream) {
      LanguageProfileDocument document;
      try {
        document = LanguageProfileJson.Read(stream);
      } catch (JsonException e) {
        throw new ProfileLoadException("The profile is not a valid format 1 file.", e);
      }

      return ToProfile(document);
    }

    /// <summary>
    /// Returns the Layouts that a list of KLIDs names.
    /// </summary>
    /// <param name="texts">The KLIDs, each of 8 hexadecimal digits.</param>
    /// <returns>The Layouts.</returns>
    /// <exception cref="ProfileLoadException">
    /// The list is empty or holds something else.
    /// </exception>
    internal static FrozenSet<LayoutId> ParseLayoutIds(IReadOnlyList<string> texts) {
      if (texts.Count == 0) {
        throw new ProfileLoadException("The profile lists no Layout ids.");
      }

      return texts.Select(text => LayoutId.TryParse(text, out LayoutId id)
              ? id
              : throw new ProfileLoadException("A Layout id is not an 8-digit KLID."))
          .ToFrozenSet();
    }

    private static LanguageProfile ToProfile(LanguageProfileDocument document) {
      if (document.Format != LanguageProfileDocument.CurrentFormat) {
        throw new ProfileLoadException($"Format {document.Format} is not supported.");
      }

      if (!Enum.IsDefined(document.Code)) {
        throw new ProfileLoadException("The Language code is not supported.");
      }

      return new LanguageProfile(
          document.Code,
          document.DisplayName,
          ParseLayoutIds(document.LayoutIds),
          document.Alphabet,
          NormaliseAll(document.Words1, document.Code),
          NormaliseAll(document.Words2, document.Code),
          RankCommonWords(document.CommonWords, document.Code),
          NormaliseKeys(document.Bigrams, document.Code),
          NormaliseKeys(document.Trigrams, document.Code));
    }

    private static FrozenSet<string> NormaliseAll(
        IEnumerable<string> words, Language language) {
      return words.Select(word => Normalise(word, language)).ToFrozenSet(StringComparer.Ordinal);
    }

    private static FrozenDictionary<string, int> RankCommonWords(
        IReadOnlyList<string> words, Language language) {
      var ranks = new Dictionary<string, int>(words.Count, StringComparer.Ordinal);
      for (int rank = 0; rank < words.Count; rank++) {
        ranks.TryAdd(Normalise(words[rank], language), rank);
      }

      return ranks.ToFrozenDictionary(StringComparer.Ordinal);
    }

    private static FrozenDictionary<string, float> NormaliseKeys(
        IReadOnlyDictionary<string, double> frequencies, Language language) {
      var normalised = new Dictionary<string, float>(frequencies.Count, StringComparer.Ordinal);
      foreach ((string key, double value) in frequencies) {
        if (!normalised.TryAdd(Normalise(key, language), (float)value)) {
          throw new ProfileLoadException("Two letter groups are the same after normalising.");
        }
      }

      return normalised.ToFrozenDictionary(StringComparer.Ordinal);
    }

    // JSON null inside a list passes the nullable checks, which cover only properties.
    private static string Normalise(string? word, Language language) {
      return word is null
          ? throw new ProfileLoadException("A word is null.")
          : WordNormaliser.Normalise(word, language);
    }
  }
}
