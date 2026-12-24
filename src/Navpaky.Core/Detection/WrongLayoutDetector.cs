using System.Collections.Frozen;
using Navpaky.Core.Languages;

namespace Navpaky.Core.Detection {
  /// <summary>
  /// Decides whether a Word was typed in the wrong Layout and what it should become.
  /// </summary>
  /// <remarks>
  /// The Decision depends only on its inputs, so the same Word always gets the same Decision.
  /// </remarks>
  public sealed class WrongLayoutDetector {
    private const string _codeCharacters = @"@/\_:#";

    // Tuned on text outside the accuracy corpus (design D13).
    private const int _rareRank = 20_000;
    private const double _clearNGramMargin = 0.5;

    // With this many Languages chance makes a word of another script too: Hungarian typed without
    // accents in Greek and Georgian. People's own sets are smaller and need no such care.
    private const int _manyLanguages = 10;

    private readonly IReadOnlyList<DetectionLayout> _layouts;

    // The other Languages typed in a Layout beside its own, because it has all their letters:
    // Russian in the Kazakh Layout, English in every Latin one.
    private readonly Dictionary<LayoutId, LanguageWords[]> _alsoTypedIn;

    /// <summary>
    /// Initializes a new instance of the <see cref="WrongLayoutDetector" /> class.
    /// </summary>
    /// <remarks>
    /// A Layout that types less than half of its Language's alphabet, such as Bulgarian (Latin),
    /// is left out: it is neither the source nor the target of a Correction.
    /// </remarks>
    /// <param name="layouts">The active Layouts with the profiles of their Languages.</param>
    /// <param name="english">
    /// The English profile, to keep English words in Layouts that have its letters when no English
    /// Layout is active; <see langword="null" /> to know only the Languages of the Layouts.
    /// </param>
    public WrongLayoutDetector(
        IEnumerable<DetectionLayout> layouts, LanguageProfile? english = null) {
      _layouts = [.. layouts.Where(TypesItsLanguage)];
      LanguageWords[] languages = [.. _layouts
          .Select(layout => new LanguageWords(layout.Profile, layout.Learned))
          .Concat(english is null ? [] : [new LanguageWords(english, FrozenSet<string>.Empty)])
          .DistinctBy(words => words.Profile.Language)];
      _alsoTypedIn = _layouts.ToDictionary(
          layout => layout.KeyMap.Layout,
          layout => languages
              .Where(words => words.Profile.Language != layout.Profile.Language
                  && LettersTypedIn(layout.KeyMap, words.Profile).All(isTyped => isTyped))
              .ToArray());
    }

    /// <summary>
    /// Evaluates a finished Word.
    /// </summary>
    /// <param name="word">The Keystrokes of the Word.</param>
    /// <param name="current">The Layout the Word was typed in.</param>
    /// <param name="sensitivity">
    /// One of the enumeration values that specifies how much evidence a Correction needs.
    /// </param>
    /// <returns>The Decision.</returns>
    public Decision Decide(
        IReadOnlyList<Keystroke> word, LayoutId current, Sensitivity sensitivity) {
      DetectionThresholds thresholds = DetectionThresholds.For(sensitivity);
      DetectionLayout? typedIn =
          _layouts.FirstOrDefault(layout => layout.KeyMap.Layout == current);
      TypedKeys? typedKeys = typedIn?.KeyMap.RenderKeys(word);
      if (typedIn is null || typedKeys is not { Waiting: null }) {
        return Decision.Keep;
      }

      string typed = typedKeys.Text;
      (string typedLetters, RenderingScore typedScore) =
          ScoreText(typed, typedIn.Profile, typedIn.Learned);
      string shown = ShownLetters(typed);
      int[] codeAt = CodeAt(typed);
      List<Candidate> renderings = [.. Candidates(word, typedIn)];

      bool isWordAsTyped = IsWordAsTyped(typed, typedScore, typedIn);
      List<Candidate> candidates = [.. renderings
          .Where(candidate => candidate.Score.Value >= thresholds.GibberishCeiling
              && IsEvidence(candidate, typedIn, typedKeys, shown)
              && (codeAt.Length == 0 || ReadsCodeAsText(candidate, typedKeys, codeAt)))
          .OrderByDescending(candidate => candidate.Score.Value)];
      List<Candidate> words = [.. candidates.Where(candidate => candidate.Score.IsWord)];
      if (candidates.Count == 0 || (isWordAsTyped && words.Count == 0)) {
        return Decision.Keep;
      }

      // Ambiguous Word: the next Word shows which Layout the user is typing in. A number is one,
      // because the 1 key types a word in Armenian (Phonetic).
      bool isNumber = codeAt.Length > 0 && !typed.Any(char.IsLetter);
      if (isWordAsTyped || isNumber || IsAmbiguous(words)) {
        return Decision.Defer([.. words.Select(candidate => candidate.Target)]);
      }

      Candidate best = candidates[0];
      bool isShort = ShownLetters(best.Text).Length <= 2;
      if (words.Count > 0
          && MayBeCoincidence(best, typedIn, typedLetters, typedScore, thresholds)) {
        TargetRendering[] targets = [.. words.Select(candidate => candidate.Target)];
        return isShort ? Decision.Defer(targets) : Decision.DeferRare(targets);
      }

      return DecisionPolicy.Decide(typedScore, best.Score, isShort, thresholds) switch {
        DecisionKind.Correct => Decision.Correct(best.Target.Layout, best.Text),
        DecisionKind.Defer =>
            Decision.Defer([.. candidates.Select(candidate => candidate.Target)]),
        _ => Decision.Keep,
      };
    }

