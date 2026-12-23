using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Navpaky.Core.Languages {
  /// <summary>
  /// Reads and writes Language Profile files.
  /// </summary>
  internal static class LanguageProfileJson {
    /// <summary>
    /// The name of the file that lists every Language and its Layouts.
    /// </summary>
    public const string IndexFileName = "index.json";

    // Fixed newline and unescaped letters keep generated files byte-stable on every OS and
    // readable in review.
    private static readonly JsonSerializerOptions _options =
        new(LanguageProfileJsonContext.Default.Options) {
          Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
          NewLine = "\n",
          WriteIndented = true,
        };

    private static readonly JsonTypeInfo<LanguageProfileDocument> _typeInfo =
        _options.GetTypeInfo<LanguageProfileDocument>();

    private static readonly JsonTypeInfo<IReadOnlyList<LanguageIndexEntry>> _indexTypeInfo =
        _options.GetTypeInfo<IReadOnlyList<LanguageIndexEntry>>();

    /// <summary>
    /// Reads a Language Profile file.
    /// </summary>
    /// <param name="stream">The stream that holds the file.</param>
    /// <returns>The profile as the file stores it.</returns>
    /// <exception cref="JsonException">The stream does not hold a format 1 profile.</exception>
    public static LanguageProfileDocument Read(Stream stream) {
      return JsonSerializer.Deserialize(stream, _typeInfo)
          ?? throw new JsonException("The profile is null.");
    }

    /// <summary>
    /// Returns the file text of a Language Profile, ending with a newline.
    /// </summary>
    /// <param name="document">The profile to write.</param>
    /// <returns>The file text.</returns>
    public static string Write(LanguageProfileDocument document) {
      return JsonSerializer.Serialize(document, _typeInfo) + "\n";
    }

    /// <summary>
    /// Reads the index of the Language Profiles.
    /// </summary>
    /// <param name="stream">The stream that holds the file.</param>
    /// <returns>The Languages.</returns>
    /// <exception cref="JsonException">The stream does not hold an index.</exception>
    public static IReadOnlyList<LanguageIndexEntry> ReadIndex(Stream stream) {
      return JsonSerializer.Deserialize(stream, _indexTypeInfo)
          ?? throw new JsonException("The index is null.");
    }

    /// <summary>
    /// Returns the text of the index of some Language Profiles, ending with a newline.
    /// </summary>
    /// <param name="documents">The profiles.</param>
    /// <returns>The file text.</returns>
    public static string WriteIndex(IEnumerable<LanguageProfileDocument> documents) {
      IReadOnlyList<LanguageIndexEntry> entries = [.. documents
          .OrderBy(document => document.Code)
          .Select(document => new LanguageIndexEntry(document.Code, document.LayoutIds))];
      return JsonSerializer.Serialize(entries, _indexTypeInfo) + "\n";
    }

    /// <summary>
    /// Returns the file name of a Language's profile, such as <c>ru.json</c>.
    /// </summary>
    /// <param name="language">The Language.</param>
    /// <returns>The file name.</returns>
    public static string FileNameOf(Language language) {
      string quotedCode = JsonSerializer.Serialize(
          language, LanguageProfileJsonContext.Default.Language);
      return $"{quotedCode.Trim('"')}.json";
    }
  }
}
