using System.Collections.Frozen;
using System.Globalization;
using Navpaky.Core.Languages;

namespace Navpaky.Core.Detection {
  /// <summary>
  /// Finds the word that a mistyped Word was meant to be, in the Language of its Layout.
  /// </summary>
  /// <remarks>
  /// The limits below were chosen on the text of <c>data/accuracy</c> and confirmed on fresh text
  /// (design D8 of correct-typos): measure again before changing one.
  /// </remarks>
  internal sealed class TypoCorrector {
    // No listed word is longer. A key held down makes longer Words, whose search would be slow.
    private const int _maxLetters = 40;

    private const int _minLetters = 4;
    private const int _commonRank = 5_000;
    private const int _maxRank = 20_000;
    private const int _maxNeighbouringKeyRank = 5_000;

    // How much more common the best word is than the next; below the floor all are common.
    private const int _clearRatio = 10;
    private const int _clearRankFloor = 50;

    // Ukrainian endings such as "-те" and "-ти" are both right words.
    private const int _untouchedEnd = 2;

    private const string _apostrophes = "'’ʼ";
    private const string _openingMarks = "\"'¿¡";
    private const string _closingMarks = "\"'.,;:!?…;·։՝";

    // Punctuation by its category, but at the edge of a word a sign of code.
    private const string _codeMarks = "-{}";

    private static readonly FrozenSet<UnicodeCategory> _quotesAndDashes = [
        UnicodeCategory.InitialQuotePunctuation, UnicodeCategory.FinalQuotePunctuation,
        UnicodeCategory.DashPunctuation];

    // Hebrew and Georgian change too many right words (docs/accuracy.md).
    private static readonly FrozenSet<Language> _withSwappedLetters = [
        Language.Ukrainian, Language.English, Language.Russian, Language.Kazakh, Language.Polish,
        Language.German, Language.Spanish, Language.Italian, Language.Slovak, Language.Romanian,
        Language.Portuguese, Language.Belarusian, Language.Bulgarian, Language.Greek,
        Language.Armenian, Language.French, Language.Hungarian, Language.Czech, Language.Turkish,
        Language.Lithuanian];

    // The rows of letter keys: the first and last scan code, and how far the row is shifted to the
    // right, in key widths.
    private static readonly (int First, int Last, double Shift)[] _rows = [
        (0x10, 0x1B, 0), (0x1E, 0x28, 0.25), (0x2C, 0x35, 0.75)];

    private readonly Dictionary<LayoutId, DetectionLayout> _layouts;
    private readonly (LanguageProfile Profile, IReadOnlySet<string> Learned)[] _languages;
    private readonly Dictionary<LayoutId, FrozenDictionary<char, string>> _neighbours;

    public TypoCorrector(IEnumerable<DetectionLayout> layouts, LanguageProfile? english = null) {
      _layouts = layouts.ToDictionary(layout => layout.KeyMap.Layout);
      _languages = [.. _layouts.Values
          .Select(layout => (layout.Profile, layout.Learned))
          .Concat(english is null ? [] : [(english, FrozenSet<string>.Empty)])
          .DistinctBy(language => language.Profile.Language)];
      _neighbours = _layouts.ToDictionary(
          layout => layout.Key, layout => NeighboursIn(layout.Value.KeyMap));
    }

    /// <summary>
    /// Returns a Word without its typo.
    /// </summary>
    /// <param name="typed">The Word as typed, with the punctuation at its edges.</param>
    /// <param name="current">The Layout the Word was typed in.</param>
    /// <param name="kinds">
    /// A bitwise combination of the enumeration values that specifies the kinds to look for.
    /// </param>
    /// <returns>
    /// The Word with only the mistyped letters changed, or <see langword="null" /> when it holds
    /// no typo that has one clear correction.
    /// </returns>
    public string? Correct(string typed, LayoutId current, TypoKinds kinds) {
      if (!_layouts.TryGetValue(current, out DetectionLayout? layout)) {
        return null;
      }

      kinds &= KindsOf(layout.Profile.Language);
      if (kinds == TypoKinds.None || PlainWordIn(typed, layout.Profile) is not { } place) {
        return null;
      }

      (int start, int end) = place;
      string letters = typed[start..end];
      if (letters.Length is < _minLetters or > _maxLetters || IsKnown(letters)) {
        return null;
      }

      string[] found = [.. Corrections(letters, layout, kinds)
          .OfType<string>().Distinct(StringComparer.Ordinal).Take(2)];
      if (found is not [string word]) {
        return null;
      }

      word = layout.Profile.Language == Language.Greek ? WithFinalSigma(word) : word;
      return typed[..start] + word + typed[end..];
    }