    // Punctuation at the edges is typed with the Correction but says nothing about the Language.
    // A letter that the Language lacks is no punctuation: with it the text is no word there.
    internal static string TrimToLetters(string rendering, LanguageProfile profile) {
      string normalised = WordNormaliser.Normalise(rendering, profile.Language);
      return normalised.Trim([.. normalised
          .Where(c => !char.IsLetter(c) && !profile.Alphabet.Contains(c))]);
    }

    // A Space can stand inside a Rendering, where it completes a dead key in the current Layout.
    // The weakest word decides, and a word always scores above any other text.
    internal static (string Letters, RenderingScore Score) ScoreText(
        string rendering, LanguageProfile profile, IReadOnlySet<string> learned) {
      return rendering.Split(' ')
          .Select(part => TrimToLetters(part, profile))
          .Where(letters => letters.Length > 0)
          .DefaultIfEmpty(string.Empty)
          .Select(letters => (letters, RenderingScorer.Score(profile, letters, learned)))
          .Aggregate((whole, next) => (
              $"{whole.letters} {next.letters}",
              next.Item2.Value < whole.Item2.Value ? next.Item2 : whole.Item2));
    }

    // "lower-case" is right as typed, although the Italian "-" key would make it "lower'case".
    private static bool IsMadeOfWords(string typed, LanguageWords language) {
      return typed.Split('-', StringSplitOptions.RemoveEmptyEntries)
          .Select(part => ScoreText(part, language.Profile, language.Learned).Score.IsWord)
          .DefaultIfEmpty(false)
          .All(isWord => isWord);
    }

    // The letters of a text as they stand on screen, whatever the Language: the Turkish and the
    // English "I" are the same there, although Turkish reads it as "ı".
    private static string ShownLetters(string text) {
      return string.Join(' ', text.Split(' ')
          .Select(part => WordNormaliser.Normalise(part))
          .Select(part => part.Trim([.. part.Where(c => !char.IsLetter(c))]))
          .Where(letters => letters.Length > 0));
    }

    // Two Languages with the same word give the same text, so only distinct words conflict.
    private static bool IsAmbiguous(IEnumerable<Candidate> words) {
      return words.Select(candidate => ShownLetters(candidate.Text)).Distinct().Skip(1).Any();
    }

    private static bool TypesItsLanguage(DetectionLayout layout) {
      bool[] letters = [.. LettersTypedIn(layout.KeyMap, layout.Profile)];
      return letters.Count(isTyped => isTyped) * 2 >= letters.Length;
    }

    // Whether a Layout types each letter of a Language, or what lookups read it as: the Kazakh
    // Layout has no "ё", but it has "е", and the Swiss one has "ss" for "ß".
    private static IEnumerable<bool> LettersTypedIn(KeyMap layout, LanguageProfile profile) {
      return profile.Alphabet.Select(letter => letter.ToString()).Select(letter =>
          layout.Type(letter, capsLock: false) is not null
          || layout.Type(WordNormaliser.Normalise(letter, profile.Language), capsLock: false)
              is not null);
    }

    // Russian and Ukrainian share most letters, so a Rendering there is only evidence when a key
    // types another letter and the result is a word (spec: stricter rules between same-script
    // Layouts). Punctuation may differ in text that is right: the Kazakh comma is a Russian 6.
    private static bool IsEvidence(
        Candidate candidate, DetectionLayout typedIn, TypedKeys typedKeys, string shown) {
      return !SharesScript(candidate.Layout, typedIn)
          || (candidate.Score.IsWord
              && ShownLetters(candidate.Text) != shown
              && !LosesLetterToApostrophe(candidate, typedKeys));
    }

    // The Turkish "i" is the English apostrophe key, so "beni" and "sayida" read as "ben'" and
    // "say'da". A letter that the other Language lacks is another matter: "donät" is "don't".
    private static bool LosesLetterToApostrophe(Candidate candidate, TypedKeys typedKeys) {
      string typed = typedKeys.Text;
      return Enumerable.Range(0, typed.Length).Any(i =>
          candidate.Layout.Profile.Alphabet.Contains(char.ToLowerInvariant(typed[i]))
          && candidate.Keys.TextOfKey(typedKeys.KeyAt(i)).Contains('\''));
    }

    private static int CountLanguages(IEnumerable<DetectionLayout> layouts) {
      return layouts.Select(layout => layout.Profile.Language).Distinct().Count();
    }

