using Xunit;

namespace Navpaky.DesktopChecks.Tests {
  // Invented texts; the answer names a place and a kind, never a character.
  public sealed class TextDifferenceTests {
    [Theory]
    [InlineData("qwer ", "qwer ", "")]
    [InlineData(null, "qwer ", "no text was read")]
    [InlineData("qwe", "qwer ", "the text ends before character 4")]
    [InlineData("qwez ", "qwer ", "character 4 is something else")]
    [InlineData("qwee ", "qwer ", "character 4 is the expected one before it")]
    [InlineData("qer ", "qwer ", "character 2 is the next expected one")]
    [InlineData("qwt  ", "qwtr ", "character 4 is a space and the next expected one")]
    [InlineData("q er ", "qwer ", "character 2 is a space")]
    [InlineData("qweR ", "qwer ", "character 4 is the expected letter in another form")]
    [InlineData("qw\u00E9r ", "qwer ", "character 3 is the expected letter in another form")]
    [InlineData("qw\u03C3 ", "qw\u03C2 ", "character 3 is the expected letter in another form")]
    [InlineData("qwer x", "qwer ", "character 6 is something else, after the expected end")]
    [InlineData("qw\uD800r ", "qwer ", "character 3 is something else")]
    public void ItSaysWhereTheTextsPartAndHow(string? text, string expected, string answer) {
      Assert.Equal(answer, TextDifference.Between(text, expected));
    }
  }
}
