using System.Globalization;
using System.Text.Json;
using Navpaky.Core.Detection;
using Navpaky.Core.Languages;
using Xunit;

namespace Navpaky.Core.Tests {
  // Turkish pairs "i" with "İ" and "ı" with "I", which breaks code that compares or changes case
  // by the user's culture (design D6 of add-interface-languages).
  public sealed class TurkishWindowsTests : IDisposable {
    private readonly CultureInfo _culture = CultureInfo.CurrentCulture;

    public TurkishWindowsTests() {
      CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
    }

    public void Dispose() {
      CultureInfo.CurrentCulture = _culture;
    }

    [Fact(
        Skip = Only.CultureData,
        SkipUnless = nameof(Only.WithCultures),
        SkipType = typeof(Only))]
    public void SettingsReadAndWriteTheSame() {
      var settings = new Settings(
          UiLanguage: UiLanguage.Italian, Sensitivity: Sensitivity.Cautious);

      string json = JsonSerializer.Serialize(settings, SettingsJsonContext.Default.Settings);

      Assert.Contains("\"interfaceLanguage\": \"it\"", json, StringComparison.Ordinal);
      Assert.Contains("\"sensitivity\": \"cautious\"", json, StringComparison.Ordinal);
      Assert.Equal(
          settings, JsonSerializer.Deserialize(json, SettingsJsonContext.Default.Settings));
    }

    [Fact(
        Skip = Only.CultureData,
        SkipUnless = nameof(Only.WithCultures),
        SkipType = typeof(Only))]
    public void AWordInCapitalsIsTheSameWord() {
      Assert.Equal("zibrit", WordNormaliser.Normalise("ZIBRIT"));
    }

    [Fact(
        Skip = Only.CultureData,
        SkipUnless = nameof(Only.WithCultures),
        SkipType = typeof(Only))]
    public void LanguageProfilesLoad() {
      Assert.NotEmpty(LanguageSet.Bundled(_ => { }).LoadAll());
    }
  }
}
