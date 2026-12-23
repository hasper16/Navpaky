using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Navpaky.Core.Languages;

namespace Navpaky.Core.Words {
  /// <summary>
  /// Reads and writes the <c>words.json</c> contract (design D1 of add-word-learning).
  /// </summary>
  /// <remarks>
  /// Version 1.0.0 gives up the whole file over a Language it does not know, so
  /// <c>learned</c> keeps to the three Languages it has. The others are in <c>learnedMore</c>,
  /// which it skips.
  /// </remarks>
  internal static class WordListsJson {
    private const int _version = 1;

    public static byte[] Write(WordListsDocument document) {
      ILookup<bool, LearnedWord> learned =
          document.Learned.ToLookup(word => IsInVersionOne(word.Language));
      var file = new WordListsFile(
          _version,
          [.. document.Protected],
          ToJson(learned[true]),
          learned.Contains(false) ? ToJson(learned[false]) : null);
      return JsonSerializer.SerializeToUtf8Bytes(file, WordListsJsonContext.Default.WordListsFile);
    }

    // Null when the text is not a version 1 file; entries without text, or of a Language that a
    // later version added, are skipped.
    public static WordListsDocument? Parse(ReadOnlySpan<byte> json) {
      try {
        WordListsFile? file =
            JsonSerializer.Deserialize(json, WordListsJsonContext.Default.WordListsFile);
        if (file is not { Version: _version, Protected: { } words, Learned: { } learned }) {
          return null;
        }

        IEnumerable<LearnedWord> learnedWords = learned.Concat(file.LearnedMore ?? [])
            .Where(HasKnownLanguage)
            .Select(entry => entry.Deserialize(WordListsJsonContext.Default.LearnedWord))
            .OfType<LearnedWord>();
        return new WordListsDocument(
            [.. words.Where(word => !string.IsNullOrEmpty(word?.Text))],
            [.. learnedWords.Where(word => !string.IsNullOrEmpty(word.Text))]);
      } catch (JsonException) {
        return null;
      }
    }

    // Null when the name is no text or names no value. The enum converters also take numbers, even
    // ones that name no value.
    public static T? ValueOf<T>(JsonElement name, JsonTypeInfo<T> type)
        where T : struct, Enum {
      if (name.ValueKind != JsonValueKind.String) {
        return null;
      }

      try {
        T value = name.Deserialize(type);
        return Enum.IsDefined(value) ? value : null;
      } catch (JsonException) {
        return null;
      }
    }

    private static bool IsInVersionOne(Language language) {
      return language is Language.English or Language.Russian or Language.Ukrainian;
    }

    private static List<JsonElement> ToJson(IEnumerable<LearnedWord> words) {
      return [.. words.Select(word =>
          JsonSerializer.SerializeToElement(word, WordListsJsonContext.Default.LearnedWord))];
    }

    private static bool HasKnownLanguage(JsonElement entry) {
      return entry.ValueKind != JsonValueKind.Object
          || !entry.TryGetProperty("language", out JsonElement name)
          || name.ValueKind != JsonValueKind.String
          || ValueOf(name, WordListsJsonContext.Default.Language) is not null;
    }

    internal sealed record WordListsFile(
        int Version,
        List<ProtectedWord>? Protected,
        List<JsonElement>? Learned,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        List<JsonElement>? LearnedMore);
  }
}
