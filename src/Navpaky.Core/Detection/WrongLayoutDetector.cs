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

    private readonly IReadOnlyList<DetectionLayout> _layouts;

    /// <summary>
    /// Initializes a new instance of the <see cref="WrongLayoutDetector" /> class.
    /// </summary>
    /// <remarks>
    /// A Layout that types less than half of its Language's alphabet, such as Bulgarian (Latin),
    /// is left out: it is neither the source nor the target of a Correction.
    /// </remarks>
    /// <param name="layouts">The active Layouts with the profiles of their Languages.</param>
    public WrongLayoutDetector(IEnumerable<DetectionLayout> layouts) {
      _layouts = [.. layouts.Where(TypesItsLanguage)];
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
      string? typed = typedIn?.KeyMap.Render(word);
      if (typedIn is null || typed is null) {
        return Decision.Keep;
      }

      string typedLetters = TrimToLetters(typed, typedIn.Profile);
      RenderingScore typedScore =
          RenderingScorer.Score(typedIn.Profile, typedLetters, typedIn.Learned);
      int[] codeAt = CodeAt(typed);
      List<Candidate> renderings = [.. Candidates(word, typedIn)];

      bool isWordAsTyped = typedScore.IsWord
          || renderings.Any(candidate => IsTypedRightIn(candidate, typedIn, typedLetters));
      List<Candidate> candidates = [.. renderings
          .Where(candidate => candidate.Score.Value >= thresholds.GibberishCeiling
              && IsEvidence(candidate, typedIn, typedLetters)
              && (codeAt.Length == 0 || ReadsCodeAsText(candidate, typed, codeAt)))
          .OrderByDescending(candidate => candidate.Score.Value)];
      List<Candidate> words = [.. candidates.Where(candidate => candidate.Score.IsWord)];
      if (candidates.Count == 0 || (isWordAsTyped && words.Count == 0)) {
        return Decision.Keep;
      }

      // Ambiguous Word: the next Word shows which Layout the user is typing in. A number is one,
      // because the 1 key types a word in Armenian (Phonetic).
      bool isNumber = codeAt.Length > 0 && !typed.Any(char.IsLetter);
      bool isCoincidence = words.Count > 0
          && MayBeCoincidence(words[0], typedIn, typedLetters, typedScore, thresholds);
      if (isWordAsTyped || isNumber || IsAmbiguous(words) || isCoincidence) {
        return Decision.Defer([.. words.Select(candidate => candidate.Target)]);
      }

      Candidate best = candidates[0];
      bool isShort = best.Letters.Length <= 2;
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
      string normalised = WordNormaliser.Normalise(rendering);
      return normalised.Trim([.. normalised
          .Where(c => !char.IsLetter(c) && !profile.Alphabet.Contains(c))]);
    }

    // Two Languages with the same word give the same text, so only distinct words conflict.
    private static bool IsAmbiguous(IEnumerable<Candidate> words) {
      return words.Select(candidate => candidate.Letters).Distinct().Skip(1).Any();
    }

    // Russian is also typed in the Kazakh Layout, which has all its letters. Ukrainian is not typed
    // in the Russian Layout, so a Ukrainian word there is a coincidence.
    private static bool IsTypedRightIn(
        Candidate candidate, DetectionLayout typedIn, string typedLetters) {
      return candidate.Score.IsWord
          && candidate.Letters == typedLetters
          && candidate.Layout.Profile.Alphabet.All(typedIn.Profile.Alphabet.Contains);
    }

    private static bool TypesItsLanguage(DetectionLayout layout) {
      var typed = layout.KeyMap.Entries
          .SelectMany(entry => new[] {
              entry.DeadNormal ? string.Empty : entry.Normal,
              entry.DeadShifted ? string.Empty : entry.Shifted,
          })
          .ToHashSet(StringComparer.Ordinal);
      string alphabet = layout.Profile.Alphabet;
      return alphabet.Count(letter => typed.Contains(letter.ToString())) * 2 >= alphabet.Length;
    }

    // Russian and Ukrainian share most letters, so a Rendering there is only evidence when a key
    // types another letter and the result is a word (spec: stricter rules between same-script
    // Layouts). Punctuation may differ in text that is right: the Kazakh comma is a Russian 6.
    private static bool IsEvidence(
        Candidate candidate, DetectionLayout typedIn, string typedLetters) {
      return !SharesScript(candidate.Layout, typedIn)
          || (candidate.Score.IsWord && candidate.Letters != typedLetters);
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
    private static bool ReadsCodeAsText(Candidate candidate, string typed, int[] codeAt) {
      if (candidate.Text.Length != typed.Length) {
        return false;
      }

      bool isLastMark = codeAt is [int at] && at == typed.Length - 1 && typed.Any(char.IsLetter)
          && !char.IsLetter(candidate.Text[at]);
      return (candidate.Score.IsWord || isLastMark)
          && codeAt.All(i => char.IsLetter(candidate.Text[i])
              ? !(char.IsUpper(typed[i]) && char.IsUpper(candidate.Text[i]))
              : char.IsDigit(typed[i]) && !char.IsDigit(candidate.Text[i]));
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
          || !SharesScript(word.Layout, typedIn)
          || !IsRare(word)) {
        return false;
      }

      double margin = RenderingScorer.NGramScore(word.Layout.Profile, word.Letters)
          - RenderingScorer.NGramScore(typedIn.Profile, typedLetters);
      int languages = _layouts.Where(layout => SharesScript(layout, typedIn))
          .Select(layout => layout.Profile.Language).Distinct().Count();
      return margin < _clearNGramMargin && languages > 2;
    }

    private IEnumerable<Candidate> Candidates(
        IReadOnlyList<Keystroke> word, DetectionLayout typedIn) {
      foreach (DetectionLayout layout in _layouts.Where(layout => layout != typedIn)) {
        string? text = layout.KeyMap.Render(word);
        if (text is not null) {
          string letters = TrimToLetters(text, layout.Profile);
          RenderingScore score = RenderingScorer.Score(layout.Profile, letters, layout.Learned);
          yield return new Candidate(layout, text, letters, score);
        }
      }
    }

    private sealed record Candidate(
        DetectionLayout Layout, string Text, string Letters, RenderingScore Score) {
      public TargetRendering Target => new(Layout.KeyMap.Layout, Text);
    }
  }
}
