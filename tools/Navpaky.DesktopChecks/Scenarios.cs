using Navpaky.Core;
using Navpaky.Core.Detection;
using Navpaky.Core.Languages;
using Windows.Win32.UI.Input.KeyboardAndMouse;

namespace Navpaky.DesktopChecks {
  // What the new sets do in a text box. Everything but the user guide's own example and the
  // by-hand items' invented Words comes from the Language Profiles.
  internal static class Scenarios {
    // One Hotkey for every scenario but GoingBackWithShift: taps of Shift in a row could open
    // Sticky Keys.
    public static readonly Hotkey Hotkey =
        Hotkey.Custom(KeyModifiers.Control | KeyModifiers.Alt, (ushort)VIRTUAL_KEY.VK_K);

    public static readonly Settings Correcting = new(Hotkey: Hotkey);
    public static readonly Settings ByHotkey = new(AutoCorrectionEnabled: false, Hotkey: Hotkey);
    public static readonly Settings FixingEarlierWords =
        ByHotkey with { RepeatedHotkeyFixesPreviousWord = true };

    private const int _wordsInLongText = 10;

    private static readonly string[] _numbers = ["2026", "3.5", "12:30"];

    private static readonly Keystroke _space = new(Rehearsal.SpaceScanCode, false, false);

    // As typed; the last has two spaces between two Words.
    public static IReadOnlyList<string> GuideTexts { get; } =
        ["ghbdtn yt vbh", "ghbdtn yt vbh ", "ghbdtn  yt vbh"];

    // One press for each of the three Words, and one more that changes nothing.
    public static Scenario GoingBack(WordFinder finder, string typed) {
      return new Scenario(
          SpecWords.EnglishUs,
          FixingEarlierWords,
          3,
          TypeIn(finder, typed),
          Move.Hotkey,
          Move.Hotkey,
          Move.Hotkey,
          Move.Hotkey);
    }

    // Three presses only: the text typed after each keeps the taps of Shift apart, and a fourth
    // would follow a press that types nothing.
    public static Scenario GoingBackWithShift(WordFinder finder) {
      Scenario scenario = GoingBack(finder, GuideTexts[0]);
      return scenario with {
        Settings = scenario.Settings with { Hotkey = Navpaky.Core.Hotkey.DoubleShift },
        Moves = [.. scenario.Moves.SkipLast(1)],
      };
    }

    public static Scenario UndoOfOneStep(WordFinder finder) {
      return new Scenario(
          SpecWords.EnglishUs,
          FixingEarlierWords,
          4,
          TypeIn(finder, GuideTexts[0]),
          Move.Hotkey,
          Move.Hotkey,
          Move.Undo,
          Move.Hotkey);
    }

    public static Scenario HotkeyAfterCorrection(WordFinder finder) {
      WrongWord word = finder.Corrected(SpecWords.EnglishUs, SpecWords.Russian);
      return new Scenario(
          SpecWords.EnglishUs,
          FixingEarlierWords with { AutoCorrectionEnabled = true },
          2,
          Move.Type([.. word.Keys, _space]),
          Move.Hotkey);
    }

    // The next press corrects the first Word and types the nine after it again, in parts.
    public static Scenario TenWordsButTheFirst(WordFinder finder) {
      string typed = string.Join(
          ' ',
          Enumerable.Repeat(GuideTexts[0].Split(' '), _wordsInLongText)
              .SelectMany(words => words)
              .Take(_wordsInLongText));
      return new Scenario(
          SpecWords.EnglishUs,
          FixingEarlierWords,
          _wordsInLongText - 1,
          [TypeIn(finder, typed), .. Enumerable.Repeat(Move.Hotkey, _wordsInLongText - 1)]);
    }

    // A Word of the Language, one of the other Language in this Layout, and the Undo of it.
    public static Scenario BothWays(WordFinder finder, LayoutId layout, LayoutId beside) {
      return new Scenario(
          beside,
          Correcting,
          3,
          Corrected(finder, beside, layout),
          Corrected(finder, layout, beside),
          Move.Undo);
    }

    public static Scenario HebrewAroundEnglish(WordFinder finder) {
      return new Scenario(
          SpecWords.EnglishUs,
          Correcting,
          3,
          Corrected(finder, SpecWords.EnglishUs, TypingLanguages.Hebrew),
          Corrected(finder, TypingLanguages.Hebrew, SpecWords.EnglishUs),
          Corrected(finder, SpecWords.EnglishUs, TypingLanguages.Hebrew));
    }

    public static Scenario HebrewBetweenEnglish(WordFinder finder) {
      return new Scenario(
          SpecWords.EnglishUs,
          Correcting,
          3,
          Move.Type([.. finder.Kept(SpecWords.EnglishUs).Keys, _space]),
          Corrected(finder, SpecWords.EnglishUs, TypingLanguages.Hebrew),
          Corrected(finder, TypingLanguages.Hebrew, SpecWords.EnglishUs),
          Move.Undo);
    }

