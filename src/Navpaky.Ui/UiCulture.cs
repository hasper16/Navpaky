using System.Globalization;
using Navpaky.Core;

namespace Navpaky.Ui {
  // The one list of interface languages, and the culture for the user's choice (design D1 of
  // add-interface-languages).
  internal static class UiCulture {
    // As the user sees them: English and Ukrainian, then the rest by own name.
    public static IReadOnlyList<InterfaceLanguage> Languages { get; } = [
        Language(UiLanguage.English, "en", "English"),
        Language(UiLanguage.Ukrainian, "uk", "Українська"),
        Language(UiLanguage.Czech, "cs", "Čeština"),
        Language(UiLanguage.German, "de", "Deutsch"),
        Language(UiLanguage.Spanish, "es", "Español"),
        Language(UiLanguage.French, "fr", "Français"),
        Language(UiLanguage.Italian, "it", "Italiano"),
        Language(UiLanguage.Polish, "pl", "Polski"),
        Language(UiLanguage.Portuguese, "pt", "Português"),
        Language(UiLanguage.Turkish, "tr", "Türkçe"),
        Language(UiLanguage.Greek, "el", "Ελληνικά"),
        Language(UiLanguage.Bulgarian, "bg", "Български"),
        Language(UiLanguage.Kazakh, "kk", "Қазақ тілі"),
    ];

    public static IReadOnlyList<CultureInfo> All { get; } =
        [.. Languages.Select(language => language.Culture)];

    public static CultureInfo For(UiLanguage choice, CultureInfo windows) {
      if (choice != UiLanguage.System) {
        return Languages.Single(language => language.Choice == choice).Culture;
      }

      // The interface has no Russian; Russian Windows gets the Ukrainian one (owner decision).
      string wanted = windows.TwoLetterISOLanguageName is "ru"
          ? "uk"
          : windows.TwoLetterISOLanguageName;
      return All.FirstOrDefault(culture => culture.Name == wanted) ?? All[0];
    }

    private static InterfaceLanguage Language(UiLanguage choice, string culture, string ownName) {
      return new InterfaceLanguage(choice, CultureInfo.GetCultureInfo(culture), ownName);
    }
  }
}
