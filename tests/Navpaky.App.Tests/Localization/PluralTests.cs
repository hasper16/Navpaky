using System.Globalization;
using Navpaky.App.Localization;
using Xunit;

namespace Navpaky.App.Tests.Localization {
  public sealed class PluralTests {
    private static readonly CultureInfo _english = new("en");

    public static TheoryData<int, string> Ukrainian => new() {
      { 0, "Many" }, { 1, "One" }, { 2, "Few" },
      { 3, "Few" }, { 4, "Few" }, { 5, "Many" },
      { 6, "Many" }, { 7, "Many" }, { 8, "Many" },
      { 9, "Many" }, { 10, "Many" }, { 11, "Many" },
      { 12, "Many" }, { 13, "Many" }, { 14, "Many" },
      { 15, "Many" }, { 16, "Many" }, { 17, "Many" },
      { 18, "Many" }, { 19, "Many" }, { 20, "Many" },
      { 21, "One" }, { 22, "Few" }, { 23, "Few" },
      { 24, "Few" }, { 25, "Many" }, { 101, "One" },
      { 111, "Many" }, { 121, "One" },
    };

    public static TheoryData<int> Counts =>
        [.. Enumerable.Range(0, 26).Append(101).Append(111).Append(121)];

    [Theory]
    [MemberData(nameof(Ukrainian))]
    public void UkrainianFollowsCldr(int count, string expected) {
      Assert.Equal(expected, Plural.Select(new CultureInfo("uk-UA"), count).ToString());
    }

    // The forms of 0, 1, 2, 4, 5, 11, 12, 21, 22, 25, 101, 112, 122 and 1,000,000, by CLDR:
    // o(ne), f(ew), m(any), x (other).
    [Theory]
    [InlineData("en", "xoxxxxxxxxxxxx")]
    [InlineData("de", "xoxxxxxxxxxxxx")]
    [InlineData("tr", "xoxxxxxxxxxxxx")]
    [InlineData("el", "xoxxxxxxxxxxxx")]
    [InlineData("bg", "xoxxxxxxxxxxxx")]
    [InlineData("kk", "xoxxxxxxxxxxxx")]
    [InlineData("es", "xoxxxxxxxxxxxm")]
    [InlineData("it", "xoxxxxxxxxxxxm")]
    [InlineData("fr", "ooxxxxxxxxxxxm")]
    [InlineData("pt", "ooxxxxxxxxxxxm")]
    [InlineData("cs", "xoffxxxxxxxxxx")]
    [InlineData("pl", "moffmmmmfmmmfm")]
    [InlineData("uk", "moffmmmofmomfm")]
    public void EveryLanguageFollowsCldr(string language, string forms) {
      long[] counts = [0, 1, 2, 4, 5, 11, 12, 21, 22, 25, 101, 112, 122, 1_000_000];

      Assert.Equal(forms, string.Concat(counts.Select(count =>
          Plural.Select(CultureInfo.GetCultureInfo(language), count) switch {
            PluralCategory.One => 'o',
            PluralCategory.Few => 'f',
            PluralCategory.Many => 'm',
            _ => 'x',
          })));
    }

    [Theory]
    [MemberData(nameof(Counts))]
    public void EnglishHasOneOnlyForOne(int count) {
      string expected = count == 1 ? "One" : "Other";

      Assert.Equal(expected, Plural.Select(_english, count).ToString());
    }

    [Theory]
    [InlineData("uk", 1, "Navpaky на паузі: залишилася 1 хвилина")]
    [InlineData("uk", 2, "Navpaky на паузі: залишилося 2 хвилини")]
    [InlineData("uk", 5, "Navpaky на паузі: залишилося 5 хвилин")]
    [InlineData("en", 1, "Navpaky is paused: 1 minute left")]
    [InlineData("en", 5, "Navpaky is paused: 5 minutes left")]
    public void PausedToolTipUsesThePluralForm(string language, int minutes, string expected) {
      string text = UiText.Plural(new CultureInfo(language), "TrayPausedMinutes", minutes);

      Assert.Equal(expected, text);
    }
  }
}