    public static Scenario HebrewGoingBack(WordFinder finder) {
      return new Scenario(
          SpecWords.EnglishUs,
          FixingEarlierWords,
          3,
          Move.Type([.. Enumerable.Range(0, 3).SelectMany(_ =>
              finder.Corrected(SpecWords.EnglishUs, TypingLanguages.Hebrew).Keys.Append(_space))]),
          Move.Hotkey,
          Move.Hotkey,
          Move.Hotkey);
    }

    public static Scenario ArmenianOnNumberRow(WordFinder finder) {
      WrongWord word = finder.Corrected(
          SpecWords.EnglishUs, TypingLanguages.Armenian, TypingLanguages.IsOnNumberRow);
      return new Scenario(
          SpecWords.EnglishUs, Correcting, 2, Move.Type([.. word.Keys, _space]), Move.Undo);
    }

    public static Scenario NumbersInEnglish(WordFinder finder) {
      return new Scenario(
          SpecWords.EnglishUs,
          Correcting,
          0,
          [.. _numbers.Select(number => Move.Type([
              .. finder.KeysOf(SpecWords.EnglishUs, number),
              _space,
              .. finder.Kept(SpecWords.EnglishUs).Keys,
              _space]))
          ]);
    }

    // A Correction, and right after it Words that end and begin with an AltGr letter, slowly and
    // as fast as keys can come.
    public static Scenario PolishAltGr(WordFinder finder) {
      Func<WrongWord> ending = () => finder.Kept(TypingLanguages.Polish, keys => keys[^1].AltGr);
      Func<WrongWord> beginning =
          () => finder.Kept(TypingLanguages.Polish, keys => keys[0].AltGr);
      return new Scenario(
          SpecWords.Russian,
          Correcting,
          1,
          Corrected(finder, SpecWords.Russian, TypingLanguages.Polish),
          Move.Type([.. beginning().Keys, _space]),
          Move.Type([.. ending().Keys, _space]),
          Move.TypeAtOnce([.. beginning().Keys, _space]),
          Move.TypeAtOnce([.. ending().Keys, _space]));
    }

    // Meant for Polish, typed in Russian: the Hotkey goes straight to the Polish Layout.
    public static Scenario PolishByHotkey(WordFinder finder) {
      return new Scenario(
          SpecWords.Russian,
          ByHotkey,
          1,
          Move.Type(finder.Corrected(SpecWords.Russian, TypingLanguages.Polish).Keys),
          Move.Hotkey);
    }

    public static Scenario SpanishDeadKey(WordFinder finder) {
      return new Scenario(
          TypingLanguages.Spanish, ByHotkey, 2, TypeTala(finder), Move.Hotkey, Move.Hotkey);
    }

    public static Scenario SpanishDeadKeySelected(WordFinder finder) {
      return new Scenario(
          TypingLanguages.Spanish, ByHotkey, 1, TypeTala(finder), Move.HotkeyOnAllText);
    }

    // The apostrophe is a dead key there: the first Space completes it, the second ends the Word.
    public static Scenario ApostropheThenSpace(WordFinder finder) {
      return new Scenario(
          TypingLanguages.UsInternational,
          Correcting,
          0,
          Move.Type(finder.KeysOf(TypingLanguages.UsInternational, "dogs' ")));
    }

    public static Scenario ToMnemonic(WordFinder finder) {
      return new Scenario(
          SpecWords.EnglishUs,
          Correcting,
          2,
          Corrected(finder, SpecWords.EnglishUs, TypingLanguages.RussianMnemonic),
          Move.Undo);
    }

    // "s" is a dead key in that Layout, so the Word is corrected together with the next one.
    public static Scenario FromMnemonic(WordFinder finder) {
      const string next = "world";
      LayoutId mnemonic = TypingLanguages.RussianMnemonic;
      WrongWord word = finder.EndingInDeadKey(mnemonic, SpecWords.EnglishUs, next);
      return new Scenario(
          mnemonic,
          Correcting,
          2,
          Move.Type([.. word.Keys, .. finder.KeysOf(SpecWords.EnglishUs, $" {next} ")]),
          Move.Undo);
    }

    // Left as typed, corrected by the Hotkey, then at once; the Undo forgets it.
    public static Scenario RareWord(WordFinder finder, LayoutId ukrainian) {
      var typed = Move.Type([.. finder.Learned(SpecWords.Russian, ukrainian).Keys, _space]);
      return new Scenario(
          SpecWords.Russian,
          Correcting,
          3,
          typed,
          Move.Hotkey,
          Move.SwitchTo(SpecWords.Russian),
          typed,
          Move.Undo);
    }

    private static Move Corrected(WordFinder finder, LayoutId typedIn, LayoutId target) {
      return Move.Type([.. finder.Corrected(typedIn, target).Keys, _space]);
    }

    private static Move TypeIn(WordFinder finder, string text) {
      return Move.Type(finder.KeysOf(SpecWords.EnglishUs, text));
    }

    private static Move TypeTala(WordFinder finder) {
      return Move.Type(finder.KeysOf(TypingLanguages.Spanish, "talá"));
    }
  }
}
