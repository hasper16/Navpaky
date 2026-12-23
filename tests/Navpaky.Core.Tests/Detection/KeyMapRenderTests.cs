using Navpaky.Core.Detection;
using Navpaky.Core.Languages;
using Xunit;

namespace Navpaky.Core.Tests.Detection {
  public sealed class KeyMapRenderTests {
    // The Brazilian ABNT C1 key: no Layout in the fixtures lists it.
    private const ushort _noLayoutKey = 0x73;

    private static readonly Keystroke _space = new(0x39, Shift: false, CapsLock: false);

    [Theory]
    [InlineData("ghbdtn", "привет")]
    [InlineData(",tp", "без")]
    [InlineData("Ghbdtn", "Привет")]
    [InlineData("ghbdtn?", "привет,")]
    public void RendersEnglishKeystrokesInRussian(string typed, string expected) {
      IReadOnlyList<Keystroke> word = Type(KeyMapFixtures.EnglishUs, typed);

      Assert.Equal(expected, KeyMapFixtures.Russian.Render(word));
    }

    [Fact]
    public void CapsLockRendersCapitals() {
      IReadOnlyList<Keystroke>? word = KeyMapFixtures.EnglishUs.Type("GHBDTN", capsLock: true);

      Assert.NotNull(word);
      Assert.All(word, keystroke => Assert.False(keystroke.Shift));
      Assert.Equal("ПРИВЕТ", KeyMapFixtures.Russian.Render(word));
    }

    [Fact]
    public void ShiftWithCapsLockRendersSmallLetters() {
      IReadOnlyList<Keystroke> word = [new(0x22, Shift: true, CapsLock: true)];

      Assert.Equal("п", KeyMapFixtures.Russian.Render(word));
    }

    [Fact]
    public void CapsLockLeavesDigitKeysAlone() {
      IReadOnlyList<Keystroke> word = [new(0x02, Shift: false, CapsLock: true)];

      Assert.Equal("1", KeyMapFixtures.Russian.Render(word));
    }

    [Fact]
    public void RendersTheSameKeystrokesInEveryLayout() {
      IReadOnlyList<Keystroke> word = Type(KeyMapFixtures.Ukrainian, "привіт");

      Assert.Equal("привыт", KeyMapFixtures.Russian.Render(word));
      Assert.Equal("ghbdsn", KeyMapFixtures.EnglishUs.Render(word));
    }

    [Fact]
    public void DeadKeyWithoutItsCombinationsIsNotRendered() {
      var map = new KeyMap(new LayoutId(0x00000407), [
          new KeyMapEntry(0x29, "^", "°", false, DeadNormal: true, DeadShifted: false),
          new KeyMapEntry(0x10, "q", "Q", true, false, false)]);

      Assert.Equal("°q", map.Render([new(0x29, true, false), new(0x10, false, false)]));
      Assert.Null(map.Render([new(0x29, false, false), new(0x10, false, false)]));
    }

    [Fact]
    public void DeadKeyOfTheOtherLayoutCombines() {
      IReadOnlyList<Keystroke> word = Type(KeyMapFixtures.EnglishUs, "caf'e");

      Assert.Equal("café", KeyMapFixtures.Spanish.Render(word));
    }

    [Fact]
    public void DeadKeyThatDoesNotCombineGivesItsAccent() {
      IReadOnlyList<Keystroke> word = Type(KeyMapFixtures.EnglishUs, "don't");

      Assert.Equal("don´t", KeyMapFixtures.Spanish.Render(word));
    }

    [Fact]
    public void AccentNeedsNoSpaceBeforeALetterItDoesNotCombineWith() {
      IReadOnlyList<Keystroke> word = Type(KeyMapFixtures.Spanish, "don´t");

      Assert.Equal("don't", KeyMapFixtures.EnglishUs.Render(word));
    }

    [Fact]
    public void AccentBeforeALetterItCombinesWithNeedsASpace() {
      IReadOnlyList<Keystroke> word = Type(KeyMapFixtures.Spanish, "´a");

      Assert.Equal(3, word.Count);
      Assert.Equal("´a", KeyMapFixtures.Spanish.Render(word));
    }