    /// <summary>
    /// Returns a value indicating whether a Word is common enough in the Language of its Layout to
    /// show that the user is writing in that Language.
    /// </summary>
    /// <param name="typed">The Word as typed.</param>
    /// <param name="current">The Layout the Word was typed in.</param>
    /// <returns>
    /// <see langword="true" /> if the Word is common; otherwise, <see langword="false" />.
    /// </returns>
    public bool IsCommonWord(string typed, LayoutId current) {
      if (!_layouts.TryGetValue(current, out DetectionLayout? layout)) {
        return false;
      }

      string word = WrongLayoutDetector.TrimToLetters(typed, layout.Profile);
      return word.Length <= 2
          ? layout.Profile.ContainsShortWord(word)
          : layout.Profile.CommonWordRanks.TryGetValue(word, out int rank) && rank < _commonRank;
    }

    // Each text that a kind takes for the right one; the accuracy tool makes its typos the same
    // way, because each change is its own reverse.
    public IEnumerable<string> EditsOf(TypoKinds kind, string letters, LayoutId layout) {
      IEnumerable<Edit> edits = kind switch {
        TypoKinds.SwappedLetters => SwapsIn(letters),
        TypoKinds.NeighbouringKey => KeySlipsIn(letters, _neighbours[layout]),
        TypoKinds.UkrainianEAndY => EAndYIn(letters),
        _ => [],
      };
      return edits.Select(edit => edit.Text);
    }

    internal static TypoKinds KindsOf(Language language) {
      TypoKinds swapped =
          _withSwappedLetters.Contains(language) ? TypoKinds.SwappedLetters : TypoKinds.None;
      return swapped | language switch {
        Language.Ukrainian => TypoKinds.NeighbouringKey | TypoKinds.UkrainianEAndY,
        Language.English => TypoKinds.NeighbouringKey,
        _ => TypoKinds.None,
      };
    }

    // Where the lower-case word stands between ordinary punctuation at the edges, or null when the
    // text holds anything else. A mark that is not ordinary counts as a part of the word.
    internal static (int Start, int End)? PlainWordIn(string typed, LanguageProfile profile) {
      int start = 0;
      while (start < typed.Length && IsOpening(typed[start])) {
        start++;
      }

      int end = typed.Length;
      while (end > start && IsClosing(typed[end - 1], isLast: end == typed.Length)) {
        end--;
      }

      return end > start && typed[start..end].All(c => IsLetterOf(profile, c))
          ? (start, end)
          : null;
    }

    private static bool IsOpening(char c) {
      return _openingMarks.Contains(c)
          || IsPunctuation(c, UnicodeCategory.OpenPunctuation);
    }

    private static bool IsClosing(char c, bool isLast) {
      return (_closingMarks.Contains(c) && (c != ':' || isLast))
          || IsPunctuation(c, UnicodeCategory.ClosePunctuation);
    }

    // A bracket of the given side, a quotation mark or a dash.
    private static bool IsPunctuation(char c, UnicodeCategory bracket) {
      UnicodeCategory category = char.GetUnicodeCategory(c);
      return !_codeMarks.Contains(c)
          && (category == bracket || _quotesAndDashes.Contains(category));
    }

    private static bool IsLetterOf(LanguageProfile profile, char c) {
      if (_apostrophes.Contains(c)) {
        return profile.Language is Language.Ukrainian or Language.Belarusian;
      }

      return char.IsLower(c)
          && (profile.Alphabet.Contains(c)
              || WordNormaliser.Normalise(c.ToString(), profile.Language)
                  .All(profile.Alphabet.Contains));
    }

    private static string? Before(int end, Edit? edit) {
      return edit?.At < end ? edit.Text : null;
    }

    private static IEnumerable<Edit> SwapsIn(string letters) {
      return Enumerable.Range(0, letters.Length - 1)
          .Where(i => letters[i] != letters[i + 1]
              && !_apostrophes.Contains(letters[i]) && !_apostrophes.Contains(letters[i + 1]))
          .Select(i => new Edit(
              $"{letters[..i]}{letters[i + 1]}{letters[i]}{letters[(i + 2)..]}", i));
    }

    private static IEnumerable<Edit> KeySlipsIn(
        string letters, FrozenDictionary<char, string> neighbours) {
      return Enumerable.Range(0, letters.Length)
          .SelectMany(i => neighbours.GetValueOrDefault(letters[i], string.Empty)
              .Select(c => Replace(letters, i, c)));
    }

