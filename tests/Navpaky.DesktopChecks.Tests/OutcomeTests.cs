using Xunit;

namespace Navpaky.DesktopChecks.Tests {
  public sealed class OutcomeTests {
    private static readonly PlayedMove _good = new(
        MoveKind.Type, Seen: true, TextAsExpected: true, LayoutAsExpected: true, HasResult: true);

    private static readonly PlayedMove _dropped =
        _good with { TextAsExpected = false, HasResult = false, Unconfirmed = true };

    [Fact]
    public void AnOutcomePassesWhenEveryPlannedMoveDid() {
      Assert.True(new Outcome([_good, _good], 2).Passed);
      Assert.False(new Outcome([_good], 2).Passed);
      Assert.False(new Outcome([_good, _good with { Seen = false }], 2).Passed);
      Assert.False(new Outcome([_good, _good with { TextAsExpected = false }], 2).Passed);
      Assert.False(new Outcome([_good, _good with { LayoutAsExpected = false }], 2).Passed);
    }

    // Nothing was evaluated, so the text that stayed proves nothing.
    [Fact]
    public void AWordLeftAloneBecauseAKeyWasNotConfirmedDoesNotPass() {
      Assert.False(new Outcome([_dropped with { TextAsExpected = true }], 1).Passed);
    }

    // The privacy guard drops every Word typed in one burst; its keys must arrive all the same.
    [Fact]
    public void AWordTypedAtOnceMayBeDropped() {
      PlayedMove burst = _dropped with { Kind = MoveKind.TypeAtOnce, TextAsExpected = true };
      int tries = 0;

      var outcome = Outcome.UntilConfirmed(() => {
        tries++;
        return new Outcome([_good, burst with { WordsEvaluated = false }, burst], 3);
      });

      Assert.Equal(1, tries);
      Assert.True(outcome.Passed);
      Assert.False(new Outcome([burst with { Seen = false }], 1).Passed);
      Assert.False(new Outcome([burst with { TextAsExpected = false }], 1).Passed);
      Assert.False(new Outcome([burst with { LayoutAsExpected = false }], 1).Passed);
    }

    // A Word that should stay as typed stays so as well when Navpaky never looked at it.
    [Fact]
    public void AWordNavpakyDidNotEvaluateDoesNotPass() {
      Assert.False(new Outcome([_good with { WordsEvaluated = false }], 1).Passed);
    }

    [Fact]
    public void AWordDroppedForAnUnconfirmedKeyIsTypedAgain() {
      int tries = 0;

      var outcome = Outcome.UntilConfirmed(
          () => ++tries == 1 ? new Outcome([_good, _dropped], 2) : new Outcome([_good, _good], 2));

      Assert.Equal(2, tries);
      Assert.True(outcome.Passed);
      Assert.Equal(1, outcome.DroppedBefore);
    }

    [Fact]
    public void ThereAreThreeTriesAtMost() {
      int tries = 0;

      var outcome = Outcome.UntilConfirmed(() => {
        tries++;
        return new Outcome([_dropped], 1);
      });

      Assert.Equal(3, tries);
      Assert.False(outcome.Passed);
    }

    public static TheoryData<string> NotRepeated { get; } =
        ["no unconfirmed key", "a result", "a fault before", "an Undo before",
            "a Hotkey press before"
        ];

    [Theory]
    [MemberData(nameof(NotRepeated))]
    public void AFaultIsNeverTypedAgain(string because) {
      PlayedMove[] moves = because switch {
        "no unconfirmed key" => [_good, _dropped with { Unconfirmed = false }],
        "a result" => [_good, _dropped with { HasResult = true }],
        "a fault before" => [_good with { LayoutAsExpected = false }, _dropped],
        "an Undo before" => [_good with { Kind = MoveKind.Undo }, _dropped],
        _ => [_good with { Kind = MoveKind.Hotkey }, _dropped],
      };
      int tries = 0;

      Outcome.UntilConfirmed(() => {
        tries++;
        return new Outcome(moves, 2);
      });

      Assert.Equal(1, tries);
    }
  }
}
