using Navpaky.DesktopChecks;
using Navpaky.Win32.Keyboard;
using Navpaky.Win32.Replacement;
using Xunit;

namespace Navpaky.DesktopChecks.Tests {
  // A Word is typed again only when the worker's own counters say that an unconfirmed key dropped
  // it. Anything else, above all "no replacement" alone, is a result to judge.
  public sealed class AttemptTests {
    private static readonly KeyChecks _confirmed = new(default, 10);
    private static readonly KeyChecks _unconfirmed = new(new KeyRejects(0, 1, 0), 52);
    private static readonly Attempt _corrected =
        new(ReplacementResult.Verified, true, 1, 1, "text", true, true, _confirmed);

    private static readonly Attempt _missed = _corrected with { Result = null };
    private static readonly Attempt _dropped = _missed with { Keys = _unconfirmed };

    [Fact]
    public void ADroppedWordIsTypedAgainAndTheLineSaysWhy() {
      (Attempt last, int typed) = Type(_dropped, _corrected);

      Assert.Equal(2, typed);
      Assert.True(last.Replaced);
      Assert.Contains("tries dropped before 1 (keys", last.ToString(), StringComparison.Ordinal);
      Assert.Contains("during the check 1", last.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void NoReplacementAloneIsNeverRepeated() {
      (Attempt last, int typed) = Type(_missed, _corrected);

      Assert.Equal(1, typed);
      Assert.False(last.Replaced);
    }

    [Fact]
    public void AResultIsNeverRepeatedEvenWithAnUnconfirmedKey() {
      Attempt late = _dropped with { Result = ReplacementResult.TooLate };

      (Attempt last, int typed) = Type(late, _corrected);

      Assert.Equal(1, typed);
      Assert.Equal(late.Result, last.Result);
    }

    [Fact]
    public void TheNumberOfTriesIsBounded() {
      (Attempt last, int typed) = Type(_dropped, _dropped, _dropped, _corrected);

      Assert.Equal(3, typed);
      Assert.False(last.Replaced);
    }

    [Fact]
    public void ADroppedWordWasNotLeftAlone() {
      Attempt left = _missed with { Expected = false, HeldTriggers = 0 };

      Assert.True(left.LeftAlone);
      Assert.False((left with { Keys = _unconfirmed }).LeftAlone);
    }

    [Fact]
    public void ADroppedSecondWordDoesNotHideAFaultInTheFirst() {
      Attempt[][] runs = [[_missed, _dropped], [_corrected, _corrected]];
      int typed = 0;

      Attempt[] last = Attempt.UntilConfirmed(() => runs[typed++]);

      Assert.Equal(1, typed);
      Assert.False(last[0].Replaced);
    }

    [Fact]
    public void ADroppedFirstWordRepeatsTheSequence() {
      Attempt[][] runs = [[_dropped, _missed], [_corrected, _corrected]];
      int typed = 0;

      Attempt[] last = Attempt.UntilConfirmed(() => runs[typed++]);

      Assert.Equal(2, typed);
      Assert.All(last, attempt => Assert.True(attempt.Replaced));
    }

    [Fact]
    public void ASwitchTheWorkerDidNotSeeIsPrintedAndNotRepeated() {
      (Attempt last, int typed) = Type(_missed with { Landed = false }, _corrected);

      Assert.Equal(1, typed);
      Assert.Contains(
          "switch landed False, English (US) before typing True",
          last.ToString(),
          StringComparison.Ordinal);
    }

    private static (Attempt Last, int Typed) Type(params Attempt[] attempts) {
      int typed = 0;
      Attempt last = Attempt.UntilConfirmed(() => attempts[typed++]);
      return (last, typed);
    }
  }
}
