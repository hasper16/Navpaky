using System.Diagnostics;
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

    private readonly WrongLayoutDetector _detector;
    private readonly IReadOnlyList<Typist> _typists;

    private AccuracyHarness(IReadOnlyList<Typist> typists, LanguageSet profiles) {
      _typists = typists;
      _detector = new WrongLayoutDetector(typists.Select(typist => new DetectionLayout(
          typist.KeyMap,
          profiles.LoadAll().Single(profile => profile.Language == typist.Language))));
    }

    /// <summary>
    /// Creates a harness for a set of Layouts from their captured Key Maps.
    /// </summary>
    /// <param name="set">The Layouts that are active.</param>
    /// <param name="profiles">The Language Profiles.</param>
    /// <param name="keyMapFolder">The folder that holds the Key Map files.</param>
    /// <returns>The harness.</returns>
    public static AccuracyHarness Create(
        LayoutSet set, LanguageSet profiles, string keyMapFolder) {
      Typist[] typists = [.. set.Layouts.Select(layout => new Typist(
          layout.Language, layout.Code, ReadKeyMap(keyMapFolder, layout.Klid)))];
      return new AccuracyHarness(typists, profiles);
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
      var tally = new Tally(_detector, sensitivity);
      foreach (Typist typist in _typists) {
        string[] words =
            [.. natural.Where(p => p.Language == typist.Language).SelectMany(Words)];
        tally.Stream(
            $"{typist.Code} typed correctly",
            isPositive: false,
            words.Select(word => Typed(word, typist, typist)));
        foreach (Typist wrong in _typists.Where(other => other != typist)) {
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

      tally.Stream("technical", isPositive: false, technical.SelectMany(TechnicalWords));
      return tally.Report(_worstCount);
    }

    private static KeyMap ReadKeyMap(string folder, string klid) {
      using FileStream stream = File.OpenRead(Path.Join(folder, $"{klid}.json"));
      return KeyMapJson.Read(stream);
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

    // Latin words are typed in English (US); words of a Language outside the set are left out.
    private IEnumerable<TypedWord> TechnicalWords(Passage passage) {
      foreach (string word in Words(passage)) {
        Language language =
            word.Any(char.IsAsciiLetter) ? Language.English : passage.Language;
        if (_typists.FirstOrDefault(typist => typist.Language == language) is { } typist) {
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

    private sealed class Tally(WrongLayoutDetector detector, Sensitivity sensitivity) {
      private readonly List<StreamResult> _streams = [];
      private readonly List<TimeSpan> _latencies = [];
      private readonly Dictionary<string, int> _problems = [];

      public void Stream(string name, bool isPositive, IEnumerable<TypedWord> words) {
        var run = new DeferredRun();
        var history = new List<TypedWord>();
        var corrections = new List<string?>();
        foreach (TypedWord word in AsTyped(words)) {
          // A Layout Switch by the user drops the waiting Words (design D4).
          if (history.Count > 0 && history[^1].Current != word.Current) {
            run.Reset();
          }

          history.Add(word);
          corrections.Add(null);
          if (!word.IsEvaluated) {
            run.Reset();
            continue;
          }

          IReadOnlyList<string> texts = run.Add(Decide(word))?.Texts ?? [];
          for (int i = 0; i < texts.Count; i++) {
            corrections[history.Count - texts.Count + i] = texts[i];
          }
        }

        _streams.Add(Count(name, isPositive, history, corrections));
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

      private Decision Decide(TypedWord word) {
        if (word.Keys is null) {
          return Decision.Keep;
        }

        long start = Stopwatch.GetTimestamp();
        Decision decision = detector.Decide(
            word.Keys, word.Current.Layout, sensitivity);
        _latencies.Add(Stopwatch.GetElapsedTime(start));
        return decision;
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
