namespace Navpaky.DesktopChecks {
  // One try of a whole line. Late: nothing went wrong but that Navpaky reached a key after its own
  // time limit, where it must leave the text alone. That says how busy the PC was, so the line is
  // played again from an empty box; any other fault is a result. The detail carries no text.
  internal sealed record LineTry(bool Passed, bool Late, string Detail) {
    private const int _mostTries = 3;

    // The details of the tries before this one, each late.
    public IReadOnlyList<string> Earlier { get; private init; } = [];

    public int LateTries => Earlier.Count + (Late ? 1 : 0);

    public static LineTry LateIn(Outcome outcome) {
      return new LineTry(Passed: false, Late: true, outcome.ToString());
    }

    public static LineTry UntilInTime(Func<LineTry> play) {
      var late = new List<string>();
      LineTry line = play();
      while (line.Late && late.Count < _mostTries - 1) {
        late.Add(line.Detail);
        line = play();
      }

      return line with { Earlier = late };
    }

    public override string ToString() {
      return $"late tries {LateTries}, {Detail}"
          + string.Concat(Earlier.Select(detail => $"; late: {detail}"));
    }
  }
}
