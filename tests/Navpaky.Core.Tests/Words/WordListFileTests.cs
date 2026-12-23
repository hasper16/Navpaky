using System.Globalization;
using System.Text;
using Navpaky.Core.Languages;
using Navpaky.Core.Words;
using Xunit;

namespace Navpaky.Core.Tests.Words {
  // Spec word-learning: the file to import is untrusted; design D7 and D9 of
  // improve-quick-panel-and-word-lists.
  public sealed class WordListFileTests {
    private const string _valid = """{"text":"zorbit","source":"user"}""";

    private static readonly DateTimeOffset _now = new(2026, 12, 22, 14, 30, 0, TimeSpan.Zero);

    public static TheoryData<string> RefusedFiles => [
        string.Empty,
        "zorbit\nplumvex",
        "[]",
        "null",
        """{"version":1,"protected":[""" + _valid,
        """{"version":2,"protected":[],"learned":[]}""",
        """{"version":"1","protected":[],"learned":[]}""",
        """{"protected":[],"learned":[]}""",
        """{"version":1,"protected":[]}""",
        """{"version":1,"protected":{},"learned":[]}""",
        """{"version":1,"protected":[],"learned":[],"learnedMore":{}}""",
        """{"version":1,"protected":[[[[[[[[[[]]]]]]]]]],"learned":[]}""",
    ];

    public static TheoryData<string> InvalidEntries => [
        "null",
        "5",
        "\"zorbit\"",
        "{}",
        """{"text":null}""",
        """{"text":5}""",
        """{"text":""}""",
        """{"text":"--"}""",
        """{"text":"two words"}""",
        """{"text":"zor\nbit"}""",
        """{"text":"zor\u0000bit"}""",
        """{"text":"zor\u202Ebit"}""",
        """{"text":"zor\u200Bbit"}""",
        """{"text":"zor\uD800bit"}""",
        """{"text":"zor\uE000bit"}""",
        """{"text":"zorbit","source":"robot"}""",
        """{"text":"zorbit","source":1}""",
        """{"text":"zorbit","source":"99"}""",
    ];

    public static TheoryData<string> InvalidLanguages => [
        """{"text":"zorbit"}""",
        """{"text":"zorbit","language":"xx"}""",
        """{"text":"zorbit","language":1}""",
        """{"text":"zorbit","language":"99"}""",
        """{"text":"zorbit","language":null}""",
    ];

    [Theory]
    [MemberData(nameof(RefusedFiles))]
    public void FileThatIsNoWordListIsRefused(string json) {
      Assert.Null(ReadText(json));
    }

    [Theory]
    [MemberData(nameof(InvalidEntries))]
    public void InvalidEntryIsRejectedAloneInBothLists(string entry) {
      // The first member of an object, so an entry without members stays valid JSON too.
      string learned = entry.Replace("{\"", "{\"language\":\"en\",\"", StringComparison.Ordinal);

      WordListFile? file = ReadText(
          $$"""{"version":1,"protected":[{{entry}},{{_valid}}],"learned":[{{learned}}]}""");

      Assert.Equal(2, file?.Rejected);
      Assert.Equal("zorbit", Assert.Single(file!.Lists.Protected).Text);
      Assert.Empty(file.Lists.Learned);
    }

    [Theory]
    [MemberData(nameof(InvalidLanguages))]
    public void LearnedWordNeedsAKnownLanguage(string entry) {
      WordListFile? file = ReadText(
          $$"""{"version":1,"protected":[{{_valid}}],"learned":[{{entry}}]}""");

      Assert.Equal(1, file?.Rejected);
      Assert.Single(file!.Lists.Protected);
      Assert.Empty(file.Lists.Learned);
    }

    [Theory]
    [InlineData(100, 0)]
    [InlineData(101, 1)]
    public void WordHasAtMostAHundredCharacters(int length, int rejected) {
      string word = new('z', length);

      WordListFile? file = ReadText(
          $$"""{"version":1,"protected":[{"text":"{{word}}"}],"learned":[]}""");

      Assert.Equal(rejected, file?.Rejected);
    }

    [Fact]
    public void EntryKeepsWordLanguageAndSource() {
      WordListFile? file = ReadText("""
          {"version":1,"later":true,
           "protected":[{"text":"zorbit"},{"text":"plumvex","source":"auto"}],
           "learned":[{"text":"блорп","language":"uk","source":"user","extra":[1]}]}
          """);

      Assert.Equal(0, file?.Rejected);
      Assert.Equal(
          [("zorbit", WordSource.User), ("plumvex", WordSource.Auto)],
          file!.Lists.Protected.Select(word => (word.Text, word.Source)));
      LearnedWord learned = Assert.Single(file.Lists.Learned);
      Assert.Equal(
          ("блорп", Language.Ukrainian, WordSource.User),
          (learned.Text, learned.Language, learned.Source));
    }

