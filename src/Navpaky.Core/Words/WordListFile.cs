using System.Globalization;
using System.Text;
using System.Text.Json;
using Navpaky.Core.Languages;

namespace Navpaky.Core.Words {
  /// <summary>
  /// The words read from a file the user picked to import.
  /// </summary>
  /// <remarks>
  /// The file has the format of <c>words.json</c>, but nothing in it is trusted: unlike the
  /// store's own file, it is limited in size and checked entry by entry (design D7 of
  /// improve-quick-panel-and-word-lists).
  /// </remarks>
  /// <param name="Lists">The valid entries, last used at the time of the import.</param>
  /// <param name="Rejected">The number of entries that were not valid.</param>
  public sealed record WordListFile(WordListsDocument Lists, int Rejected) {
    /// <summary>
    /// The largest file read, in bytes.
    /// </summary>
    public const int MaxBytes = 16 * 1024 * 1024;

    /// <summary>
    /// The most characters a word may have, in a file and in the word editors.
    /// </summary>
    public const int MaxWordLength = 100;

    private const int _maxEntries = 2 * WordLists.Capacity;
    private const int _version = 1;

    // The object, a list, an entry and a little for members of later versions.
    private const int _maxDepth = 8;

    /// <summary>
    /// Reads the word lists of a file.
    /// </summary>
    /// <param name="stream">The file's content; reading stops soon after the size limit.</param>
    /// <param name="now">The current time.</param>
    /// <returns>
    /// The words, or <see langword="null" /> when the file is too large, names too many words or
    /// is not a complete word-list file.
    /// </returns>
    /// <exception cref="IOException">The file cannot be read.</exception>
    public static WordListFile? Read(Stream stream, DateTimeOffset now) {
      if (ReadBounded(stream) is not { } json) {
        return null;
      }

      try {
        using var document = JsonDocument.Parse(
            json, new JsonDocumentOptions { MaxDepth = _maxDepth });
        return Read(document.RootElement, now);
      } catch (JsonException) {
        return null;
      }
    }

    /// <summary>
    /// Returns the content of a file that holds both word lists.
    /// </summary>
    /// <param name="lists">The lists.</param>
    /// <param name="now">
    /// The current time, written in place of the times the words were last used.
    /// </param>
    /// <returns>The content, which every version of Navpaky can read.</returns>
    public static byte[] Write(WordListsDocument lists, DateTimeOffset now) {
      return WordListsJson.Write(new WordListsDocument(
          [.. lists.Protected.Select(word => word with { LastUsed = now })],
          [.. lists.Learned.Select(word => word with { LastUsed = now })]));
    }

    /// <summary>
    /// Writes both word lists to a file the user picked, replacing it in one step.
    /// </summary>
    /// <remarks>
    /// When it fails, a file that was there before stays as it was.
    /// </remarks>
    /// <param name="path">The full path of the file.</param>
    /// <param name="lists">The lists.</param>
    /// <param name="now">The current time.</param>
    /// <exception cref="IOException">The file cannot be written.</exception>
    /// <exception cref="UnauthorizedAccessException">Windows denies access.</exception>
    public static void Save(string path, WordListsDocument lists, DateTimeOffset now) {
      // The folder is the user's own, so the name must not meet a file of theirs.
      string tempPath = $"{path}.{Guid.NewGuid():N}.tmp";
      try {
        File.WriteAllBytes(tempPath, Write(lists, now));
        File.Move(tempPath, path, overwrite: true);
      } finally {
        // Does nothing once the file was moved.
        File.Delete(tempPath);
      }
    }

    // Null when the content goes on past the limit, whatever length the file claims.
    private static ReadOnlyMemory<byte>? ReadBounded(Stream stream) {
      using var content = new MemoryStream();
      byte[] buffer = new byte[81920];
      int count;
      while ((count = stream.Read(
          buffer, 0, (int)Math.Min(buffer.Length, MaxBytes + 1 - content.Length))) > 0) {
        content.Write(buffer, 0, count);
        if (content.Length > MaxBytes) {
          return null;
        }
      }

      ReadOnlyMemory<byte> json = content.ToArray();
      ReadOnlySpan<byte> mark = Encoding.UTF8.Preamble;
      return json.Span.StartsWith(mark) ? json[mark.Length..] : json;
    }

