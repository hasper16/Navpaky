using System.Globalization;
using Navpaky.App.ViewModels;
using Navpaky.Core;
using Navpaky.Core.Languages;
using Navpaky.Core.Words;
using Xunit;

namespace Navpaky.App.Tests.ViewModels {
  public sealed class WordsViewModelTests {
    private static readonly TimeSpan _now = TimeSpan.FromSeconds(42);
    private static readonly DateTimeOffset _used = new(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly List<WordListEdited> _edits = [];
    private readonly WordsViewModel _model;

    public WordsViewModelTests() {
      _model = new WordsViewModel(_edits.Add, () => _now);
    }

    [Fact]
    public void ShowsTheListsSortedFromTheEngine() {
      _model.Show(new WordListsDocument(
          [
              new ProtectedWord("zulk", WordSource.User, _used),
              new ProtectedWord("brix", WordSource.Auto, _used),
          ],
          [new LearnedWord("кринжик", Language.Russian, WordSource.User, _used)]));

      Assert.Equal(["brix", "zulk"], _model.Protected);
      LearnedEntry learned = Assert.Single(_model.Learned);
      Assert.Equal(("кринжик", Language.Russian), (learned.Text, learned.Language));
    }

    [Fact]
    public void SearchMatchesAnyPartOfAWordInBothLists() {
      _model.Show(new WordListsDocument(
          [Protected("zorbit"), Protected("ntcn")],
          [
              new LearnedWord("orbix", Language.English, WordSource.User, _used),
              new LearnedWord("плюмбус", Language.Russian, WordSource.User, _used),
          ]));

      _model.Search = " ORB";

      Assert.Equal(["zorbit"], _model.Protected);
      Assert.Equal(["orbix"], _model.Learned.Select(word => word.Text));
      Assert.Equal((string.Empty, string.Empty), (_model.ProtectedNote, _model.LearnedNote));
    }

    [Fact]
    public void SearchStaysWhenTheListsChange() {
      _model.Search = "orb";

      _model.Show(new WordListsDocument([Protected("zorbit"), Protected("ntcn")], []));

      Assert.Equal(["zorbit"], _model.Protected);
    }

    [Fact]
    public void SearchWithoutAMatchSaysSo() {
      _model.Show(new WordListsDocument([Protected("ntcn")], []));

      Assert.Equal(string.Empty, _model.LearnedNote);
      _model.Search = "orb";

      Assert.Equal(Strings.WordsNothingFound, _model.ProtectedNote);
    }

    [Fact]
    public void LongListShowsItsStartAndHowManyMore() {
      _model.Show(new WordListsDocument(
          [.. Enumerable.Range(0, 10_000).Select(i => Protected($"word{i:D4}"))], []));

      Assert.Equal(100, _model.Protected.Count);
      Assert.Equal("word0000", _model.Protected[0]);
      Assert.Equal(
          UiText.Plural(CultureInfo.GetCultureInfo("en"), "WordsMore", 9_900),
          _model.ProtectedNote);

      _model.Search = "word999";
      Assert.Equal(10, _model.Protected.Count);
      Assert.Equal(string.Empty, _model.ProtectedNote);
    }

    [Fact]
    public void AddingAProtectedWordAsksTheEngine() {
      Assert.True(_model.AddProtected("  vexo "));

      WordListEdited edit = Assert.Single(_edits);
      Assert.Equal(WordListEdited.Protect(_now, "vexo"), edit);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("two words")]
    public void AWordWithASpaceOrNothingIsRefused(string text) {
      Assert.False(_model.AddProtected(text));
      Assert.False(_model.AddLearned(text, Language.English));

      Assert.Empty(_edits);
    }

    [Fact]
    public void RemovingAProtectedWordAsksTheEngine() {
      _model.RemoveProtected("vexo");

      Assert.Equal(WordListEdited.Unprotect(_now, "vexo"), Assert.Single(_edits));
    }

    [Fact]
    public void AddingAndRemovingALearnedWordAskTheEngine() {
      _model.AddLearned("плюмбус", Language.Ukrainian);
      _model.RemoveLearned(new LearnedEntry("плюмбус", Language.Ukrainian));

      WordListEdited[] expected = [
          WordListEdited.Learn(_now, "плюмбус", Language.Ukrainian),
          WordListEdited.Unlearn(_now, "плюмбус", Language.Ukrainian)];
      Assert.Equal(expected, _edits);
    }

    private static ProtectedWord Protected(string text) {
      return new ProtectedWord(text, WordSource.User, _used);
    }
  }
}
