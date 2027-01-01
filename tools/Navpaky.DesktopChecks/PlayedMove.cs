namespace Navpaky.DesktopChecks {
  // What one move led to on the desktop. Seen: the worker got its keys or its request, and the
  // replacement the engine makes of it was applied. The detail carries no text.
  internal sealed record PlayedMove(
      MoveKind Kind,
      bool Seen,
      bool TextAsExpected,
      bool LayoutAsExpected,
      bool HasResult,
      bool Unconfirmed = false,
      string Detail = "") {
    // The privacy guard left the Word alone because a key of it could not be confirmed.
    public bool Dropped => Unconfirmed && !HasResult;

    public bool Passed => Seen && TextAsExpected && LayoutAsExpected && !Dropped;
  }
}
