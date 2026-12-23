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
    };

    /// <summary>
    /// Gets the set that every version has measured: English (US), Russian and Ukrainian
    /// (Enhanced), which types the Ukrainian apostrophe.
    /// </summary>
    public static LayoutSet Baseline { get; } = Of(true, "en", "ru", "uk");

    /// <summary>
    /// Gets the other sets: English with each Layout of each further Language, and Languages that
    /// people have installed together.
    /// </summary>
    public static IReadOnlyList<LayoutSet> Others { get; } = [
        .. new[] { "be", "bg", "kk", "ka", "hy", "he" }.Select(code => Of(true, "en", code)),
        Variant("bg", "00000402"), Variant("bg", "00020402"), Variant("bg", "00040402"),
        Variant("ka", "00000437"), Variant("ka", "00020437"), Variant("ka", "00030437"),
        Variant("hy", "0003042B"), Variant("hy", "0000042B"), Variant("hy", "0001042B"),
        Variant("he", "0000040D"), Variant("he", "0003040D"),
        Variant("ru", "00020419"),
        Of(true, "en", "ru", "ka"), Of(true, "en", "ru", "hy"), Of(true, "en", "ru", "he"),
        Of(false, "en", "ru", "be"), Of(false, "en", "ru", "uk", "be"),
        Of(false, "en", "ru", "kk"), Of(false, "en", "ru", "uk", "kk"),
        Of(false, "en", "ru", "bg"), Of(false, "en", "uk", "bg"),
        Of(false, "en", "ru", "uk", "be", "bg", "kk", "ka", "hy", "he")];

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
          && (!LimitsCorrections || report.CorrectionRate >= _minCorrectionRate);
    }

    private static LayoutSet Of(bool limitsCorrections, params string[] codes) {
      return new LayoutSet(
          string.Join('+', codes), [.. codes.Select(code => _defaults[code])], limitsCorrections);
    }

    private static LayoutSet Variant(string code, string klid) {
      return new LayoutSet(
          $"en+{code}({klid})", [_defaults["en"], _defaults[code] with { Klid = klid }], true);
    }
  }
}
