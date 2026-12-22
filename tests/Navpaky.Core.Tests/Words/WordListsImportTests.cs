using Navpaky.Core.Languages;
using Navpaky.Core.Words;
using Xunit;

namespace Navpaky.Core.Tests.Words {
  // Spec word-learning: an import only adds; design D8 of improve-quick-panel-and-word-lists.
  public sealed class WordListsImportTests {
    private static readonly DateTimeOffset _start = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset _now = new(2026, 12, 22, 14, 30, 0, TimeSpan.Zero);

    [Fact]
    public void NewWordsAreAddedAndCounted() {
      var lists = new WordLists();
      lists.Protect("zorbit", WordSource.Auto, _start);
      lists.Learn("blorp", Language.English, WordSource.Auto, _start);

      WordImportResult result = lists.Import(
          new WordListsDocument(
              [Protected("Zorbit"), Protected("plumvex"), Protected("PLUMVEX,")],
              [Learned("blorp", Language.English), Learned("blorp", Language.Ukrainian)]),
          _now);

      Assert.Equal(new WordImportResult(Added: 2, Present: 3, NoRoom: 0), result);
      Assert.Contains("blorp", lists.LearnedIn(Language.Ukrainian));
      WordListsDocument after = lists.Snapshot();
      Assert.Equal(
          [
              new ProtectedWord("zorbit", WordSource.Auto, _start),
              new ProtectedWord("plumvex", WordSource.User, _now),
          ],
          after.Protected);
      Assert.Equal(
          [
              new LearnedWord("blorp", Language.English, WordSource.Auto, _start),
              new LearnedWord("blorp", Language.Ukrainian, WordSource.User, _now),
          ],
          after.Learned);
    }

    [Fact]
    public void FullListKeepsEveryEntry() {
      var lists = new WordLists();
      for (int i = 0; i < WordLists.Capacity - 1; i++) {
        lists.Protect("word" + i, WordSource.Auto, _start);
        lists.Learn("word" + i, Language.English, WordSource.Auto, _start);
      }

      WordListsDocument before = lists.Snapshot();

      WordImportResult result = lists.Import(
          new WordListsDocument(
              [Protected("zorbit"), Protected("plumvex"), Protected("word7")],
              [Learned("zorbit", Language.English), Learned("plumvex", Language.English)]),
          _now);

      Assert.Equal(new WordImportResult(Added: 2, Present: 1, NoRoom: 2), result);
      WordListsDocument after = lists.Snapshot();
      Assert.Empty(before.Protected.Except(after.Protected));
      Assert.Empty(before.Learned.Except(after.Learned));
      Assert.True(lists.IsProtected("zorbit"));
      Assert.False(lists.IsProtected("plumvex"));
      Assert.DoesNotContain("plumvex", lists.LearnedIn(Language.English));
    }

    [Fact]
    public void EngineReportsTheMergeAndTheChangeOnce() {
      var typist = new Typist();

      typist.Send(new WordListsImported(
          TimeSpan.FromSeconds(20), new WordListsDocument([Protected("zorbit")], [])));

      Assert.Equal(
          [new WordListsChanged(), new WordListsMerged(new WordImportResult(1, 0, 0))],
          typist.Actions);
    }

    [Fact]
    public void ImportThatAddsNothingChangesNothing() {
      var typist = new Typist();

      typist.Send(new WordListsImported(TimeSpan.FromSeconds(20), WordListsDocument.Empty));

      Assert.Equal([new WordListsMerged(new WordImportResult(0, 0, 0))], typist.Actions);
    }

    [Fact]
    public void ImportPrintsNoWords() {
      string text = new WordListsImported(
          TimeSpan.Zero,
          new WordListsDocument([Protected("zorbit")], [Learned("blorp", Language.English)]))
              .ToString();

      Assert.DoesNotContain("zorbit", text, StringComparison.Ordinal);
      Assert.DoesNotContain("blorp", text, StringComparison.Ordinal);
    }

    private static ProtectedWord Protected(string text) {
      return new ProtectedWord(text, WordSource.User, _start);
    }

    private static LearnedWord Learned(string text, Language language) {
      return new LearnedWord(text, language, WordSource.User, _start);
    }
  }
}
