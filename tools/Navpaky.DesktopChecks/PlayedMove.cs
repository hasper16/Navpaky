using Navpaky.Win32.Replacement;

namespace Navpaky.DesktopChecks {
  // What one move led to on the desktop. Seen: the worker got its keys or its request, and the
  // replacement the engine makes of it was applied. WordsEvaluated: the worker evaluated as many
  // Words as the engine did. The detail carries no text.
  internal sealed record PlayedMove(
      MoveKind Kind,
      bool Seen,
      bool TextAsExpected,
      bool LayoutAsExpected,
      bool HasResult,
      bool Unconfirmed = false,
      bool WordsEvaluated = true,
      bool Late = false,
      string Detail = "") {
    // The privacy guard left the Word alone because a key of it could not be confirmed. Keys sent
    // at once are never confirmed, so there it is what should happen.
    public bool Dropped => !AtOnce && Unconfirmed && !HasResult;

    public bool Passed => Seen && TextAsExpected && LayoutAsExpected && !Dropped
        && (AtOnce || WordsEvaluated);

    public bool AtOnce => Kind == MoveKind.TypeAtOnce;

    // Only where the engine alone replaces something: an attempt nobody expected is a fault.
    public static bool IsLate(bool expected, IReadOnlyList<ReplacementResult> results) {
      return expected && results is [ReplacementResult.TooLate];
    }

    // An Undo is reported only once it is applied, so a late one never shows as arrived.
    public static bool IsLate(
        MoveKind kind, bool arrived, bool expected, IReadOnlyList<ReplacementResult> results) {
      return (arrived || kind == MoveKind.Undo) && IsLate(expected, results);
    }
  }
}
