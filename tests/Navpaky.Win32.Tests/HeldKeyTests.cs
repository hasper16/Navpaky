using Navpaky.Win32.Keyboard;
using Navpaky.Win32.Replacement;
using Xunit;

namespace Navpaky.Win32.Tests {
  public sealed class HeldKeyTests {
    // Spec text-replacement: the Ctrl+Z of a stopped Undo could reach another window.
    [Theory]
    [InlineData(ReplacementResult.Verified)]
    [InlineData(ReplacementResult.Retyped)]
    [InlineData(ReplacementResult.Cut)]
    public void CtrlZOfAnUndoThatChangedTextStaysHere(ReplacementResult result) {
      Assert.False(HeldKey.GoesOn(Holding.UndoRequest, result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(ReplacementResult.Mismatch)]
    [InlineData(ReplacementResult.TooLate)]
    public void CtrlZThatUndidNothingGoesOn(ReplacementResult? result) {
      Assert.True(HeldKey.GoesOn(Holding.UndoRequest, result));
    }

    [Theory]
    [InlineData(ReplacementResult.Cut)]
    [InlineData(ReplacementResult.Verified)]
    public void KeyOfACorrectionGoesOnAlsoWhenTheTypingStopped(ReplacementResult result) {
      Assert.True(HeldKey.GoesOn(Holding.Held, result));
      Assert.True(HeldKey.GoesOn(Holding.HotkeyTap, result));
    }

    [Fact]
    public void CombinationHotkeyNeverGoesOn() {
      Assert.False(HeldKey.GoesOn(Holding.Hotkey, null));
    }
  }
}
