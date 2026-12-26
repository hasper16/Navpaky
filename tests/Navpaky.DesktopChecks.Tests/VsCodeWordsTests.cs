using Navpaky.DesktopChecks;
using Navpaky.Win32.Keyboard;
using Navpaky.Win32.Replacement;
using Xunit;

namespace Navpaky.DesktopChecks.Tests {
  // Line 5.4: two Mismatches, then a replacement; a Word dropped for an unconfirmed key counts as
  // neither.
  public sealed class VsCodeWordsTests {
    private const ReplacementResult _mismatch = ReplacementResult.Mismatch;
    private const ReplacementResult _retyped = ReplacementResult.Retyped;

    [Fact]
    public void TwoMismatchesThenARetypedWordPass() {
      Assert.Equal(VsCodeVerdict.TypeNext, Judge(_mismatch, _mismatch));
      Assert.Equal(VsCodeVerdict.Passed, Judge(_mismatch, _mismatch, _retyped));
    }

    [Fact]
    public void ADroppedWordIsNotAMismatch() {
      Assert.Equal(VsCodeVerdict.TypeNext, Judge(_mismatch, null, _mismatch));
      Assert.Equal(VsCodeVerdict.Passed, Judge(_mismatch, null, _mismatch, _retyped));
    }

    [Fact]
    public void AWordWithoutAResultOrAnUnconfirmedKeyFails() {
      VsCodeVerdict verdict = VsCodeWords.Judge([(_mismatch, default), (null, default)]);

      Assert.Equal(VsCodeVerdict.Failed, verdict);
    }

    [Theory]
    [InlineData(ReplacementResult.TooLate)]
    [InlineData(ReplacementResult.FocusMoved)]
    public void AnyOtherResultFails(ReplacementResult other) {
      Assert.Equal(VsCodeVerdict.Failed, Judge(_mismatch, other));
    }

    [Fact]
    public void AThirdMismatchFails() {
      Assert.Equal(VsCodeVerdict.Failed, Judge(_mismatch, _mismatch, _mismatch));
    }

    [Fact]
    public void RetypingBeforeTheSecondMismatchFails() {
      Assert.Equal(VsCodeVerdict.Failed, Judge(_mismatch, _retyped));
    }

    [Fact]
    public void TheNumberOfWordsIsBounded() {
      Assert.Equal(VsCodeVerdict.TypeNext, Judge(null, null, null, null, null));
      Assert.Equal(VsCodeVerdict.Failed, Judge(null, null, null, null, null, null));
    }

    // A missing result here comes with an unconfirmed key.
    private static VsCodeVerdict Judge(params ReplacementResult?[] results) {
      var dropped = new KeyChecks(new KeyRejects(1, 0, 0), 5);
      return VsCodeWords.Judge(
          [.. results.Select(result => (result, result is null ? dropped : default))]);
    }
  }
}