    private static WordListFile? Read(JsonElement root, DateTimeOffset now) {
      if (root.ValueKind != JsonValueKind.Object
          || !root.TryGetProperty("version", out JsonElement version)
          || version.ValueKind != JsonValueKind.Number
          || !version.TryGetInt32(out int number)
          || number != _version
          || ListOf(root, "protected") is not { } words
          || ListOf(root, "learned") is not { } learned
          || !TryGetMore(root, out JsonElement[] more)
          || words.GetArrayLength() + learned.GetArrayLength() + more.Length > _maxEntries) {
        return null;
      }

      ProtectedWord[] validWords = [.. words.EnumerateArray()
          .Select(entry => ProtectedOf(entry, now)).OfType<ProtectedWord>()];
      LearnedWord[] validLearned = [.. learned.EnumerateArray().Concat(more)
          .Select(entry => LearnedOf(entry, now)).OfType<LearnedWord>()];
      int rejected = words.GetArrayLength() - validWords.Length
          + learned.GetArrayLength() + more.Length - validLearned.Length;
      return new WordListFile(new WordListsDocument(validWords, validLearned), rejected);
    }

    private static JsonElement? ListOf(JsonElement root, string name) {
      return root.TryGetProperty(name, out JsonElement list)
          && list.ValueKind == JsonValueKind.Array
              ? list
              : null;
    }

    // Versions up to 1.0.0 write no such list.
    private static bool TryGetMore(JsonElement root, out JsonElement[] entries) {
      entries = [];
      if (!root.TryGetProperty("learnedMore", out _)) {
        return true;
      }

      if (ListOf(root, "learnedMore") is not { } list) {
        return false;
      }

      entries = [.. list.EnumerateArray()];
      return true;
    }

    private static ProtectedWord? ProtectedOf(JsonElement entry, DateTimeOffset now) {
      return TextOf(entry) is { } text && SourceOf(entry) is { } source
          ? new ProtectedWord(text, source, now)
          : null;
    }

    private static LearnedWord? LearnedOf(JsonElement entry, DateTimeOffset now) {
      return TextOf(entry) is { } text
          && SourceOf(entry) is { } source
          && entry.TryGetProperty("language", out JsonElement name)
          && WordListsJson.ValueOf(name, WordListsJsonContext.Default.Language) is { } language
              ? new LearnedWord(text, language, source, now)
              : null;
    }

    private static string? TextOf(JsonElement entry) {
      if (entry.ValueKind != JsonValueKind.Object
          || !entry.TryGetProperty("text", out JsonElement value)
          || StringOf(value) is not { Length: > 0 and <= MaxWordLength } text) {
        return null;
      }

      return text.EnumerateRunes().All(IsVisible) && WordLists.Key(text).Length > 0 ? text : null;
    }

    private static bool IsVisible(Rune rune) {
      return !Rune.IsWhiteSpace(rune)
          && Rune.GetUnicodeCategory(rune) is not (UnicodeCategory.Control
              or UnicodeCategory.Format
              or UnicodeCategory.PrivateUse
              or UnicodeCategory.OtherNotAssigned);
    }

    // An entry without a source was written by hand, so by the user.
    private static WordSource? SourceOf(JsonElement entry) {
      return entry.TryGetProperty("source", out JsonElement name)
          ? WordListsJson.ValueOf(name, WordListsJsonContext.Default.WordSource)
          : WordSource.User;
    }

    // Null for text that is no valid Unicode, such as half a surrogate pair.
    private static string? StringOf(JsonElement value) {
      try {
        return value.ValueKind == JsonValueKind.String ? value.GetString() : null;
      } catch (InvalidOperationException) {
        return null;
      }
    }
  }
}
