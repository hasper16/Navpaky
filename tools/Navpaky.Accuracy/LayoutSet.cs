using Navpaky.Core.Languages;

namespace Navpaky.Accuracy {
  /// <summary>
  /// Holds Layouts that are active together in one measurement (design D3 of
  /// add-typing-languages).
  /// </summary>
  /// <param name="Name">The name to print and to pick the set by.</param>
  /// <param name="Layouts">The Layouts, each with the Language typed in it.</param>
  /// <param name="LimitsCorrections">
  /// <see langword="true" /> if the share of corrected wrong-layout Words has a limit; otherwise,
  /// <see langword="false" />, for sets whose Languages share a script: there the typed text is
  /// often a word itself.
  /// </param>
  internal sealed record LayoutSet(
      string Name, IReadOnlyList<SetLayout> Layouts, bool LimitsCorrections) {
    // Spec: at most 0.5% false corrections and at least 95% corrections under Balanced.
    private const double _maxFalseCorrectionRate = 0.005;
    private const double _minCorrectionRate = 0.95;

    // Owner's exception (spec: Measured accuracy). These Layouts type accents with AltGr, where
    // the other Layout has nothing, so a short Word before such a letter is never confirmed.
    private static readonly Dictionary<string, double> _ownCorrectionFloors = new() {
      ["uk+pl"] = 0.941,
      ["ru+cs(00020405)"] = 0.932,
      ["ru+ro(00020418)"] = 0.946,
    };

    private static readonly Dictionary<string, SetLayout> _defaults = new() {
      ["en"] = new(Language.English, "en", "00000409"),
      ["ru"] = new(Language.Russian, "ru", "00000419"),
      ["uk"] = new(Language.Ukrainian, "uk", "00020422"),
      ["be"] = new(Language.Belarusian, "be", "00000423"),
      ["bg"] = new(Language.Bulgarian, "bg", "00030402"),
      ["kk"] = new(Language.Kazakh, "kk", "0000043F"),
      ["ka"] = new(Language.Georgian, "ka", "00010437"),
      ["hy"] = new(Language.Armenian, "hy", "0002042B"),
      ["he"] = new(Language.Hebrew, "he", "0002040D"),
      ["pl"] = new(Language.Polish, "pl", "00000415"),
      ["cs"] = new(Language.Czech, "cs", "00000405"),
      ["el"] = new(Language.Greek, "el", "00000408"),
      ["de"] = new(Language.German, "de", "00000407"),
      ["es"] = new(Language.Spanish, "es", "0000040A"),
      ["fr"] = new(Language.French, "fr", "0000040C"),
      ["it"] = new(Language.Italian, "it", "00000410"),
      ["pt"] = new(Language.Portuguese, "pt", "00000816"),
      ["tr"] = new(Language.Turkish, "tr", "0000041F"),
      ["sk"] = new(Language.Slovak, "sk", "0000041B"),
      ["hu"] = new(Language.Hungarian, "hu", "0000040E"),
      ["ro"] = new(Language.Romanian, "ro", "00010418"),
      ["lt"] = new(Language.Lithuanian, "lt", "00010427"),
    };

    private static readonly string[] _latin = ["pl", "cs", "de", "es", "fr", "it", "pt", "tr",
        "sk", "hu", "ro", "lt"];

    /// <summary>
    /// Gets the set that every version has measured: English (US), Russian and Ukrainian
    /// (Enhanced), which types the Ukrainian apostrophe.
    /// </summary>
    public static LayoutSet Baseline { get; } = Of(true, "en", "ru", "uk");

    /// <summary>
    /// Gets the codes of all Languages.
    /// </summary>
    public static IEnumerable<string> Codes => _defaults.Keys;

    /// <summary>
    /// Gets the other sets: each Layout of each further Language with a Language of another script,
    /// and Languages that people have installed together.
    /// </summary>
    public static IReadOnlyList<LayoutSet> Others { get; } = [
        .. new[] { "be", "bg", "kk", "ka", "hy", "he" }.Select(code => Of(true, "en", code)),
        Of(true, "en", "el"),
        .. _latin.Select(code => Of(true, "ru", code)),
        .. _latin.Select(code => Of(true, "uk", code)),
        .. _latin.Select(code => Of(false, "en", code)),
        Variant("bg", "00000402"), Variant("bg", "00020402"), Variant("bg", "00040402"),
        Variant("ka", "00000437"), Variant("ka", "00020437"), Variant("ka", "00030437"),
        Variant("hy", "0003042B"), Variant("hy", "0000042B"), Variant("hy", "0001042B"),
        Variant("he", "0000040D"), Variant("he", "0003040D"),
        Variant("ru", "00020419"),
        Variant("el", "00010408"), Variant("el", "00020408"), Variant("el", "00060408"),
        Variant("pl", "00010415", "ru"),
        Variant("cs", "00010405", "ru"), Variant("cs", "00020405", "ru"),
        Variant("de", "00010407", "ru"), Variant("de", "00020407", "ru"),
        Variant("de", "00030407", "ru"), Variant("de", "00000807", "ru"),
        Variant("es", "0001040A", "ru"), Variant("es", "0000080A", "ru"),
        Variant("fr", "0001040C", "ru"), Variant("fr", "0002040C", "ru"),
        Variant("fr", "0000080C", "ru"), Variant("fr", "0001080C", "ru"),
        Variant("fr", "0000100C", "ru"), Variant("fr", "00000C0C", "ru"),
        Variant("fr", "00001009", "ru"), Variant("fr", "00011009", "ru"),
        Variant("it", "00010410", "ru"),
        Variant("pt", "00000416", "ru"), Variant("pt", "00010416", "ru"),
        Variant("tr", "0001041F", "ru"),
        Variant("sk", "0001041B", "ru"), Variant("hu", "0001040E", "ru"),
        Variant("ro", "00000418", "ru"), Variant("ro", "00020418", "ru"),
        Variant("lt", "00000427", "ru"), Variant("lt", "00020427", "ru"),
        Of(false, "en", "cs", "sk"), Of(false, "en", "hu", "ro"),
        Of(true, "en", "ru", "ka"), Of(true, "en", "ru", "hy"), Of(true, "en", "ru", "he"),
        Of(false, "en", "ru", "be"), Of(false, "en", "ru", "uk", "be"),
        Of(false, "en", "ru", "kk"), Of(false, "en", "ru", "uk", "kk"),
        Of(false, "en", "ru", "bg"), Of(false, "en", "uk", "bg"),
        Of(false, "en", "pl", "uk"), Of(false, "en", "pl", "ru", "uk"),
        Of(false, "en", "de", "ru"), Of(false, "en", "de", "uk"), Of(false, "en", "tr", "ru"),
        Of(true, "en", "el", "ru"),
        Of(false, "en", "de", "fr"), Of(false, "en", "es", "pt"), Of(false, "en", "pl", "cs"),
        Of(false, "en", "de", "fr", "es", "it"),
        Of(false, "en", "ru", "uk", "be", "bg", "kk", "ka", "hy", "he"),
        Of(false, [.. Codes]) with { TypesOnlyRight = true }];

    /// <summary>
    /// Gets a value indicating whether only correctly typed text is measured, as in the set of all
    /// Languages: each pair of its Layouts would take minutes, and no limit is on them.
    /// </summary>
    public bool TypesOnlyRight { get; private init; }

    /// <summary>
    /// Returns the Layout most people of a Language use.
    /// </summary>
    /// <param name="code">The code of the Language.</param>
    /// <returns>The Layout.</returns>
    public static SetLayout DefaultOf(string code) {
      return _defaults[code];
    }

    /// <summary>
    /// Determines whether a report of this set is within the spec limits.
    /// </summary>
    /// <param name="report">The report of a run under Balanced Sensitivity.</param>
    /// <returns>
    /// <see langword="true" /> if every limit of the set holds; otherwise,
    /// <see langword="false" />.
    /// </returns>
    public bool IsMetBy(AccuracyReport report) {
      return report.WorstFalseCorrectionRate <= _maxFalseCorrectionRate
          && (!LimitsCorrections || report.CorrectionRate
              >= _ownCorrectionFloors.GetValueOrDefault(Name, _minCorrectionRate));
    }

    private static LayoutSet Of(bool limitsCorrections, params string[] codes) {
      return new LayoutSet(
          string.Join('+', codes), [.. codes.Select(code => _defaults[code])], limitsCorrections);
    }

    private static LayoutSet Variant(string code, string klid, string other = "en") {
      return new LayoutSet(
          $"{other}+{code}({klid})",
          [_defaults[other], _defaults[code] with { Klid = klid }],
          true);
    }
  }
}
