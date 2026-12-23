using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Navpaky.Core.Languages;
using Navpaky.Core.Words;
using Xunit;

namespace Navpaky.Core.Tests.Words {
  // Design D1 of add-word-learning: the words.json contract, version 1.
  public sealed class WordListsJsonTests {
    private enum VersionOneLanguage {
      [JsonStringEnumMemberName("en")]
      English,

      [JsonStringEnumMemberName("ru")]
      Russian,

      [JsonStringEnumMemberName("uk")]
      Ukrainian,
    }

    private sealed record VersionOneFile(
        int Version, List<VersionOneProtected> Protected, List<VersionOneLearned> Learned);

    private sealed record VersionOneProtected(
        string Text, WordSource Source, DateTimeOffset LastUsed);

    private sealed record VersionOneLearned(
        string Text,
        [property: JsonConverter(typeof(JsonStringEnumConverter<VersionOneLanguage>))]
        VersionOneLanguage Language,
        WordSource Source,
        DateTimeOffset LastUsed);

    // How version 1.0.0 reads the file.
    private static readonly JsonSerializerOptions _versionOne = new() {
      PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private static readonly DateTimeOffset _monday = new(2026, 11, 16, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void DocumentSurvivesARoundTrip() {
      var document = new WordListsDocument(
          [new ProtectedWord("zorbit", WordSource.User, _monday)],
          [new LearnedWord("кринж", Language.Russian, WordSource.Auto, _monday)]);

      WordListsDocument read = WordListsJson.Parse(WordListsJson.Write(document))!;

      Assert.Equal(document.Protected, read.Protected);
      Assert.Equal(document.Learned, read.Learned);
    }

    [Fact]
    public void FileUsesTheContractNames() {
      var document = new WordListsDocument(
          [new ProtectedWord("zorbit", WordSource.Auto, _monday)],
          [new LearnedWord("кринж", Language.Russian, WordSource.User, _monday)]);

      using JsonDocument json = JsonDocument.Parse(WordListsJson.Write(document));
      JsonElement root = json.RootElement;

      Assert.Equal(1, root.GetProperty("version").GetInt32());
      JsonElement entry = root.GetProperty("protected")[0];
      Assert.Equal("zorbit", entry.GetProperty("text").GetString());
      Assert.Equal("auto", entry.GetProperty("source").GetString());
      Assert.Equal(_monday, entry.GetProperty("lastUsed").GetDateTimeOffset());
      JsonElement learned = root.GetProperty("learned")[0];
      Assert.Equal("ru", learned.GetProperty("language").GetString());
      Assert.Equal("user", learned.GetProperty("source").GetString());
      Assert.False(root.TryGetProperty("learnedMore", out _));
    }

    // Version 1.0.0 gives up the whole file over a Language it does not know.
    [Fact]
    public void VersionOneReadsEveryWordItKnows() {
      Language[] languages = Enum.GetValues<Language>();
      LearnedWord[] learned = [.. languages.Select(language =>
          new LearnedWord($"plumvex{language}", language, WordSource.Auto, _monday))];
      byte[] json = WordListsJson.Write(new WordListsDocument(
          [new ProtectedWord("zorbit", WordSource.User, _monday)], learned));

      VersionOneFile old = JsonSerializer.Deserialize<VersionOneFile>(json, _versionOne)!;

      Assert.Equal(1, old.Version);
      Assert.Equal("zorbit", Assert.Single(old.Protected).Text);
      Assert.Equal(
          ["plumvexEnglish", "plumvexRussian", "plumvexUkrainian"],
          old.Learned.Select(word => word.Text));
      Assert.Equal(languages, WordListsJson.Parse(json)!.Learned.Select(word => word.Language));
    }

    [Theory]
    [InlineData("learned")]
    [InlineData("learnedMore")]
    public void WordOfALaterVersionsLanguageIsLeftOutAlone(string list) {
      const string entry =
          """{"text":"TEXT","language":"CODE","source":"user","lastUsed":"2026-11-16T09:00:00Z"}""";
      string known = entry.Replace("TEXT", "zorbit").Replace("CODE", "ka");
      string later = entry.Replace("TEXT", "plumvex").Replace("CODE", "xx");
      string other = list == "learned" ? string.Empty : "\"learned\":[],";

      WordListsDocument? read = WordListsJson.Parse(Encoding.UTF8.GetBytes(
          $$"""{"version":1,"protected":[],{{other}}"{{list}}":[{{later}},{{known}}]}"""));

      Assert.Equal("zorbit", Assert.Single(read!.Learned).Text);
    }
  }
}
