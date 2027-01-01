using Navpaky.Core;
using Navpaky.Core.Detection;
using Navpaky.Core.Languages;
using Xunit;

namespace Navpaky.DesktopChecks.Tests {
  public sealed class RehearsalTests {
    private static readonly Settings _goingBack =
        new(AutoCorrectionEnabled: false, RepeatedHotkeyFixesPreviousWord: true);

    [Theory]
    [InlineData("ghbdtn yt vbh", "ghbdtn yt мир", "ghbdtn не мир", "привет не мир")]
    [InlineData("ghbdtn yt vbh ", "ghbdtn yt мир ", "ghbdtn не мир ", "привет не мир ")]
    [InlineData("ghbdtn  yt vbh", "ghbdtn  yt мир", "ghbdtn  не мир", "привет  не мир")]
    public void EachPressGoesOneWordFurtherBack(
        string typed, string first, string second, string third) {
      Rehearsal run = Typed(_goingBack, FixtureLayouts.English, typed);

      Assert.Equal(typed, run.Text);
      Assert.Equal(first, run.Hotkey().Text);
      LayoutId layout = run.Layout;
      Assert.NotEqual(FixtureLayouts.English, layout);
      Assert.Equal(second, run.Hotkey().Text);
      Assert.Equal(third, run.Hotkey().Text);
      Assert.Equal(third, run.Hotkey().Text);
      Assert.Equal(layout, run.Layout);
      Assert.Equal(3, run.Replacements);
    }

    [Fact]
    public void AnUndoTakesBackOneStepAndTheNextPressGoesOn() {
      Rehearsal run = Typed(_goingBack, FixtureLayouts.English, "ghbdtn yt vbh");

      Assert.Equal("ghbdtn yt мир", run.Hotkey().Hotkey().Undo().Text);
      Assert.Equal("привет yt мир", run.Hotkey().Text);
    }

    [Fact]
    public void TheHotkeyUndoesAnAutoCorrection() {
      Rehearsal run = Typed(
          new Settings(RepeatedHotkeyFixesPreviousWord: true), FixtureLayouts.English, "ghbdtn ");

      Assert.Equal("привет ", run.Text);
      Assert.Equal(FixtureLayouts.Russian, run.Layout);
      Assert.Equal("ghbdtn ", run.Hotkey().Text);
      Assert.Equal(FixtureLayouts.English, run.Layout);
    }

    [Fact]
    public void AWordWithADeadKeyComesBackWhole() {
      var spanish = new LayoutId(0x0000040A);
      LayoutsInstalledChanged installed = FixtureLayouts.With(spanish);
      var run = new Rehearsal(
          FixtureLayouts.Languages, installed, spanish, new Settings(false));
      run.Type(Keys(installed, spanish, "talá"));

      Assert.Equal("talá", run.Text);
      Assert.NotEqual("talá", run.Hotkey().Text);
      Assert.Equal("talá", run.Hotkey().Text);
      Assert.Equal(spanish, run.Layout);
      Assert.NotEqual("talá", run.HotkeyOnAllText().Text);
    }

    private static Rehearsal Typed(Settings settings, LayoutId layout, string text) {
      LayoutsInstalledChanged installed = FixtureLayouts.With();
      return new Rehearsal(FixtureLayouts.Languages, installed, layout, settings)
          .Type(Keys(installed, layout, text));
    }

    private static IReadOnlyList<Keystroke> Keys(
        LayoutsInstalledChanged installed, LayoutId layout, string text) {
      return new KeyFinder(installed.KeyMaps.Single(map => map.Layout == layout)).KeysOf(text)!;
    }
  }
}