    private static IEnumerable<Edit> EAndYIn(string letters) {
      return Enumerable.Range(0, letters.Length)
          .Where(i => letters[i] is 'е' or 'и')
          .Select(i => Replace(letters, i, letters[i] == 'е' ? 'и' : 'е'));
    }

    private static Edit Replace(string letters, int at, char letter) {
      return new Edit($"{letters[..at]}{letter}{letters[(at + 1)..]}", at);
    }

    // For each letter the letters on the keys that touch its key.
    private static FrozenDictionary<char, string> NeighboursIn(KeyMap keyMap) {
      (char Letter, (int Row, double X) Place)[] keys = [.. keyMap.Entries
          .Where(key => key.Normal is [var c] && char.IsLetter(c))
          .Select(key => (Letter: key.Normal[0], Place: PlaceOf(key.ScanCode)))
          .Where(key => key.Place is not null)
          .Select(key => (key.Letter, key.Place!.Value))
          .DistinctBy(key => key.Letter)];
      return keys.ToFrozenDictionary(
          own => own.Letter,
          own => string.Concat(keys
              .Where(key => key.Letter != own.Letter
                  && Math.Abs(key.Place.Row - own.Place.Row) <= 1
                  && Math.Abs(key.Place.X - own.Place.X) <= 1)
              .Select(key => key.Letter)));
    }

    private static (int Row, double X)? PlaceOf(ushort scanCode) {
      int row = Array.FindIndex(_rows, r => scanCode >= r.First && scanCode <= r.Last);
      return row < 0 ? null : (row, scanCode - _rows[row].First + _rows[row].Shift);
    }

    private static Edit? Clearest(IEnumerable<Edit> edits, LanguageProfile profile, int maxRank) {
      (Edit Edit, int Rank)[] words = [.. Listed(edits, profile)];
      bool isClear = words.Length == 1 || (words.Length > 1
          && words[1].Rank >= _clearRatio * Math.Max(words[0].Rank, _clearRankFloor));
      return isClear && words[0].Rank < maxRank ? words[0].Edit : null;
    }

    private static Edit? OnlyOne(IEnumerable<Edit> edits, LanguageProfile profile, int maxRank) {
      return Listed(edits, profile).ToArray() is [var word] && word.Rank < maxRank
          ? word.Edit
          : null;
    }

    // The edits that give a word of the Language, the most common first.
    private static IEnumerable<(Edit Edit, int Rank)> Listed(
        IEnumerable<Edit> edits, LanguageProfile profile) {
      return edits.Select(edit => (Edit: edit, Rank: RankOf(edit.Text, profile)))
          .Where(word => word.Rank < int.MaxValue)
          .DistinctBy(word => word.Rank)
          .OrderBy(word => word.Rank);
    }

    private static int RankOf(string word, LanguageProfile profile) {
      return profile.CommonWordRanks.GetValueOrDefault(
          WordNormaliser.Normalise(word, profile.Language), int.MaxValue);
    }

    // Lookups read "ς" as "σ", so a swap at the end of a Greek word can leave the wrong one there.
    private static string WithFinalSigma(string word) {
      string plain = word.Replace('ς', 'σ');
      return plain.EndsWith('σ') ? plain[..^1] + 'ς' : plain;
    }

    private IEnumerable<string?> Corrections(
        string letters, DetectionLayout layout, TypoKinds kinds) {
      LanguageProfile profile = layout.Profile;
      int end = letters.Length - _untouchedEnd;
      if (kinds.HasFlag(TypoKinds.SwappedLetters)) {
        yield return Clearest(SwapsIn(letters), profile, _maxRank)?.Text;
      }

      if (kinds.HasFlag(TypoKinds.NeighbouringKey)) {
        // With a second candidate allowed, Ukrainian breaks its limit for typos of another sort.
        IEnumerable<Edit> edits = KeySlipsIn(letters, _neighbours[layout.KeyMap.Layout]);
        Edit? edit = profile.Language == Language.Ukrainian
            ? OnlyOne(edits, profile, _maxNeighbouringKeyRank)
            : Clearest(edits, profile, _maxNeighbouringKeyRank);
        yield return Before(end, edit);
      }

      if (kinds.HasFlag(TypoKinds.UkrainianEAndY)) {
        yield return Before(end, OnlyOne(EAndYIn(letters), profile, _maxRank));
      }
    }

    // Every active Language is asked: the Ukrainian Layout lacks some Russian letters, but most
    // Russian words can be typed in it.
    private bool IsKnown(string letters) {
      return _languages.Any(language =>
          RenderingScorer.IsWord(language.Profile, letters, language.Learned));
    }

    // The letters with one change, and where it begins.
    private sealed record Edit(string Text, int At);
  }
}
