using Navpaky.Win32.Replacement;

namespace Navpaky.DesktopChecks {
  // What one typed Word led to; the text is compared by the caller and never printed.
  internal sealed record Attempt(
      ReplacementResult? Result,
      bool Expected,
      int HeldTriggers,
      int SeenTriggers,
      string? Text,
      bool Landed,
      bool English,
      KeyChecks Keys) {
    private const int _mostTries = 3;

    public bool Replaced => IsReplaced(Result);

    // The privacy guard left the Word alone because a key of it could not be confirmed. A Word
    // with a result was evaluated, so no key was missing from it.
    public bool Dropped => Result is null && Keys.AnyUnconfirmed;

    // The worker saw the Trigger Key and let it pass: a key it never saw proves nothing, and
    // neither does a Word that was dropped for another reason.
    public bool LeftAlone => !Replaced && HeldTriggers == 0 && SeenTriggers > 0 && !Dropped;

    // The tries before this one, each dropped.
    public IReadOnlyList<KeyChecks> Earlier { get; init; } = [];

    // The text alone cannot show a Correction: a Word typed in Russian reads the same.
    public static bool IsReplaced(ReplacementResult? result) {
      return result is ReplacementResult.Verified or ReplacementResult.Retyped;
    }

    public static Attempt UntilConfirmed(Func<Attempt> type) {
      return UntilConfirmed(() => [type()])[0];
    }

    // Types Words that belong together, and all of them again when one was dropped. It never
    // repeats for a missing replacement alone, or when a Word before the dropped one went wrong:
    // that would hide a fault.
    public static Attempt[] UntilConfirmed(Func<Attempt[]> type) {
      var dropped = new List<KeyChecks>();
      while (true) {
        Attempt[] attempts = type();
        int lost = Array.FindIndex(attempts, attempt => attempt.Dropped);
        bool repeat = lost >= 0
            && dropped.Count < _mostTries - 1
            && attempts.Take(lost).All(attempt => attempt.Replaced == attempt.Expected);
        if (!repeat) {
          attempts[0] = attempts[0] with { Earlier = dropped };
          return attempts;
        }

        dropped.Add(attempts[lost].Keys);
      }
    }

    public override string ToString() {
      string earlier = Earlier.Count == 0
          ? string.Empty
          : $", tries dropped before {Earlier.Count} ({string.Join("; ", Earlier)})";
      return $"replacement {Result?.ToString() ?? "none"}, Trigger Keys held {HeldTriggers} "
          + $"of {SeenTriggers}, switch landed {Landed}, English (US) before typing {English}, "
          + $"{Keys}{earlier}";
    }
  }
}
