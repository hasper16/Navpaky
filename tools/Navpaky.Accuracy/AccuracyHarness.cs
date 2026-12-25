using System.Diagnostics;
using System.Globalization;
using System.Text;
using Navpaky.Core.Detection;
using Navpaky.Core.Languages;

namespace Navpaky.Accuracy {
  /// <summary>
  /// Types the corpus word by word through the detector and counts false and missed corrections.
  /// </summary>
  /// <remarks>
  /// Each stream runs as continuous typing, so a deferred last Word of a sentence can be confirmed
  /// by the next sentence.
  /// </remarks>
  internal sealed class AccuracyHarness {
    private const int _worstCount = 50;

    private static readonly Language[] _accented = [
        Language.Polish, Language.Czech, Language.Greek, Language.German, Language.Spanish,
        Language.French, Language.Italian, Language.Portuguese, Language.Turkish,
        Language.Slovak, Language.Hungarian, Language.Romanian, Language.Lithuanian];

    private readonly WrongLayoutDetector _detector;
    private readonly IReadOnlyList<Typist> _typists;
    private readonly bool _typesOnlyRight;
    private readonly TypoCorrector _typos;
    private readonly TypoKinds _typoKinds;

    private AccuracyHarness(
        IReadOnlyList<Typist> typists,
        LanguageSet profiles,
        bool typesOnlyRight,
        TypoKinds typoKinds) {
      _typists = typists;
      _typesOnlyRight = typesOnlyRight;
      DetectionLayout[] layouts = [.. typists.Select(typist => new DetectionLayout(
          typist.KeyMap,
          profiles.LoadAll().Single(profile => profile.Language == typist.Language)))];
      LanguageProfile? english =
          profiles.EnglishBeside(layouts.Select(layout => layout.Profile));
      _detector = new WrongLayoutDetector(layouts, english);
      _typos = new TypoCorrector(layouts, english);
      _typoKinds = typoKinds;
    }

    /// <summary>
    /// Creates a harness for a set of Layouts from their captured Key Maps.
    /// </summary>
    /// <param name="set">The Layouts that are active.</param>
    /// <param name="profiles">The Language Profiles.</param>
    /// <param name="keyMapFolder">The folder that holds the Key Map files.</param>
    /// <param name="typoKinds">
    /// A bitwise combination of the enumeration values that specifies the typos to correct too.
    /// The default is <see cref="TypoKinds.None" />.
    /// </param>
    /// <returns>The harness.</returns>
    public static AccuracyHarness Create(
        LayoutSet set,
        LanguageSet profiles,
        string keyMapFolder,
        TypoKinds typoKinds = TypoKinds.None) {
      Typist[] typists = [.. set.Layouts.Select(layout => new Typist(
          layout.Language, layout.Code, ReadKeyMap(keyMapFolder, layout.Klid)))];
      return new AccuracyHarness(typists, profiles, set.TypesOnlyRight, typoKinds);
    }

    /// <summary>
    /// Reads a captured Key Map.
    /// </summary>
    /// <param name="folder">The folder that holds the Key Map files.</param>
    /// <param name="klid">The Layout's identifier in Windows.</param>
    /// <returns>The Key Map.</returns>
    public static KeyMap ReadKeyMap(string folder, string klid) {
      using FileStream stream = File.OpenRead(Path.Join(folder, $"{klid}.json"));
      return KeyMapJson.Read(stream);
    }

    /// <summary>
    /// Runs the corpus at one Sensitivity.
    /// </summary>
    /// <param name="natural">The held-out sentences.</param>
    /// <param name="technical">The technical and mixed-language lines.</param>
    /// <param name="sensitivity">The Sensitivity to run at.</param>
    /// <returns>The report.</returns>
    public AccuracyReport Run(
        IReadOnlyList<Passage> natural,
        IReadOnlyList<Passage> technical,
        Sensitivity sensitivity) {
      var tally = new Tally(_detector, sensitivity, _typos, _typoKinds);
      foreach (Typist typist in _typists) {
        string[] words =
            [.. natural.Where(p => p.Language == typist.Language).SelectMany(Words)];
        tally.Stream(
            $"{typist.Code} typed correctly",
            isPositive: false,
            words.Select(word => Typed(word, typist, typist)));
        foreach (Typist wrong in _typists.Where(
            other => other != typist && !_typesOnlyRight)) {
          tally.Stream(
              $"{typist.Code} typed in {wrong.Code}",
              isPositive: true,
              words.Select(word => Typed(word, typist, wrong)));
        }
      }

      // The Kazakh Layout has every Russian letter but "ё", so people type Russian in it too.
      Typist? russian = _typists.FirstOrDefault(typist => typist.Language == Language.Russian);
      Typist? kazakh = _typists.FirstOrDefault(typist => typist.Language == Language.Kazakh);
      if (russian is not null && kazakh is not null) {
        tally.Stream(
            "ru typed correctly in kk",
            isPositive: false,
            natural.Where(p => p.Language == Language.Russian).SelectMany(Words)
                .Select(word => Typed(word, kazakh, kazakh)));
      }

      // English words are typed in every Latin Layout, and many people leave accents out.
      foreach (Typist typist in _typists.Where(typist => typist.Language != Language.English)) {
        TypedWord[] english = [.. natural.Where(p => p.Language == Language.English)
            .SelectMany(Words)
            .Select(word => Typed(word, typist, typist))];
        if (typist.KeyMap.Type("a", capsLock: false) is not null) {
          tally.Stream($"en typed correctly in {typist.Code}", isPositive: false, english);
        }

        if (_accented.Contains(typist.Language)) {
          tally.Stream(
              $"{typist.Code} typed correctly without accents",
              isPositive: false,
              natural.Where(p => p.Language == typist.Language)
                  .SelectMany(Words)
                  .Select(word => Typed(WithoutAccents(word), typist, typist)));
        }
      }

      tally.Stream("technical", isPositive: false, technical.SelectMany(TechnicalWords));
      return tally.Report(_worstCount);
    }

