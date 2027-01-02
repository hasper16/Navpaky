using Navpaky.Win32.Replacement;
using Xunit;

namespace Navpaky.DesktopChecks.Tests {
  // A line is played again for one reason only: Navpaky reached the key too late, by its own time
  // limit, and so left the text alone.
  public sealed class LineTryTests {
    private static readonly LineTry _passed = new(Passed: true, Late: false, "good");
    private static readonly LineTry _late = new(Passed: false, Late: true, "behind");
    private static readonly LineTry _failed = new(Passed: false, Late: false, "bad");

    private static readonly PlayedMove _good = new(
        MoveKind.Type, Seen: true, TextAsExpected: true, LayoutAsExpected: true, HasResult: true);

    private static readonly PlayedMove _lateMove =
        _good with { Kind = MoveKind.Undo, Seen = false, TextAsExpected = false, Late = true };

    [Fact]
    public void ALateLineIsPlayedAgainAndSaysHowOften() {
      (LineTry last, int played) = Play(_late, _passed);

      Assert.Equal(2, played);
      Assert.True(last.Passed);
      Assert.Equal(1, last.LateTries);
      Assert.Equal("late tries 1, good; late: behind", last.ToString());
    }

    [Fact]
    public void ThreeLateTriesFailTheLine() {
      (LineTry last, int played) = Play(_late, _late, _late, _passed);

      Assert.Equal(3, played);
      Assert.False(last.Passed);
      Assert.Equal(3, last.LateTries);
    }

    [Fact]
    public void AnotherFaultIsNeverPlayedAgain() {
      (LineTry first, int playedFirst) = Play(_failed, _passed);
      (LineTry second, int playedSecond) = Play(_late, _failed, _passed);

      Assert.Equal((1, 2), (playedFirst, playedSecond));
      Assert.False(first.Passed);
      Assert.False(second.Passed);
      Assert.Equal((0, 1), (first.LateTries, second.LateTries));
    }

    [Theory]
    [InlineData(true, true, ReplacementResult.TooLate)]
    [InlineData(false, false, ReplacementResult.TooLate)]
    [InlineData(false, true)]
    [InlineData(false, true, ReplacementResult.Verified)]
    [InlineData(false, true, ReplacementResult.Mismatch)]
    [InlineData(false, true, ReplacementResult.TimedOut)]
    [InlineData(false, true, ReplacementResult.Interrupted)]
    [InlineData(false, true, ReplacementResult.TooLate, ReplacementResult.Verified)]
    [InlineData(false, true, ReplacementResult.Verified, ReplacementResult.TooLate)]
    public void OnlyAnExpectedReplacementThatCameTooLateIsLate(
        bool late, bool expected, params ReplacementResult[] results) {
      Assert.Equal(late, PlayedMove.IsLate(expected, results));
    }

    // An Undo is reported only once it is applied; of every other move Navpaky saw the keys.
    [Theory]
    [InlineData(nameof(MoveKind.Type), false, false)]
    [InlineData(nameof(MoveKind.Type), true, true)]
    [InlineData(nameof(MoveKind.Hotkey), false, false)]
    [InlineData(nameof(MoveKind.Undo), false, true)]
    public void AMoveWhoseKeysDidNotArriveIsNotLate(string move, bool arrived, bool late) {
      MoveKind kind = Enum.Parse<MoveKind>(move);

      Assert.Equal(
          late, PlayedMove.IsLate(kind, arrived, expected: true, [ReplacementResult.TooLate]));
    }

    [Fact]
    public void AnOutcomeIsLateWhenNothingElseWentWrong() {
      Assert.True(new Outcome([_good, _lateMove], 2).Late);
      Assert.False(new Outcome([_good, _lateMove], 2).Passed);
      Assert.False(new Outcome([_good, _good], 2).Late);
      Assert.False(new Outcome([_good with { LayoutAsExpected = false }, _lateMove], 2).Late);
    }

    private static (LineTry Last, int Played) Play(params LineTry[] tries) {
      int played = 0;
      var last = LineTry.UntilInTime(() => tries[played++]);
      return (last, played);
    }
  }
}
