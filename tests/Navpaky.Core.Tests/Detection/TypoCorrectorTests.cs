using System.Collections.Frozen;
using Navpaky.Core.Detection;
using Navpaky.Core.Languages;
using Xunit;

namespace Navpaky.Core.Tests.Detection {
  // Real words, because the rules ask the bundled word lists.
  public sealed class TypoCorrectorTests {
    private const TypoKinds _all = TypoKinds.SwappedLetters | TypoKinds.NeighbouringKey
        | TypoKinds.UkrainianEAndY;

    private static readonly TypoCorrector _typos = Of("00000409", "00000419", "00020422");

    [Theory]
    [InlineData("00000409", "wrold", "world")]
    [InlineData("00020422", "слвоо", "слово")]
    [InlineData("00000419", "зелёынй", "зелёный")]
    public void SwappedLettersAreCorrectedInTheTypedText(
        string klid, string typed, string expected) {
      Assert.Equal(expected, Correct(klid, typed, TypoKinds.SwappedLetters));
      Assert.Null(Correct(klid, typed, TypoKinds.None));
      Assert.Null(Correct(klid, typed, _all & ~TypoKinds.SwappedLetters));
    }

    [Theory]
    [InlineData("00000409", "wprld", "world")]
    [InlineData("00020422", "слрво", "слово")]
    public void ALetterOfANeighbouringKeyIsCorrected(string klid, string typed, string expected) {
      Assert.Equal(expected, Correct(klid, typed, TypoKinds.NeighbouringKey));
      Assert.Null(Correct(klid, typed, _all & ~TypoKinds.NeighbouringKey));
    }

    [Theory]
    [InlineData("wgrld")]
    [InlineData("worls")]
    public void AFarKeyOrTheLastTwoLettersAreNot(string typed) {
      Assert.Null(Correct("00000409", typed, TypoKinds.NeighbouringKey));
    }

    [Fact]
    public void UkrainianEAndYAreCorrectedOutsideTheEnding() {
      Assert.Equal("великий", Correct("00020422", "виликий", TypoKinds.UkrainianEAndY));
      Assert.Null(Correct("00020422", "великей", TypoKinds.UkrainianEAndY));
      Assert.Null(Correct("00020422", "виликий", _all & ~TypoKinds.UkrainianEAndY));
    }

    [Fact]
    public void RussianHasSwappedLettersOnly() {
      Assert.Null(Correct("00000419", "слрво", _all));
      Assert.Null(Correct("00000419", "вилекий", _all));
    }

    [Theory]
    [InlineData("0002040D", "שלמו")]
    [InlineData("00010437", "სიტვყა")]
    public void HebrewAndGeorgianAreLeftOut(string klid, string typed) {
      Assert.Null(Of(klid).Correct(typed, KeyMapFixtures.Id(klid), _all));
    }

    [Theory]
    [InlineData("wrold,", "world,")]
    [InlineData("\"wrold\"!", "\"world\"!")]
    [InlineData("(wrold)", "(world)")]
    [InlineData("wrold:", "world:")]
    [InlineData("wrold...", "world...")]
    public void PunctuationAtTheEdgesStays(string typed, string expected) {
      Assert.Equal(expected, Correct("00000409", typed, _all));
    }

    [Theory]
    [InlineData("Wrold")]
    [InlineData("WROLD")]
    [InlineData("wrolD")]
    [InlineData("#wrold")]
    [InlineData("@wrold")]
    [InlineData("/wrold")]
    [InlineData("wrold/")]
    [InlineData(".wrold")]
    [InlineData("-wrold")]
    [InlineData("wrold()")]
    [InlineData("wrold:)")]
    [InlineData("{wrold}")]
    [InlineData("$wrold")]
    [InlineData("wrold=")]
    [InlineData("wrold*")]
    [InlineData("my_wrold")]
    [InlineData("wrold2")]
    [InlineData("wrold's")]
    [InlineData("the-wrold")]
    [InlineData("teh")]
    [InlineData("слвоо")]
    [InlineData("...")]
    [InlineData("")]
    public void OtherTextStaysAsTyped(string typed) {
      Assert.Null(Correct("00000409", typed, _all));
    }

