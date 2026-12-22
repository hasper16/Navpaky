using System.Globalization;
using Navpaky.Core;
using Navpaky.Ui;
using Xunit;

namespace Navpaky.App.Tests.Localization {
  public sealed class UiCultureTests {
    [Theory]
    [InlineData("ru-RU", "uk")]
    [InlineData("uk-UA", "uk")]
    [InlineData("en-GB", "en")]
    [InlineData("de-DE", "de")]
    [InlineData("de-AT", "de")]
    [InlineData("pl-PL", "pl")]
    [InlineData("es-MX", "es")]
    [InlineData("fr-CA", "fr")]
    [InlineData("kk-KZ", "kk")]
    [InlineData("cs-CZ", "cs")]
    [InlineData("it-CH", "it")]
    [InlineData("pt-BR", "pt")]
    [InlineData("pt-PT", "pt")]
    [InlineData("tr-TR", "tr")]
    [InlineData("el-GR", "el")]
    [InlineData("bg-BG", "bg")]
    [InlineData("be-BY", "en")]
    [InlineData("nl-NL", "en")]
    [InlineData("", "en")]
    public void SystemFollowsWindowsWhenTheInterfaceHasItsLanguage(
        string windows, string expected) {
      CultureInfo culture = UiCulture.For(UiLanguage.System, new CultureInfo(windows));

      Assert.Equal(expected, culture.Name);
    }

    [Fact]
    public void ChoiceOverridesWindows() {
      Assert.All(UiCulture.Languages, language => Assert.Equal(
          language.Culture, UiCulture.For(language.Choice, new CultureInfo("de-DE"))));
    }

    [Fact]
    public void EveryLanguageIsListedOnce() {
      Assert.Equal(
          Enum.GetValues<UiLanguage>().Where(choice => choice != UiLanguage.System),
          UiCulture.Languages.Select(language => language.Choice).Order());
    }

    // Each under the name its own speakers use, so nobody has to read a foreign interface.
    [Fact]
    public void OwnNamesAreTheLanguagesOwn() {
      Assert.All(UiCulture.Languages, language => Assert.StartsWith(
          language.Culture.NativeName[..4], language.OwnName, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void SettingsFollowWindowsByDefault() {
      Assert.Equal(UiLanguage.System, new Settings().UiLanguage);
    }
  }
}
