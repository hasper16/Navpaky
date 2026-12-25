using System.Globalization;
using System.Text;
using Navpaky.Core.Detection;
using Navpaky.Core.Languages;

namespace Navpaky.Accuracy {
  /// <summary>
  /// Measures Typo Corrections in right text and in text with made-up typos.
  /// </summary>
  /// <remarks>
  /// Only the Layout of the measured Language is active, so no other Language protects its words
  /// except English. That is the hardest case for right text (design D7 of correct-typos).
  /// </remarks>
  internal sealed class TypoHarness {
    private const int _minWordForOtherTypos = 3;

    // Spec typo-correction: the limits the owner accepted on 2026-12-25.
    private const double _maxRightChanged = 0.0005;
    private const double _maxRelatedChanged = 0.0025;
    private const double _maxSameKindWrong = 0.002;

    private static readonly TypoKinds[] _kinds = [
        TypoKinds.SwappedLetters, TypoKinds.NeighbouringKey, TypoKinds.UkrainianEAndY];

    private static readonly Dictionary<string, double> _minSwapsCorrected = new() {
      ["uk"] = 0.30,
      ["en"] = 0.42,
    };

    private static readonly Dictionary<string, double> _maxOtherTyposWrong = new() {
      ["uk"] = 0.006,
      ["en"] = 0.025,
    };

    private static readonly string[] _cyrillic = ["ru", "uk", "be", "bg", "kk"];
    private static readonly string[] _latin = [
        "en", "pl", "cs", "de", "es", "fr", "it", "pt", "tr", "sk", "hu", "ro", "lt"];

    private readonly string _code;
    private readonly DetectionLayout _layout;
    private readonly TypoCorrector _typos;
    private readonly Dictionary<string, string[][]> _sentences;
    private readonly TypoKinds[] _wanted;

    /// <summary>
    /// Initializes a new instance of the <see cref="TypoHarness" /> class.
    /// </summary>
    /// <param name="code">The code of the Language to measure.</param>
    /// <param name="keyMap">The Key Map of its default Layout.</param>
    /// <param name="profiles">The Language Profiles.</param>
    /// <param name="natural">The held-out sentences of every Language.</param>
    public TypoHarness(
        string code, KeyMap keyMap, LanguageSet profiles, IReadOnlyList<Passage> natural) {
      _code = code;
      Language language = LayoutSet.DefaultOf(code).Language;
      _layout = new DetectionLayout(
          keyMap, profiles.LoadAll().Single(profile => profile.Language == language));
      _typos = new TypoCorrector([_layout], profiles.EnglishBeside([_layout.Profile]));
      _sentences = RelatedTo(code).Prepend(code).ToDictionary(
          other => other,
          other => natural
              .Where(passage => passage.Language == LayoutSet.DefaultOf(other).Language)
              .Select(passage => WordsOf(passage.Text))
              .ToArray());
      _wanted = [.. _kinds.Where(kind => TypoCorrector.KindsOf(language).HasFlag(kind))];
    }

    /// <summary>
    /// Measures every kind that the Language has.
    /// </summary>
    /// <param name="prose">Paragraphs of technical English; used for English only.</param>
    /// <returns>The measures.</returns>
    public IReadOnlyList<TypoMeasure> Run(IReadOnlyList<string> prose) {
      return [.. _wanted.SelectMany(kind => Run(kind, prose))];
    }

    private static string[] WordsOf(string text) {
      return text.Replace('’', '\'').Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }

    private static IEnumerable<string> RelatedTo(string code) {
      return new[] { _cyrillic, _latin }.Where(script => script.Contains(code))
          .SelectMany(script => script).Where(other => other != code);
    }

    private static IEnumerable<int> PlacesIn(string word) {
      return Enumerable.Range(0, word.Length);
    }

    private static string WithoutAccents(string word) {
      return string.Concat(word.Replace('ł', 'l').Replace("ß", "ss").Replace('ı', 'i')
          .Normalize(NormalizationForm.FormD)
          .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark));
    }

    private IEnumerable<TypoMeasure> Run(TypoKinds kind, IReadOnlyList<string> prose) {
      yield return RightText(kind, "right Words changed", _sentences[_code], _maxRightChanged);
      TypoMeasure[] related = [.. RelatedTo(_code).Select(other => RelatedText(kind, other))];
      if (related.Length > 0) {
        yield return related.MaxBy(measure => measure.Share)!;
      }

      if (_code == "en") {
        yield return RightText(
            kind,
            "right Words of technical prose changed",
            [.. prose.Select(WordsOf)],
            _maxRightChanged);
      }

      foreach (TypoMeasure measure in SameKindTypos(kind)) {
        yield return measure;
      }

      foreach (TypoMeasure measure in OtherTypos(kind)) {
        yield return measure;
      }
    }

