using Navpaky.Core;
using Navpaky.Core.Detection;
using Navpaky.Core.Languages;
using Xunit;

namespace Navpaky.DesktopChecks.Tests {
  public sealed class WordFinderTests {
    private static readonly LayoutId _belarusian = new(0x00000423);
    private static readonly LayoutId _armenian = new(0x0002042B);
    private static readonly LayoutId _polish = new(0x00000415);
    private static readonly LayoutId _mnemonic = new(0x00020419);

    public static TheoryData<uint, uint> Pairs { get; } =
        new(TypingLanguages.All.Select(pair => (pair.Layout.Value, pair.Beside.Value)));

    [Fact]
    public void EveryNewLanguageIsThereOnce() {
      LayoutId[] layouts = [.. TypingLanguages.All.Select(pair => pair.Layout)];

      Assert.Equal(19, layouts.Select(FixtureLayouts.Languages.LanguageOf).Distinct().Count());
      Assert.Equal(19, layouts.Length);
    }

    [Theory]
    [MemberData(nameof(Pairs))]
    public void EachLanguageHasAWordInBothDirections(uint klid, uint besideKlid) {
      (LayoutId layout, LayoutId beside) = (new(klid), new(besideKlid));
      WordFinder finder = Finder(layout);

      WrongWord there = finder.Corrected(beside, layout);
      WrongWord back = finder.Corrected(layout, beside);

      Assert.NotEqual(there.Typed, there.Corrected);
      Assert.NotEqual(back.Typed, back.Corrected);
      Assert.NotEqual(there.Typed, back.Typed);
    }

    [Fact]
    public void NoWordIsTakenTwiceInARun() {
      var used = new HashSet<string>();
      LayoutsInstalledChanged installed = FixtureLayouts.With(_polish);

      string[] typed = [.. Enumerable.Range(0, 6).Select(_ =>
          new WordFinder(FixtureLayouts.Languages, installed, used)
              .Corrected(_polish, FixtureLayouts.Russian).Typed)];

      Assert.Equal(6, typed.Distinct().Count());
    }

    [Fact]
    public void AnArmenianWordCanBeginOnTheNumberRow() {
      WrongWord word = Finder(_armenian).Corrected(
          FixtureLayouts.English, _armenian, TypingLanguages.IsOnNumberRow);

      Assert.True(char.IsDigit(word.Typed[0]));
    }

    [Fact]
    public void PolishWordsWithAltGrStay() {
      WordFinder finder = Finder(_polish);

      Assert.True(finder.Kept(_polish, keys => keys[^1].AltGr).Keys[^1].AltGr);
      Assert.True(finder.Kept(_polish, keys => keys[0].AltGr).Keys[0].AltGr);
    }

    [Fact]
    public void AnEnglishWordCanEndInADeadKeyOfTheMnemonicLayout() {
      WrongWord word = Finder(_mnemonic).EndingInDeadKey(
          _mnemonic, FixtureLayouts.English, "world");

      Assert.EndsWith("s", word.Corrected, StringComparison.Ordinal);
    }

    [Fact]
    public void ARareUkrainianWordIsLearnedFromTheHotkey() {
      WrongWord word = Finder(_belarusian).Learned(
          FixtureLayouts.Russian, FixtureLayouts.UkrainianEnhanced);

      Assert.NotEqual(word.Typed, word.Corrected);
    }

    private static WordFinder Finder(params LayoutId[] more) {
      return new WordFinder(FixtureLayouts.Languages, FixtureLayouts.With(more), []);
    }
  }
}