    [Theory]
    [InlineData("зв'язко", "зв'язок")]
    [InlineData("зв’язко", "зв’язок")]
    public void AnApostropheInsideAUkrainianWordStays(string typed, string expected) {
      Assert.Equal(expected, Correct("00020422", typed, TypoKinds.SwappedLetters));
    }

    [Fact]
    public void AGreekWordEndsInItsOwnSigma() {
      const string greek = "00000408";

      Assert.Equal(
          "κόσμος",
          Of(greek).Correct("κόσμσο", KeyMapFixtures.Id(greek), TypoKinds.SwappedLetters));
    }

    // The Ukrainian Layout lacks "ы", so it doesn't type all of Russian.
    [Fact]
    public void AWordOfAnotherActiveLanguageIsKnown() {
      (string typed, string alone) = RussianWordThatLooksLikeAUkrainianTypo();

      Assert.NotEqual(typed, alone);
      Assert.Null(Correct("00020422", typed, _all));
    }

    [Fact]
    public void AnEnglishWordIsKnownWithoutAnEnglishLayout() {
      const string german = "00000407";
      LanguageProfile profile = Profile(Language.German);
      DetectionLayout[] layouts = [new(KeyMapFixtures.Load(german), profile)];
      var without = new TypoCorrector(layouts);
      var with = new TypoCorrector(layouts, DetectionWorld.English);
      LayoutId layout = KeyMapFixtures.Id(german);
      string typed = DetectionWorld.English.CommonWordRanks.Keys.First(word =>
          without.Correct(word, layout, TypoKinds.SwappedLetters) is not null);

      Assert.Null(with.Correct(typed, layout, TypoKinds.SwappedLetters));
    }

    [Fact]
    public void ALearnedWordIsKnown() {
      var typos = new TypoCorrector([new DetectionLayout(
          KeyMapFixtures.EnglishUs, DetectionWorld.English, new HashSet<string> { "wrold" })]);

      Assert.Null(typos.Correct("wrold", KeyMapFixtures.EnglishUs.Layout, _all));
    }

    // Invented words with chosen ranks.
    [Theory]
    [InlineData(100, 999, null)]
    [InlineData(100, 1_000, "bacd")]
    [InlineData(3, 499, null)]
    [InlineData(3, 500, "bacd")]
    [InlineData(19_999, 199_990, "bacd")]
    [InlineData(20_000, 200_000, null)]
    public void TheBestWordMustBeCommonAndClear(int best, int next, string? expected) {
      TypoCorrector typos = WithWords(("bacd", best), ("abdc", next));

      Assert.Equal(
          expected,
          typos.Correct("abcd", KeyMapFixtures.EnglishUs.Layout, TypoKinds.SwappedLetters));
    }

    [Theory]
    [InlineData(4_999, "sbcdf")]
    [InlineData(5_000, null)]
    public void ANeighbouringKeyNeedsAMoreCommonWord(int rank, string? expected) {
      Assert.Equal(
          expected,
          WithWords(("sbcdf", rank)).Correct(
              "abcdf", KeyMapFixtures.EnglishUs.Layout, TypoKinds.NeighbouringKey));
    }

    [Fact]
    public void AUkrainianLetterOfANeighbouringKeyNeedsTheOnlyWord() {
      TypoCorrector one = WithUkrainianWords(("фіваа", 10));
      TypoCorrector two = WithUkrainianWords(("фіваа", 10), ("іфваа", 4_000), ("івваа", 4_000));
      LayoutId layout = KeyMapFixtures.Ukrainian.Layout;

      Assert.Equal("фіваа", one.Correct("ііваа", layout, TypoKinds.NeighbouringKey));
      Assert.Null(two.Correct("ііваа", layout, TypoKinds.NeighbouringKey));
    }