    [Fact]
    public void LearnedWordsOfMoreLanguagesAreRead() {
      WordListFile? file = ReadText("""
          {"version":1,"protected":[],"learned":[{"text":"блорп","language":"uk"}],
           "learnedMore":[{"text":"ზორბი","language":"ka"},{"text":"zorbit","language":"xx"}]}
          """);

      Assert.Equal(1, file?.Rejected);
      Assert.Equal(
          [Language.Ukrainian, Language.Georgian],
          file!.Lists.Learned.Select(word => word.Language));
    }

    [Fact]
    public void ExportedFileKeepsEveryLanguage() {
      LearnedWord[] learned = [.. Enum.GetValues<Language>()
          .Select(language => new LearnedWord("zorbit", language, WordSource.User, _now))];

      byte[] json = WordListFile.Write(new WordListsDocument([], learned), _now);

      Assert.Equal(learned, ReadBytes(json)?.Lists.Learned);
    }

    [Fact]
    public void ByteOrderMarkIsSkipped() {
      byte[] json = [.. Encoding.UTF8.Preamble,
          .. Encoding.UTF8.GetBytes("""{"version":1,"protected":[],"learned":[]}""")];

      Assert.NotNull(ReadBytes(json));
    }

    [Fact]
    public void MoreThanTwentyThousandEntriesAreRefused() {
      string words = string.Join(',', Enumerable.Repeat(_valid, 20_000));

      Assert.NotNull(ReadText($$"""{"version":1,"protected":[{{words}}],"learned":[]}"""));
      Assert.Null(ReadText($$"""{"version":1,"protected":[{{words}}],"learned":[{{_valid}}]}"""));
      Assert.Null(ReadText(
          $$"""{"version":1,"protected":[{{words}}],"learned":[],"learnedMore":[{{_valid}}]}"""));
    }

    // The stream can't tell its length, as a pipe or a file that grows while it is read.
    [Fact]
    public void ReadingStopsAfterSixteenMegabytes() {
      using var endless = new EndlessSpaces();

      Assert.Null(WordListFile.Read(endless, _now));

      Assert.InRange(endless.Taken, 1, WordListFile.MaxBytes + 1);
    }

    [Fact]
    public void LargestExportCanBeImported() {
      string[] words = [.. Enumerable.Range(0, WordLists.Capacity)
          .Select(i => new string('ю', 95) + i.ToString("D5", CultureInfo.InvariantCulture))];
      ProtectedWord[] protectedWords =
          [.. words.Select(word => new ProtectedWord(word, WordSource.User, _now))];
      LearnedWord[] learnedWords = [.. words.Select(
          word => new LearnedWord(word, Language.Ukrainian, WordSource.Auto, _now))];
      var lists = new WordListsDocument(protectedWords, learnedWords);

      WordListFile? file = ReadBytes(WordListFile.Write(lists, _now));

      Assert.Equal(0, file?.Rejected);
      Assert.Equal(lists.Protected, file!.Lists.Protected);
      Assert.Equal(lists.Learned, file.Lists.Learned);
    }

    [Fact]
    public void ExportIsAWordsFileWithoutTheTimesOfUse() {
      var lists = new WordListsDocument(
          [new ProtectedWord("zorbit", WordSource.User, _now.AddDays(-9))],
          [new LearnedWord("blorp", Language.English, WordSource.Auto, _now.AddDays(-5))]);

      WordListsDocument? read = WordListsJson.Parse(WordListFile.Write(lists, _now));

      Assert.Equal([new ProtectedWord("zorbit", WordSource.User, _now)], read?.Protected);
      Assert.Equal(
          [new LearnedWord("blorp", Language.English, WordSource.Auto, _now)], read?.Learned);
    }

    private static WordListFile? ReadText(string json) {
      return ReadBytes(Encoding.UTF8.GetBytes(json));
    }

    private static WordListFile? ReadBytes(byte[] json) {
      using var stream = new MemoryStream(json);
      return WordListFile.Read(stream, _now);
    }

    private sealed class EndlessSpaces : Stream {
      public long Taken { get; private set; }

      public override bool CanRead => true;

      public override bool CanSeek => false;

      public override bool CanWrite => false;

      public override long Length => throw new NotSupportedException();

      public override long Position {
        get => Taken;
        set => throw new NotSupportedException();
      }

      public override int Read(byte[] buffer, int offset, int count) {
        buffer.AsSpan(offset, count).Fill((byte)' ');
        Taken += count;
        return count;
      }

      public override void Flush() {
      }

      public override long Seek(long offset, SeekOrigin origin) {
        throw new NotSupportedException();
      }

      public override void SetLength(long value) {
        throw new NotSupportedException();
      }

      public override void Write(byte[] buffer, int offset, int count) {
        throw new NotSupportedException();
      }
    }
  }
}
