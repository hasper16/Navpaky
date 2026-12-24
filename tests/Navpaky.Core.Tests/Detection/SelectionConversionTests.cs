using Navpaky.Core.Detection;
using Xunit;

namespace Navpaky.Core.Tests.Detection {
  // Design D4 of add-manual-correction: a selected text is read back to its keys in the current
  // Layout and rendered in another.
  public sealed class SelectionConversionTests {
    [Theory]
    [InlineData("ghbdtn vbh", "привет мир")]
    [InlineData("Ghbdtn", "Привет")]
    [InlineData("GHBDTN", "ПРИВЕТ")]
    [InlineData(";bdjq", "живой")]
    [InlineData("ckjdj 2024", "слово 2024")]
    [InlineData("€ghbdtn€", "€привет€")]
    public void TextTypedInEnglishReadsAsRussian(string selected, string converted) {
      Assert.Equal(
          converted,
          SelectionConversion.Convert(selected, KeyMapFixtures.EnglishUs, KeyMapFixtures.Russian));
    }

    [Fact]
    public void TextTypedInRussianReadsAsEnglish() {
      Assert.Equal(
          "hello world",
          SelectionConversion.Convert(
              "руддщ цщкдв", KeyMapFixtures.Russian, KeyMapFixtures.EnglishUs));
    }

    // Design D4 of support-altgr-and-dead-keys.
    [Theory]
    [InlineData("tal'a plimo", "talá plimo")]
    [InlineData("don't", "don´t")]
    [InlineData("[a 'a", "à á")]
    public void DeadKeyCombinesWithTheNextLetter(string selected, string converted) {
      Assert.Equal(
          converted,
          SelectionConversion.Convert(selected, KeyMapFixtures.EnglishUs, KeyMapFixtures.Spanish));
    }

    [Theory]
    [InlineData("don´t", "don't")]
    [InlineData("plimo´ talá", "plimo' tal'a")]
    public void AccentReadsAsTheKeyThatTypedIt(string selected, string converted) {
      Assert.Equal(
          converted,
          SelectionConversion.Convert(selected, KeyMapFixtures.Spanish, KeyMapFixtures.EnglishUs));
    }

    [Fact]
    public void LetterTheTargetLayoutHasNoKeyForStays() {
      Assert.Equal(
          "ыą",
          SelectionConversion.Convert("są", KeyMapFixtures.Polish, KeyMapFixtures.Russian));
    }

    [Fact]
    public void LetterThatStaysLeavesTheDeadKeysAroundIt() {
      Assert.Equal(
          "áąé",
          SelectionConversion.Convert("'aą'e", KeyMapFixtures.Polish, KeyMapFixtures.Spanish));
    }

    [Fact]
    public void UkrainianTargetTypesItsOwnLetters() {
      Assert.Equal(
          "привіт",
          SelectionConversion.Convert(
              "ghbdsn", KeyMapFixtures.EnglishUs, KeyMapFixtures.Ukrainian));
    }
  }
}