    [Fact]
    public void KindsThatDisagreeChangeNothing() {
      TypoCorrector typos = WithWords(("bacdf", 10), ("sbcdf", 10));
      LayoutId layout = KeyMapFixtures.EnglishUs.Layout;

      Assert.Equal("bacdf", typos.Correct("abcdf", layout, TypoKinds.SwappedLetters));
      Assert.Equal("sbcdf", typos.Correct("abcdf", layout, TypoKinds.NeighbouringKey));
      Assert.Null(typos.Correct("abcdf", layout, _all));
    }

    // A key held down can fill a Word with thousands of letters, and Space waits for the answer.
    [Fact]
    public void AVeryLongWordIsNotSearched() {
      string held = new('a', 20_000);
      long before = GC.GetAllocatedBytesForCurrentThread();

      Assert.Null(_typos.Correct(held, KeyMapFixtures.EnglishUs.Layout, _all));

      Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, 1_000_000);
    }

    // The search gives up beyond 40 letters.
    [Fact]
    public void EveryListedWordIsShortEnoughToBeFound() {
      int longest = DetectionWorld.Bundled.LoadAll()
          .Max(profile => profile.CommonWordRanks.Keys.Max(word => word.Length));

      Assert.InRange(longest, 1, 40);
    }

    [Theory]
    [InlineData("the", true)]
    [InlineData("The", true)]
    [InlineData("the,", true)]
    [InlineData("a", true)]
    [InlineData("x", false)]
    [InlineData("wrold", false)]
    [InlineData("—", false)]
    [InlineData("", false)]
    public void ACommonWordShowsTheLanguage(string typed, bool expected) {
      Assert.Equal(expected, _typos.IsCommonWord(typed, KeyMapFixtures.EnglishUs.Layout));
    }

    [Theory]
    [InlineData(4_999, true)]
    [InlineData(5_000, false)]
    public void OnlyTheMostCommonWordsCount(int rank, bool expected) {
      Assert.Equal(
          expected,
          WithWords(("bacd", rank)).IsCommonWord("bacd", KeyMapFixtures.EnglishUs.Layout));
    }

    [Fact]
    public void ALayoutWithoutAProfileHasNoTypos() {
      LayoutId polish = KeyMapFixtures.Polish.Layout;

      Assert.Null(_typos.Correct("wrold", polish, _all));
      Assert.False(_typos.IsCommonWord("the", polish));
    }

    private static string? Correct(string klid, string typed, TypoKinds kinds) {
      return _typos.Correct(typed, KeyMapFixtures.Id(klid), kinds);
    }

    private static (string Typed, string Alone) RussianWordThatLooksLikeAUkrainianTypo() {
      TypoCorrector alone = Of("00020422");
      LayoutId ukrainian = KeyMapFixtures.Id("00020422");
      return DetectionWorld.Russian.CommonWordRanks.Keys
          .Select(word => (word, alone.Correct(word, ukrainian, TypoKinds.SwappedLetters)))
          .First(pair => pair.Item2 is not null)!;
    }

    private static LanguageProfile Profile(Language language) {
      return DetectionWorld.Bundled.LoadAll().Single(profile => profile.Language == language);
    }

    private static TypoCorrector Of(params string[] klids) {
      return new TypoCorrector(klids.Select(klid => new DetectionLayout(
          KeyMapFixtures.Load(klid),
          DetectionWorld.Bundled.ProfileFor(KeyMapFixtures.Id(klid))!)));
    }

    private static TypoCorrector WithUkrainianWords(params (string Word, int Rank)[] words) {
      return WithWords(DetectionWorld.Ukrainian, KeyMapFixtures.Ukrainian, words);
    }

    private static TypoCorrector WithWords(params (string Word, int Rank)[] words) {
      return WithWords(DetectionWorld.English, KeyMapFixtures.EnglishUs, words);
    }

    private static TypoCorrector WithWords(
        LanguageProfile of, KeyMap keyMap, (string Word, int Rank)[] words) {
      var profile = new LanguageProfile(
          of.Language, of.DisplayName, of.LayoutIds, of.Alphabet, of.Words1, of.Words2,
          words.ToFrozenDictionary(word => word.Word, word => word.Rank), of.Bigrams, of.Trigrams);
      return new TypoCorrector([new DetectionLayout(keyMap, profile)]);
    }
  }
}