    private static IEnumerable<string> Words(Passage passage) {
      return passage.Text.Replace('’', '\'').Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }

    // Armenian (Eastern) and (Western) have no key for the full stop "։"; people type a colon.
    private static TypedWord Typed(string source, Typist typist, Typist current) {
      string word = typist.KeyMap.Type("։", capsLock: false) is null
          ? source.Replace('։', ':')
          : source;
      return new TypedWord(
          word, typist.KeyMap.Type(word, capsLock: false), current.KeyMap, typist.KeyMap);
    }

    private static string WithoutAccents(string word) {
      return string.Concat(word.Replace('ł', 'l').Replace('Ł', 'L').Replace('ı', 'i')
          .Normalize(NormalizationForm.FormD)
          .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark));
    }

    // Latin words are typed in English (US), or in the first Latin Layout of a set without it;
    // words of a Language outside the set are left out.
    private IEnumerable<TypedWord> TechnicalWords(Passage passage) {
      foreach (string word in Words(passage)) {
        Typist? typist = word.Any(char.IsAsciiLetter)
            ? _typists.FirstOrDefault(typist => typist.Language == Language.English)
                ?? _typists.FirstOrDefault(
                    typist => typist.KeyMap.Type("a", capsLock: false) is not null)
            : _typists.FirstOrDefault(typist => typist.Language == passage.Language);
        if (typist is not null) {
          yield return Typed(word, typist, typist);
        }
      }
    }

    private sealed record Typist(Language Language, string Code, KeyMap KeyMap);

    private sealed record TypedWord(
        string Source,
        IReadOnlyList<Keystroke>? Keys,
        KeyMap Current,
        KeyMap Intended,
        int Count = 1,
        bool IsEvaluated = true) {
      public string? Shown => Keys is null ? null : Current.Render(Keys);

      public bool IsPositive => Current != Intended;

      // A wrong-layout Word whose keys read the same in both Layouts is not counted, nor one that
      // cannot exist there: AltGr with a key that types nothing ends the Word.
      public bool IsCounted => Keys is not null && Count > 0
          && (!IsPositive || (Shown != Source && !Keys.Any(IsShortcutHere)));

      public bool WaitsIn(KeyMap layout) {
        return Keys is not null && layout.RenderKeys(Keys) is { Waiting: not null };
      }

      public TypedWord WithSpace() {
        return this with { Keys = [.. Keys!, KeyMap.SpaceLike(Keys[^1])] };
      }

      public TypedWord JoinedWith(TypedWord next) {
        return next with {
          Source = $"{Source} {next.Source}",
          Keys = [.. Keys!, .. next.Keys!],
          Count = Count + next.Count,
        };
      }

      // The Words the current Layout makes of the keys: a Space ends one unless it completes a
      // dead key. The last one stands for the source word, which no Correction of it can restore.
      public IEnumerable<TypedWord> Split() {
        if (Keys is null) {
          yield return this;
          yield break;
        }

        int start = 0;
        for (int i = 0; i < Keys.Count; i++) {
          IReadOnlyList<Keystroke> before = Keys.Skip(start).Take(i - start).ToList();
          if (Keys[i] == KeyMap.SpaceLike(Keys[i])
              && Current.RenderKeys(before) is not { Waiting: not null }) {
            yield return this with { Keys = before, Count = 0 };
            start = i + 1;
          }
        }

        yield return this with { Keys = Keys.Skip(start).ToList() };
      }

      private bool IsShortcutHere(Keystroke keystroke) {
        return keystroke.AltGr && !Current.TypesText(keystroke);
      }
    }

