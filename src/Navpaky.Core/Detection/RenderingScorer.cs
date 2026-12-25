using System.Collections.Frozen;
using Navpaky.Core.Languages;

namespace Navpaky.Core.Detection {
  /// <summary>
  /// Scores how plausible a Rendering is as text in a Language.
  /// </summary>
  public static class RenderingScorer {
    // A letter group missing from the profile counts as this share, so one unseen group lowers
    // the score without making it minus infinity.
    private const double _unseenShare = 1e-6;

    // Map the mean log share of letter groups to (0, 1). Initial values; the accuracy harness
    // tunes them (design D2).
    private const double _nGramSlope = 1.5;
    private const double _nGramMidpoint = -10.5;

    // A Learned Word scores as a mid-frequency common word (design D2 of add-word-learning).
    private const int _learnedRank = 5_000;

    // Contractions such as "you've" have parts down to about this place in the lists.
    private const int _commonPartRank = 5_000;

    /// <summary>
    /// Returns the Score of a Rendering in a Language.
    /// </summary>
    /// <remarks>
    /// A text of one or two letters is a word only when the profile lists it as a short word;
    /// a longer text, when it is a common word.
    /// </remarks>
    /// <param name="profile">The Language Profile to score against.</param>
    /// <param name="letters">The Rendering without edge punctuation, in any case.</param>
    /// <returns>The Score.</returns>
    public static RenderingScore Score(LanguageProfile profile, string letters) {
      return Score(profile, letters, FrozenSet<string>.Empty);
    }

    /// <summary>
    /// Returns the Score of a Rendering in a Language, counting the user's Learned Words of that
    /// Language as common words.
    /// </summary>
    /// <param name="profile">The Language Profile to score against.</param>
    /// <param name="letters">The Rendering without edge punctuation, in any case.</param>
    /// <param name="learned">The Learned Words of the Language, normalised.</param>
    /// <returns>The Score.</returns>
    public static RenderingScore Score(
        LanguageProfile profile, string letters, IReadOnlySet<string> learned) {
      string word = WordNormaliser.Normalise(letters, profile.Language);
      if (IsProfileWord(profile, word)) {
        return new RenderingScore(true, 1 + RankBonus(profile, word));
      }

      if (learned.Contains(word)) {
        return new RenderingScore(true, 1 + RankBonus(profile.CommonWordRanks.Count, _learnedRank));
      }

      double nGram = NGramScore(profile, word);
      return new RenderingScore(false, Sigmoid(_nGramSlope * (nGram - _nGramMidpoint)));
    }

    /// <summary>
    /// Returns the mean natural logarithm of the shares of a text's letter pairs and triples.
    /// </summary>
    /// <param name="profile">The Language Profile that holds the shares.</param>
    /// <param name="letters">The text, in any case.</param>
    /// <returns>
    /// The mean log share; a group the profile lacks counts as a share of one in a million.
    /// </returns>
    public static double NGramScore(LanguageProfile profile, string letters) {
      string word = WordNormaliser.Normalise(letters, profile.Language);
      double sum = 0;
      int count = 0;
      for (int i = 0; i + 2 <= word.Length; i++) {
        sum += LogShare(profile.Bigrams, word.Substring(i, 2));
        count++;
      }

      for (int i = 0; i + 3 <= word.Length; i++) {
        sum += LogShare(profile.Trigrams, word.Substring(i, 3));
        count++;
      }

      return count == 0 ? Math.Log(_unseenShare) : sum / count;
    }

    // As the IsWord of the score, without the cost of the score.
    internal static bool IsWord(
        LanguageProfile profile, string letters, IReadOnlySet<string> learned) {
      string word = WordNormaliser.Normalise(letters, profile.Language);
      return IsProfileWord(profile, word) || learned.Contains(word);
    }

    private static bool IsProfileWord(LanguageProfile profile, string word) {
      return IsListed(profile, word) || (word.Length > 2 && IsSplitContraction(profile, word));
    }

    private static bool IsListed(LanguageProfile profile, string word) {
      return word.Length <= 2
          ? profile.Words1.Contains(word) || profile.Words2.Contains(word)
          : profile.CommonWordRanks.ContainsKey(word);
    }

    // Some word lists split contractions at the apostrophe: "don't" became "don" and "t". One part
    // is a word by itself, and the short one is common, or Turkish "bir" and "sakin", whose "i" is
    // the English apostrophe key, would read as "b'r" and "sak'n".
    // Greek, Georgian and Armenian write no apostrophe inside a word.
    private static bool IsSplitContraction(LanguageProfile profile, string word) {
      string[] parts = word.Split('\'');
      return parts.Length == 2
          && profile.Language is not (Language.Greek or Language.Georgian or Language.Armenian)
          && parts.All(profile.CommonWordRanks.ContainsKey)
          && parts.Any(part => IsListed(profile, part))
          && profile.CommonWordRanks[parts.MinBy(part => part.Length)!] < _commonPartRank;
    }

    private static double LogShare(FrozenDictionary<string, float> shares, string group) {
      return Math.Log(shares.TryGetValue(group, out float share) ? share : _unseenShare);
    }

    private static double RankBonus(LanguageProfile profile, string word) {
      return profile.CommonWordRanks.TryGetValue(word, out int rank)
          ? RankBonus(profile.CommonWordRanks.Count, rank)
          : 0;
    }

    private static double RankBonus(int count, int rank) {
      return count > 1 ? Math.Max(0, 1 - (Math.Log(rank + 1) / Math.Log(count))) : 0;
    }

    private static double Sigmoid(double x) {
      return 1 / (1 + Math.Exp(-x));
    }
  }
}
