using System.Globalization;

namespace Navpaky.App.Localization {
  // CLDR plural rules for whole numbers in the interface languages (design D4 of
  // add-interface-languages). A language not named here has one form for 1 and one for the rest.
  internal static class Plural {
    public static PluralCategory Select(CultureInfo culture, long count) {
      long number = Math.Abs(count);
      return culture.TwoLetterISOLanguageName switch {
        "uk" => Slavic(number, isOne: number % 10 == 1 && number % 100 != 11),
        "pl" => Slavic(number, isOne: number == 1),
        "cs" => Czech(number),
        "fr" or "pt" => Romance(number, isOne: number <= 1),
        "es" or "it" => Romance(number, isOne: number == 1),
        _ => number == 1 ? PluralCategory.One : PluralCategory.Other,
      };
    }

    private static PluralCategory Slavic(long number, bool isOne) {
      if (isOne) {
        return PluralCategory.One;
      }

      return number % 10 is >= 2 and <= 4 && number % 100 is < 12 or > 14
          ? PluralCategory.Few
          : PluralCategory.Many;
    }

    private static PluralCategory Czech(long number) {
      return number switch {
        1 => PluralCategory.One,
        >= 2 and <= 4 => PluralCategory.Few,
        _ => PluralCategory.Other,
      };
    }

    // A whole number of millions takes "de" or "di" before the noun.
    private static PluralCategory Romance(long number, bool isOne) {
      if (isOne) {
        return PluralCategory.One;
      }

      return number != 0 && number % 1_000_000 == 0 ? PluralCategory.Many : PluralCategory.Other;
    }
  }
}