    private sealed class Tally(
        WrongLayoutDetector detector,
        Sensitivity sensitivity,
        TypoCorrector typos,
        TypoKinds typoKinds) {
      private readonly List<StreamResult> _streams = [];
      private readonly List<TimeSpan> _latencies = [];
      private readonly Dictionary<string, int> _problems = [];

      public void Stream(string name, bool isPositive, IEnumerable<TypedWord> words) {
        var run = new DeferredRun();
        var history = new List<TypedWord>();
        var corrections = new List<string?>();
        int typoCorrections = 0;
        bool afterCommonWord = false;
        foreach (TypedWord word in AsTyped(words)) {
          // A Layout Switch by the user drops the waiting Words (design D4).
          if (history.Count > 0 && history[^1].Current != word.Current) {
            run.Reset();
            afterCommonWord = false;
          }

          history.Add(word);
          corrections.Add(null);
          if (!word.IsEvaluated) {
            run.Reset();
            afterCommonWord = false;
            continue;
          }

          long start = Stopwatch.GetTimestamp();
          Decision decision = Decide(word);
          IReadOnlyList<string> texts = run.Add(decision)?.Texts ?? [];
          if (typoKinds != TypoKinds.None && texts.Count == 0) {
            // As the engine does (design D3 of correct-typos).
            bool mayHaveTypo = afterCommonWord && decision.Kind == DecisionKind.Keep;
            texts = mayHaveTypo ? WithoutTypo(word) : [];
            typoCorrections += texts.Count;
          }

          afterCommonWord = typoKinds != TypoKinds.None && texts.Count == 0
              && typos.IsCommonWord(word.Shown ?? string.Empty, word.Current.Layout);

          if (word.Keys is not null) {
            _latencies.Add(Stopwatch.GetElapsedTime(start));
          }

          for (int i = 0; i < texts.Count; i++) {
            corrections[history.Count - texts.Count + i] = texts[i];
          }
        }

        _streams.Add(Count(name, isPositive, history, corrections) with {
          TypoCorrections = typoCorrections,
        });
      }

      public AccuracyReport Report(int worstCount) {
        TimeSpan[] sorted = [.. _latencies.Order()];
        IEnumerable<string> worst = _problems.OrderByDescending(pair => pair.Value)
            .ThenBy(pair => pair.Key, StringComparer.Ordinal)
            .Take(worstCount)
            .Select(pair => $"{pair.Value,5}  {pair.Key}");
        return new AccuracyReport(
            sensitivity, _streams, Percentile(sorted, 0.50), Percentile(sorted, 0.99), [.. worst]);
      }

      // Joins Words as the engine does: a Space that only completes a dead key of the current
      // Layout stays in the Word. A user whose own Layout has the dead key types a second Space,
      // which the hook does not hold, so that Word is not evaluated.
      private static IEnumerable<TypedWord> AsTyped(IEnumerable<TypedWord> words) {
        TypedWord? open = null;
        foreach (TypedWord next in words) {
          TypedWord word = next;
          if (open is not null) {
            if (next.Keys is not null && next.Current == open.Current) {
              word = open.JoinedWith(next);
            } else {
              yield return open with { IsEvaluated = false };
            }

            open = null;
          }

          TypedWord[] parts = [.. word.Split()];
          foreach (TypedWord part in parts[..^1]) {
            yield return part;
          }

          word = parts[^1];
          if (!word.WaitsIn(word.Current)) {
            yield return word;
          } else if (word.WaitsIn(word.Intended)) {
            yield return word.WithSpace() with { IsEvaluated = false };
          } else {
            open = word.WithSpace();
          }
        }

        if (open is not null) {
          yield return open with { IsEvaluated = false };
        }
      }

      private static TimeSpan Percentile(TimeSpan[] sorted, double share) {
        return sorted.Length == 0
            ? TimeSpan.Zero
            : sorted[Math.Min(sorted.Length - 1, (int)(sorted.Length * share))];
      }

      private IReadOnlyList<string> WithoutTypo(TypedWord word) {
        string? text =
            typos.Correct(word.Shown ?? string.Empty, word.Current.Layout, typoKinds);
        return text is null ? [] : [text];
      }

      private Decision Decide(TypedWord word) {
        return word.Keys is null
            ? Decision.Keep
            : detector.Decide(word.Keys, word.Current.Layout, sensitivity);
      }

      private StreamResult Count(
          string name, bool positive, List<TypedWord> history, List<string?> corrections) {
        int words = 0;
        int hits = 0;
        for (int i = 0; i < history.Count; i++) {
          TypedWord word = history[i];
          if (!word.IsCounted) {
            continue;
          }

          words += word.Count;
          string? correction = corrections[i];
          bool hit = positive ? correction == word.Source : correction is not null;
          hits += hit ? word.Count : 0;
          if (hit != positive) {
            string outcome = correction is null ? "kept" : $"became \"{correction}\"";
            Note(positive
                ? $"miss   {name}: \"{word.Shown}\" {outcome}, meant \"{word.Source}\""
                : $"false  {name}: \"{word.Source}\" {outcome}");
          }
        }

        return new StreamResult(
            name, positive, words, hits, history.Count(word => word.Keys is null));
      }

      private void Note(string problem) {
        _problems[problem] = _problems.GetValueOrDefault(problem) + 1;
      }
    }
  }
}