    [Fact]
    public void WaitingDeadKeyIsRenderedButNotOnScreen() {
      IReadOnlyList<Keystroke> word = Type(KeyMapFixtures.EnglishUs, "dogs'");

      Assert.Equal("dogs´", KeyMapFixtures.Spanish.Render(word));
      Assert.Null(KeyMapFixtures.Spanish.RenderOnScreen(word));
      Assert.Equal("dogs'", KeyMapFixtures.EnglishUs.RenderOnScreen(word));
    }

    [Fact]
    public void SpaceCompletesADeadKey() {
      IReadOnlyList<Keystroke> word = [
          .. Type(KeyMapFixtures.EnglishUs, "dogs'"),
          _space,
          .. Type(KeyMapFixtures.EnglishUs, "a")];

      Assert.Equal("dogs´a", KeyMapFixtures.Spanish.RenderOnScreen(word));
      Assert.Equal("dogs' a", KeyMapFixtures.EnglishUs.RenderOnScreen(word));
    }

    // Windows decides what two dead keys in a row give; Navpaky does not guess.
    [Fact]
    public void TwoDeadKeysInARowAreNotRendered() {
      Assert.Null(KeyMapFixtures.Spanish.Render(Type(KeyMapFixtures.EnglishUs, "''")));
    }

    [Fact]
    public void ChainedDeadKeyIsNotRendered() {
      var map = new KeyMap(
          new LayoutId(0x00000407),
          [
              new KeyMapEntry(0x29, "^", "°", false, DeadNormal: true, DeadShifted: false),
              new KeyMapEntry(0x10, "q", "Q", true, false, false),
          ],
          [new DeadKey("^", new Dictionary<string, string> { ["q"] = string.Empty })]);

      Assert.Null(map.Render([new(0x29, false, false), new(0x10, false, false)]));
    }

    [Theory]
    [InlineData("są", false)]
    [InlineData("SĄ", true)]
    [InlineData("Źdźbło", false)]
    public void AltGrLettersAreRendered(string text, bool capsLock) {
      IReadOnlyList<Keystroke>? word = KeyMapFixtures.Polish.Type(text, capsLock);

      Assert.NotNull(word);
      Assert.Equal(text, KeyMapFixtures.Polish.Render(word));
      Assert.Null(KeyMapFixtures.EnglishUs.Render(word));
    }

    // Backspace may remove only the vowel point, so the Word could not be followed.
    [Fact]
    public void CombiningMarkWithAltGrIsNotRendered() {
      KeyMap hebrew = KeyMapFixtures.Load("0002040D");
      KeyMapEntry point = hebrew.Entries.First(entry => entry.AltGr == "\u05B8");

      Assert.Null(hebrew.Render([new(point.ScanCode, false, false, AltGr: true)]));
    }

    [Fact]
    public void CapsLockCanHaveItsOwnText() {
      Assert.Equal("ě", KeyMapFixtures.Czech.Render([new(0x03, false, CapsLock: false)]));
      Assert.Equal("Ě", KeyMapFixtures.Czech.Render([new(0x03, false, CapsLock: true)]));
      Assert.Equal("2", KeyMapFixtures.Czech.Render([new(0x03, true, CapsLock: false)]));
    }

    [Fact]
    public void AltGrOnAKeyWithoutAltGrTextIsNotRendered() {
      Assert.Null(KeyMapFixtures.Russian.Render([new(0x16, false, false, AltGr: true)]));
      Assert.False(KeyMapFixtures.Russian.TypesText(new(0x16, false, false, AltGr: true)));
      Assert.True(KeyMapFixtures.Polish.TypesText(new(0x1E, false, false, AltGr: true)));
    }

    [Fact]
    public void UnknownKeyIsNotRendered() {
      Assert.Null(KeyMapFixtures.Russian.Render([new(_noLayoutKey, false, false)]));
    }

    [Fact]
    public void TextWithAKeyTheLayoutLacksCannotBeTyped() {
      Assert.Null(KeyMapFixtures.EnglishUs.Type("п", capsLock: false));
    }

    private static IReadOnlyList<Keystroke> Type(KeyMap map, string text) {
      return map.Type(text, capsLock: false) ?? throw new ArgumentException(text);
    }
  }
}