    // English lacks the accents, so only words written without them could be typed in its Layout.
    private TypoMeasure RelatedText(TypoKinds kind, string other) {
      string[][] sentences = _sentences[other];
      if (_code == "en") {
        sentences = [.. sentences.Select(words => words.Select(WithoutAccents).ToArray())];
      }

      return RightText(kind, $"right Words of {other} changed", sentences, _maxRelatedChanged);
    }

    private TypoMeasure RightText(
        TypoKinds kind, string name, string[][] sentences, double limit) {
      int hits = sentences.Sum(words => Enumerable.Range(1, Math.Max(0, words.Length - 1))
          .Count(at => IsAfterCommonWord(words, at)
              && _typos.Correct(words[at], _layout.KeyMap.Layout, kind) is not null));
      return new TypoMeasure(
          _code, kind, name, sentences.Sum(words => words.Length), hits, limit);
    }

    private IEnumerable<TypoMeasure> SameKindTypos(TypoKinds kind) {
      (int typos, double corrected, double wrong) = Count(
          kind, firstWord: 0, word => _typos.EditsOf(kind, word, _layout.KeyMap.Layout));
      bool hasFloor = _minSwapsCorrected.TryGetValue(_code, out double floor)
          && kind == TypoKinds.SwappedLetters;
      yield return new TypoMeasure(
          _code, kind, "typos corrected", typos, corrected, hasFloor ? floor : null, true);
      yield return new TypoMeasure(
          _code, kind, "typos of this kind changed to another word", typos, wrong,
          _maxSameKindWrong);
    }

    // A typo of a sort that no kind is for can still look like one that a kind corrects. Only the
    // Languages with experimental kinds have a limit for it.
    private IEnumerable<TypoMeasure> OtherTypos(TypoKinds kind) {
      if (!_maxOtherTyposWrong.TryGetValue(_code, out double limit)) {
        yield break;
      }

      string[] letters = [.. _layout.Profile.Alphabet.Where(char.IsLetter)
          .Select(letter => letter.ToString())];
      (string Name, Func<string, IEnumerable<string>> Make)[] sorts = [
          ("a letter left out", word => PlacesIn(word).Select(at => word.Remove(at, 1))),
          ("a letter doubled",
              word => PlacesIn(word).Select(at => word.Insert(at, word[at].ToString()))),
          ("any other letter", word => PlacesIn(word)
              .SelectMany(at => letters.Select(c => word.Remove(at, 1).Insert(at, c)))),
          ("an extra letter", word => PlacesIn(word).Append(word.Length)
              .SelectMany(at => letters.Select(c => word.Insert(at, c))))];
      foreach ((string name, Func<string, IEnumerable<string>> make) in sorts) {
        (int typos, _, double wrong) = Count(
            kind,
            firstWord: 1,
            word => word.Length < _minWordForOtherTypos ? [] : make(word));
        yield return new TypoMeasure(
            _code, kind, $"{name}: changed to another word", typos, wrong, limit);
      }
    }

    // Gives each lower-case Word every typo it can have, all equally likely, and counts what
    // becomes of it. Nothing is drawn at random, so no limit is met or broken by luck.
    private (int Typos, double Corrected, double Wrong) Count(
        TypoKinds kind, int firstWord, Func<string, IEnumerable<string>> makeTypos) {
      var counts = LowerCaseWords(firstWord).AsParallel().AsOrdered()
          .Select(entry => {
            (string word, bool isAfterCommon) = entry.Key;
            string[] typed = [.. makeTypos(word).Where(typo => typo != word)];
            string[] changed = isAfterCommon
                ? [.. typed
                    .Select(typo => _typos.Correct(typo, _layout.KeyMap.Layout, kind))
                    .OfType<string>()]
                : [];
            int right = changed.Count(result => result == word);
            double each = typed.Length == 0 ? 0 : (double)entry.Value / typed.Length;
            return (
                Typos: typed.Length == 0 ? 0 : entry.Value,
                Corrected: each * right,
                Wrong: each * (changed.Length - right));
          })
          .ToArray();
      return (
          counts.Sum(word => word.Typos),
          counts.Sum(word => word.Corrected),
          counts.Sum(word => word.Wrong));
    }

    private IEnumerable<KeyValuePair<(string Word, bool IsAfterCommon), int>> LowerCaseWords(
        int firstWord) {
      return _sentences[_code]
          .SelectMany(words => Enumerable.Range(firstWord, Math.Max(0, words.Length - firstWord))
              .Select(at => (
                  Place: TypoCorrector.PlainWordIn(words[at], _layout.Profile),
                  Text: words[at],
                  IsAfterCommon: IsAfterCommonWord(words, at))))
          .Where(word => word.Place is not null)
          .CountBy(word => (
              word.Text[word.Place!.Value.Start..word.Place.Value.End], word.IsAfterCommon));
    }

    // As the engine: only after a common Word of the same sentence.
    private bool IsAfterCommonWord(string[] words, int at) {
      return at > 0 && _typos.IsCommonWord(words[at - 1], _layout.KeyMap.Layout);
    }
  }
}