    private static bool IsRare(Candidate word) {
      return word.Layout.Profile.CommonWordRanks.TryGetValue(word.Letters, out int rank)
          && rank >= _rareRank
          && !word.Layout.Learned.Contains(word.Letters);
    }

    private static bool SharesScript(DetectionLayout one, DetectionLayout other) {
      return one.Profile.Alphabet.AsSpan().ContainsAny(other.Profile.Alphabet);
    }

    // Where the text looks like code, a number or an address: digits, and inside it code
    // characters and capitals after a small letter.
    private static int[] CodeAt(string text) {
      int first = text.TakeWhile(c => !char.IsLetterOrDigit(c)).Count();
      int last = text.Length - 1 - text.Reverse().TakeWhile(c => !char.IsLetterOrDigit(c)).Count();
      return [.. Enumerable.Range(0, text.Length).Where(i => char.IsDigit(text[i])
          || (i > first && i < last && IsCodeInside(text, i)))];
    }

    private static bool IsCodeInside(string text, int i) {
      return _codeCharacters.Contains(text[i])
          || (char.IsLower(text[i - 1]) && char.IsUpper(text[i]));
    }

    // The same keys can be ordinary text in the other Layout: Kazakh has letters and the full stop
    // on the digit keys, and Georgian (QWERTY) types some letters with Shift. Only a word there
    // outweighs the look of code, except for one last digit that is punctuation there. Other code
    // characters must be letters there, or an e-mail address could pass as a word.
    private static bool ReadsCodeAsText(Candidate candidate, TypedKeys typedKeys, int[] codeAt) {
      string typed = typedKeys.Text;
      bool isLastMark = codeAt is [int at] && at == typed.Length - 1 && typed.Any(char.IsLetter)
          && !candidate.Keys.TextOfKey(typedKeys.KeyAt(at)).Any(char.IsLetter);
      return (candidate.Score.IsWord || isLastMark)
          && codeAt.All(i =>
              ReadsAsText(typed[i], candidate.Keys.TextOfKey(typedKeys.KeyAt(i))));
    }

    private static bool ReadsAsText(char code, string other) {
      return other.Length > 0 && other.All(
          c => char.IsLetter(c) ? ReadsAsLetter(code, c) : ReadsAsMark(code, c));
    }

    private static bool ReadsAsLetter(char code, char letter) {
      return !(char.IsUpper(code) && char.IsUpper(letter));
    }

    private static bool ReadsAsMark(char code, char mark) {
      bool isMarkOnDigitKey = char.IsDigit(code) && !char.IsDigit(mark);
      bool isApostropheOnLetterKey = char.IsLetter(code) && mark == '\'';
      return isMarkOnDigitKey || isApostropheOnLetterKey;
    }

    private static Candidate? CandidateIn(
        DetectionLayout layout, IReadOnlyList<Keystroke> word) {
      if (layout.KeyMap.RenderKeys(word) is not { } keys) {
        return null;
      }

      string text = keys.Text;
      (string letters, RenderingScore score) = ScoreText(text, layout.Profile, layout.Learned);
      return new Candidate(layout, keys, text, letters, score);
    }

    private bool IsWordAsTyped(string typed, RenderingScore score, DetectionLayout typedIn) {
      return score.IsWord
          || _alsoTypedIn[typedIn.KeyMap.Layout]
              .Prepend(new LanguageWords(typedIn.Profile, typedIn.Learned))
              .Any(words => IsMadeOfWords(typed, words));
    }

    // No word list is complete, and each further Language with the same script makes it likelier
    // that a right word missing from its own list is a rare word of another one.
    private bool MayBeCoincidence(
        Candidate word,
        DetectionLayout typedIn,
        string typedLetters,
        RenderingScore typedScore,
        DetectionThresholds thresholds) {
      if (typedScore.Value < thresholds.GibberishCeiling
          || !(SharesScript(word.Layout, typedIn) || CountLanguages(_layouts) >= _manyLanguages)
          || !IsRare(word)) {
        return false;
      }

      double margin = RenderingScorer.NGramScore(word.Layout.Profile, word.Letters)
          - RenderingScorer.NGramScore(typedIn.Profile, typedLetters);
      return margin < _clearNGramMargin
          && CountLanguages(_layouts.Where(layout => SharesScript(layout, typedIn))) > 2;
    }

    private IEnumerable<Candidate> Candidates(
        IReadOnlyList<Keystroke> word, DetectionLayout typedIn) {
      return _layouts.Where(layout => layout != typedIn)
          .Select(layout => CandidateIn(layout, word)).OfType<Candidate>();
    }

    private sealed record LanguageWords(LanguageProfile Profile, IReadOnlySet<string> Learned);

    private sealed record Candidate(
        DetectionLayout Layout,
        TypedKeys Keys,
        string Text,
        string Letters,
        RenderingScore Score) {
      public TargetRendering Target => new(Layout.KeyMap.Layout, Text);
    }
  }
}
