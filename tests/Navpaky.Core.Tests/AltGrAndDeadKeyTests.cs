using Navpaky.Core.Detection;
using Navpaky.Core.Tests.Detection;
using Navpaky.Core.Words;
using Xunit;

namespace Navpaky.Core.Tests {
  // Design D4 and D6 of support-altgr-and-dead-keys. In the Spanish Layout the key that types an
  // apostrophe in English (US) is the acute dead key.
  public sealed class AltGrAndDeadKeyTests {
    private readonly List<string?> _evaluated = [];

    [Fact]
    public void AltGrLetterExtendsTheWord() {
      Typist typist = Typing(KeyMapFixtures.Polish).Type("s").AltGr('a');

      Assert.Equal("są", KeyMapFixtures.Polish.Render(typist.Engine.Word));
    }

    [Fact]
    public void AltGrWithAKeyThatTypesNothingIsAShortcut() {
      Assert.Empty(Typing(KeyMapFixtures.Polish).Type("s").AltGr('q').Engine.Word);
      Assert.Empty(Typing(KeyMapFixtures.EnglishUs).Type("s").AltGr('a').Engine.Word);
    }

    [Theory]
    [InlineData(KeyKind.Space)]
    [InlineData(KeyKind.Backspace)]
    [InlineData(KeyKind.Enter)]
    public void AltGrWithAnotherKeyIsAShortcut(KeyKind kind) {
      Typist typist = Typing(KeyMapFixtures.Polish).Type("so");
      typist.Send(new KeyDown(
          TimeSpan.FromSeconds(12), new(0x39, false, false, AltGr: true), kind, KeyModifiers.None));

      Assert.Empty(typist.Engine.Word);
      Assert.Empty(_evaluated);
    }

    // Windows reports the added left Ctrl and right Alt as Modifier keys.
    [Fact]
    public void PressingAltGrItselfKeepsTheWord() {
      Typist typist = Typing(KeyMapFixtures.Polish).Type("s");
      typist.Send(new KeyDown(
          TimeSpan.FromSeconds(12),
          new(0x38, false, false, AltGr: true),
          KeyKind.Modifier,
          KeyModifiers.None));

      Assert.Single(typist.Engine.Word);
    }

    [Theory]
    [InlineData("t'a", "t")]
    [InlineData("t'", "t")]
    [InlineData("ta", "t")]
    public void BackspaceRemovesTheKeysOfTheLastCharacter(string typed, string left) {
      Typist typist = Typing(KeyMapFixtures.Spanish).Type(typed).Press(KeyKind.Backspace);

      Assert.Equal(left, KeyMapFixtures.Spanish.RenderOnScreen(typist.Engine.Word));
    }

    [Fact]
    public void WordWithHalfAnUncombinedAccentErasedIsNotKept() {
      Typist typist = Typing(KeyMapFixtures.Spanish)
          .Type("'x").Press(KeyKind.Backspace).Type("ta").Hold(KeyKind.Space);

      Assert.Empty(_evaluated);
      Assert.Empty(typist.Actions);
    }

    [Fact]
    public void SpaceThatCompletesADeadKeyStaysInTheWord() {
      Typist typist = Typing(KeyMapFixtures.UsInternational).Type("dogs'").Hold(KeyKind.Space);

      Assert.Equal("dogs'", KeyMapFixtures.UsInternational.RenderOnScreen(typist.Engine.Word));
      Assert.Empty(_evaluated);

      // The hook holds a Trigger Key only right after a character key, so not this one.
      typist.Press(KeyKind.Space);

      Assert.Empty(typist.Engine.Word);
      Assert.Empty(_evaluated);
    }

    // Two words are one Word in Spanish, where the first ends with a dead key. The word lists
    // still get single words.
    [Fact]
    public void WordsJoinedByADeadKeyAreLearnedApart() {
      Typist typist = JoinedAfterHotkey();

      Assert.Equal(
          ["добрах", "плимо"],
          typist.Engine.Words.Snapshot().Learned.Select(word => word.Text).Order());
    }

    [Fact]
    public void UndoneWordWithACompletedDeadKeyIsProtectedWithoutASpace() {
      Typist typist = JoinedAfterHotkey().RequestUndo().Finish();

      WordListsDocument lists = typist.Engine.Words.Snapshot();
      Assert.Empty(lists.Learned);
      Assert.DoesNotContain(' ', Assert.Single(lists.Protected).Text);
    }

