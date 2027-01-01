namespace Navpaky.DesktopChecks {
  // What the moves of one scenario led to; playing stops at the first that went wrong.
  internal sealed record Outcome(IReadOnlyList<PlayedMove> Moves, int Planned) {
    private const int _mostTries = 3;

    public bool Passed => Moves.Count == Planned && Moves.All(move => move.Passed);

    // Every move was right until one that Navpaky reached too late.
    public bool Late => Moves[^1].Late && Moves.SkipLast(1).All(move => move.Passed);

    // The tries before this one, each ended by a dropped Word.
    public int DroppedBefore { get; private init; }

    // Nothing but the dropped Word went wrong. An Undo makes its Word a Protected Word, and the
    // Hotkey can make one a Learned Word, so after either the same moves would lead elsewhere.
    public bool CanBeRepeated => Moves[^1].Dropped
        && Moves.SkipLast(1).All(move =>
            move.Passed && move.Kind is not (MoveKind.Undo or MoveKind.Hotkey));

    public static Outcome UntilConfirmed(Func<Outcome> play) {
      Outcome outcome = play();
      int dropped = 0;
      while (outcome.CanBeRepeated && dropped < _mostTries - 1) {
        dropped++;
        outcome = play();
      }

      return outcome with { DroppedBefore = dropped };
    }

    public override string ToString() {
      return $"moves as in the engine {Moves.Count(move => move.Passed)} of {Planned}, "
          + $"tries dropped before {DroppedBefore}, last move {Moves[^1].Kind}: "
          + Moves[^1].Detail;
    }
  }
}
