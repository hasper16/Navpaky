using Navpaky.Core.Languages;
using Xunit;

namespace Navpaky.Core.Tests.Languages {
  public sealed class WordNormaliserTests {
    [Theory]
    [InlineData("Zorbit", "zorbit")]
    [InlineData("КРЫВАЛ", "крывал")]
    [InlineData("ҐАРНИК", "ґарник")]
    public void FoldsCase(string word, string expected) {
      Assert.Equal(expected, WordNormaliser.Normalise(word));
    }

    [Theory]
    [InlineData("тёпс", "тепс")]
    [InlineData("ЁЖИК", "ежик")]
    public void TreatsYoAsYe(string word, string expected) {
      Assert.Equal(expected, WordNormaliser.Normalise(word));
    }

    [Theory]
    [InlineData("м’ярк")]
    [InlineData("мʼярк")]
    [InlineData("м'ярк")]
    public void UnifiesApostropheVariants(string word) {
      Assert.Equal("м'ярк", WordNormaliser.Normalise(word));
    }

    // "Երևան" and "ինչու" come from the spec; the rest is invented.
    [Theory]
    [InlineData("ЍЗОР", "изор")]
    [InlineData("ԵՐԵՎԱՆ", "երեվան")]
    [InlineData("Երևան", "երեվան")]
    [InlineData("զորեւ", "զորեվ")]
    [InlineData("ինչո՞ւ", "ինչու")]
    [InlineData("զո՛րի՜ն", "զորին")]
    [InlineData("ג׳ום", "ג'ום")]
    public void UnifiesSpellingsOfOneWord(string word, string expected) {
      Assert.Equal(expected, WordNormaliser.Normalise(word));
    }

    // The words of the first four lines come from the spec; the others are invented.
    [Theory]
    [InlineData(Language.Turkish, "IŞIK", "ışık")]
    [InlineData(Language.Greek, "ΛΟΓΟΣ", "λογοσ")]
    [InlineData(Language.Greek, "λόγος", "λογοσ")]
    [InlineData(Language.German, "Straße", "strasse")]
    [InlineData(Language.Turkish, "ZİLOK", "zilok")]
    [InlineData(Language.Greek, "ζοΐρϋ", "ζοιρυ")]
    [InlineData(Language.German, "ZOẞ", "zoss")]
    [InlineData(Language.French, "ZŒPÆ", "zoepae")]
    [InlineData(Language.Romanian, "ŞOŢ", "șoț")]
    [InlineData(Language.English, "ZIB", "zib")]
    [InlineData(Language.Spanish, "ZOÑÁ", "zoñá")]
    public void FollowsTheLettersOfTheLanguage(Language language, string word, string expected) {
      Assert.Equal(expected, WordNormaliser.Normalise(word, language));
    }

    [Fact]
    public void LeavesOtherLettersAlone() {
      Assert.Equal("ї-ґє", WordNormaliser.Normalise("Ї-Ґє"));
    }
  }
}