    [Fact]
    public void EnterAfterADeadKeyEndsTheWordWithoutADecision() {
      Typist typist = Typing(KeyMapFixtures.Spanish).Type("dogs'").Hold(KeyKind.Enter);

      Assert.Empty(typist.Engine.Word);
      Assert.Empty(typist.Actions);
      Assert.Empty(_evaluated);

      typist.Type("ta").Hold(KeyKind.Space);

      Assert.Equal(["ta"], _evaluated);
    }

    [Fact]
    public void WordAfterADeadKeyLeftWaitingIsNotKept() {
      Action<Typist>[] endings = [
          typist => typist.Wait(TimeSpan.FromSeconds(3)),
          typist => typist.Click(),
          typist => typist.Click().Wait(TimeSpan.FromSeconds(3)),
          typist => typist.Click().Press(KeyKind.Navigation),
          typist => typist.Focus(),
          typist => typist.Press(KeyKind.Navigation),
          typist => typist.Chord(KeyModifiers.Control, 'c')];
      foreach (Action<Typist> end in endings) {
        Typist typist = Typing(KeyMapFixtures.Spanish).Type("'");
        end(typist);

        typist.Type("este").Hold(KeyKind.Space);

        Assert.Empty(_evaluated);

        typist.Type("ta").Hold(KeyKind.Space);

        Assert.Equal(["ta"], _evaluated);
        _evaluated.Clear();
      }
    }

    // The Word after the first click is ignored, so it has no Keystrokes that show its dead key.
    [Fact]
    public void WordAfterADeadKeyLeftWaitingInAnIgnoredWordIsNotKept() {
      Typist typist = Typing(KeyMapFixtures.Spanish).Type("'").Click().Type("x'").Click();

      typist.Type("este").Hold(KeyKind.Space);

      Assert.Empty(_evaluated);

      typist.Type("'").Click().Type("x'a").Click().Type("ta").Hold(KeyKind.Space);

      Assert.Equal(["ta"], _evaluated);
    }

    [Fact]
    public void HotkeyAfterADeadKeyOnlySwitchesTheLayout() {
      Typist typist = Typing(KeyMapFixtures.Spanish).Type("dogs'").Hotkey();

      Assert.Equal([new SwitchLayout(KeyMapFixtures.EnglishUs.Layout)], typist.Actions);
    }

    [Fact]
    public void HotkeyRendersADeadKeyOfTheOtherLayout() {
      Typist typist = new Typist(new Settings())
          .Install(KeyMapFixtures.EnglishUs, KeyMapFixtures.Spanish).Type("tal'a").Hotkey();

      Assert.Equal([new ReplaceText("tal'a", "talá")], typist.Actions);
    }

    [Fact]
    public void CorrectionAndUndoCountCharactersNotKeys() {
      var typist = new Typist((_, _) =>
          Decision.Correct(KeyMapFixtures.EnglishUs.Layout, "tal'a"));
      typist.Install(KeyMapFixtures.Spanish, KeyMapFixtures.EnglishUs)
          .Type("tal'a").Hold(KeyKind.Space).Finish().RequestUndo();

      Assert.Equal(
          [new ReplaceText("talá", "tal'a"), new ReplaceText("tal'a ", "talá ")],
          typist.Actions.OfType<ReplaceText>());
    }

    // "добрах плимо" typed in the Spanish Layout and corrected with the Hotkey.
    private static Typist JoinedAfterHotkey() {
      return new Typist(new Settings())
          .Install(KeyMapFixtures.Spanish, KeyMapFixtures.UkrainianEnhanced)
          .Type("lj,hf[").Hold(KeyKind.Space).Type("gkbvj").Hotkey().Finish();
    }

    // Keeps every Word and notes how it reads in the current Layout.
    private Typist Typing(KeyMap layout) {
      var typist = new Typist((word, _) => {
        _evaluated.Add(layout.RenderOnScreen(word));
        return Decision.Keep;
      });
      KeyMap other = layout == KeyMapFixtures.EnglishUs
          ? KeyMapFixtures.Russian
          : KeyMapFixtures.EnglishUs;
      return typist.Install(layout, other);
    }
  }
}
