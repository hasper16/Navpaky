using Navpaky.Core.Detection;
using Navpaky.Core.Languages;
using Navpaky.Core.Tests.Languages;
using Xunit;

namespace Navpaky.Core.Tests.Detection {
  // Layouts with letters on digit, slash and Shift keys. "сәлем", "ნაშრომი", "привет" and "է"
  // come from the spec; the other words are invented.
  public sealed class OtherScriptTests {
    private static readonly DetectionLayout _english =
        Invented("en", "00000409", "abcdefghijklmnopqrstuvwxyz", "plimo");

    private static readonly DetectionLayout _kazakh = Invented(
        "kk", "0000043F", "аәбвгғдеёжзийкқлмнңоөпрстуұүфхһцчшщъыіьэюя", "сәлем", "ьзі");

    [Theory]
    [InlineData("c2ktv", "сәлем")]
    [InlineData("C@KTV", "СӘЛЕМ")]
    public void LettersOnDigitKeysAreNoCode(string typed, string expected) {
      AssertDecision(expected, typed, _english, _kazakh);
    }

    // The full stop of the Kazakh Layout is on the 7 key; the question mark of the Armenian
    // Typewriter Layout is on the 6 key and stands inside the word.
    [Fact]
    public void PunctuationOnDigitKeysIsNoCode() {
      DetectionLayout armenian = Invented(
          "hy", "0003042B", "աբգդեզէըթժիլխծկհձղճմյնշոչպջռսվտրցւփքօֆև", "զորին");

      AssertDecision("сәлем.", "c2ktv7", _english, _kazakh);
      AssertDecision("զո՞րին", Typed(armenian, "զո՞րին"), _english, armenian);
    }

    // A Word that is only plausible waits for the next one; as code it would end the waiting run.
    [Fact]
    public void PlausibleWordWithItsFullStopOnADigitKeyWaits() {
      LanguageProfile profile = TestProfiles.Load("""
          {
            "format": 1, "code": "kk", "displayName": "kk", "layoutIds": ["0000043F"],
            "alphabet": "әзм", "words1": [], "words2": [], "commonWords": ["ммм"],
            "bigrams": {"зм": 0.5, "мз": 0.5, "әз": 0.5},
            "trigrams": {"змз": 0.5, "мзм": 0.5, "әзм": 0.5, "змм": 0.5}
          }
          """);
      var kazakh = new DetectionLayout(KeyMapFixtures.Load("0000043F"), profile);

      AssertKind(DecisionKind.Defer, Typed(kazakh, "змзм."), _english, kazakh);
      AssertKind(DecisionKind.Keep, Typed(kazakh, "әзмз"), _english, kazakh);
    }

    [Fact]
    public void LetterOnTheSlashKeyIsNoCode() {
      DetectionLayout bulgarian = Invented(
          "bg", "00030402", "абвгдежзийклмнопрстуфхцчшщъьюя", "зобар");

      AssertDecision("зобар", Typed(bulgarian, "зобар"), _english, bulgarian);
    }

    // "э" is on the V key of the Bulgarian Layout and "J" on the J key with Shift of a Georgian
    // one, but neither Language has the letter, so the text is no word there.
    [Fact]
    public void ForeignLetterAtTheEdgeIsNoPunctuation() {
      DetectionLayout bulgarian = Invented(
          "bg", "00030402", "абвгдежзийклмнопрстуфхцчшщъьюя", "зобар");
      DetectionLayout georgian = Invented(
          "ka", "00030437", "აბგდევზთიკლმნოპჟრსტუფქღყშჩცძწჭხჯჰ", "ნაშრომი");

      AssertDecision(null, Typed(bulgarian, "зобарэ"), _english, bulgarian);
      AssertDecision(null, "J" + Typed(georgian, "ნაშრომი"), _english, georgian);
    }

    [Fact]
    public void LetterTypedWithShiftIsNoCode() {
      DetectionLayout georgian = Invented(
          "ka", "00010437", "აბგდევზთიკლმნოპჟრსტუფქღყშჩცძწჭხჯჰ", "ნაშრომი");

      AssertDecision("ნაშრომი", "naSromi", _english, georgian);
    }

    [Theory]
    [InlineData("x64")]
    [InlineData("g3")]
    [InlineData("user/2")]
    public void CodeThatReadsAsNoWordIsKept(string typed) {
      AssertDecision(null, typed, _english, _kazakh);
    }

    // Only the next Word tells the Armenian "է" from the number 1, at every Sensitivity.
    [Theory]
    [InlineData(Sensitivity.Cautious)]
    [InlineData(Sensitivity.Balanced)]
    [InlineData(Sensitivity.Aggressive)]
    public void NumberWaitsWhenItsKeyTypesAWord(Sensitivity sensitivity) {
      DetectionLayout armenian = Invented(
          "hy", "0002042B", "աբգդեզէըթժիլխծկհձղճմյնշոչպջռսվտրցւփքօֆև", "զորին", "է");

      var detector = new WrongLayoutDetector([_english, armenian]);
      IReadOnlyList<Keystroke> one = _english.KeyMap.Type("1", capsLock: false)!;
      IReadOnlyList<Keystroke> two = _english.KeyMap.Type("2", capsLock: false)!;
      LayoutId current = _english.KeyMap.Layout;

      Assert.Equal(
          Decision.Defer(armenian.KeyMap.Layout, "է"), detector.Decide(one, current, sensitivity));
      Assert.Equal(Decision.Keep, detector.Decide(two, current, sensitivity));
    }

    [Fact]
    public void DifferentPunctuationIsNoEvidenceBetweenSameScriptLayouts() {
      DetectionLayout russian = Invented(
          "ru", "00000419", "абвгдеёжзийклмнопрстуфхцчшщъыьэюя", "привет");

      AssertDecision(null, "привет,", _kazakh, russian);
    }

    // People type Russian in the Kazakh Layout too; the keys of "зобар" read "pj,fh" in English.
    [Fact]
    public void WordOfALanguageWithAllLettersInTheLayoutWaits() {
      DetectionLayout russian = Invented(
          "ru", "00000419", "абвгдеёжзийклмнопрстуфхцчшщъыьэюя", "зобар");
      DetectionLayout ukrainian = Invented(
          "uk", "00020422", "абвгґдеєжзиіїйклмнопрстуфхцчшщьюя", "зобар");
      DetectionLayout english = Invented(
          "en", "00000409", "abcdefghijklmnopqrstuvwxyz,", "pj,fh");

      AssertDecision("pj,fh", "зобар", _kazakh, english);
      AssertKind(DecisionKind.Defer, "зобар", _kazakh, english, russian);
      AssertDecision("pj,fh", "зобар", _kazakh, english, ukrainian);
    }

    // "the" and "еру" come from the spec. Polish has no "q", "v" and "x", but its Layout does.
    [Fact]
    public void EnglishWordInALatinLayoutWaitsWithoutAnEnglishLayout() {
      DetectionLayout polish = Invented("pl", "00000415", "aąbcćdeęfghijklłmnńoóprsśtuwyzźż");
      DetectionLayout ukrainian = Invented(
          "uk", "00020422", "абвгґдеєжзиіїйклмнопрстуфхцчшщьюя", "еру");
      IReadOnlyList<Keystroke> word = polish.KeyMap.Type("the", capsLock: false)!;

      Assert.Equal(
          Decision.Correct(ukrainian.KeyMap.Layout, "еру"),
          new WrongLayoutDetector([polish, ukrainian])
              .Decide(word, polish.KeyMap.Layout, Sensitivity.Balanced));
      Assert.Equal(
          Decision.Defer(ukrainian.KeyMap.Layout, "еру"),
          new WrongLayoutDetector([polish, ukrainian], Latin("00000409", "the").Profile)
              .Decide(word, polish.KeyMap.Layout, Sensitivity.Balanced));
    }

    // The I key types "I" with Shift in both Layouts, although Turkish reads it as "ı".
    [Fact]
    public void SameTextIsNoEvidenceWhereLanguagesReadItsCapitalsApart() {
      DetectionLayout turkish = Invented("tr", "0000041F", "abcçdefgğhıijklmnoöprsştuüvyz");

      AssertDecision(null, "ZIB", turkish, Latin("00000409", "zib"));
      AssertDecision("zib", "zıb", turkish, Latin("00000409", "zib"));
    }

    // The Turkish "i" is the English apostrophe key and the German "ä" as well, but English has an
    // "i" and no "ä".
    [Fact]
    public void LetterOfBothLanguagesIsNoApostrophe() {
      DetectionLayout turkish = Invented("tr", "0000041F", "abcçdefgğhıijklmnoöprsştuüvyz");
      DetectionLayout german = Invented("de", "00000407", "abcdefghijklmnopqrstuvwxyzäöüß");

      AssertDecision(null, "zobi", turkish, Latin("00000409", "zob"));
      AssertDecision("lob't", "lobät", german, Latin("00000409", "lob't"));
    }

    // The Italian apostrophe is on the "-" key.
    [Fact]
    public void WordsJoinedByAHyphenAreRightAsTyped() {
      DetectionLayout italian = Invented(
          "it", "00000410", "abcdefghijklmnopqrstuvwxyzàèéìòù", "zo'plim");

      AssertDecision("zo'plim", "zo-plim", Latin("00000409", "zo"), italian);
      AssertKind(DecisionKind.Defer, "zo-plim", Latin("00000409", "zo", "plim"), italian);
    }

    // Lookups read "zß" as "zss", but the user sees two letters.
    [Fact]
    public void TwoLettersOnScreenAreAShortWord() {
      DetectionLayout german =
          Invented("de", "00000407", "abcdefghijklmnopqrstuvwxyzäöüß", "+zß");
      DetectionLayout russian = Invented("ru", "00000419", "абвгдеёжзийклмнопрстуфхцчшщъыьэюя");
      string typed = russian.KeyMap.Render(german.KeyMap.Type("zß", capsLock: false)!)!;

      AssertKind(DecisionKind.Defer, typed, russian, german);
    }

    [Fact]
    public void GreekHasNoSplitContractions() {
      DetectionLayout greek =
          Invented("el", "00000408", "αβγδεζηθικλμνξοπρσςτυφχψω", "+ζο", "πλιμ");

      AssertDecision(null, Typed(greek, "ζο'πλιμ"), _english, greek);
      AssertDecision("πλιμ", Typed(greek, "πλιμ"), _english, greek);
    }

    // One part is a word by itself: "we're". Otherwise Turkish "bir" would read as "b'r".
    [Theory]
    [InlineData("zo'r", true)]
    [InlineData("z'r", false)]
    public void WordWithAnApostropheNeedsAWordInIt(string word, bool isWord) {
      DetectionLayout russian = Invented(
          "ru", "00000419", "абвгдеёжзийклмнопрстуфхцчшщъыьэюя", "йцукен");
      DetectionLayout latin = Latin("00000409", "zo", "+z", "+r");
      string typed = russian.KeyMap.Render(latin.KeyMap.Type(word, capsLock: false)!)!;

      AssertDecision(isWord ? word : null, typed, russian, latin);
    }

    // The apostrophe is Shift+comma in Canadian French, where Russian has a capital "Б".
    [Fact]
    public void ApostropheTypedWithShiftIsNoLookOfCode() {
      DetectionLayout russian = Invented(
          "ru", "00000419", "абвгдеёжзийклмнопрстуфхцчшщъыьэюя", "йцукен");

      AssertDecision("zo'plim", "ящБздшь", russian, Latin("00000C0C", "+zo", "plim"));
    }

    [Theory]
    [InlineData("bg", "00010402", "абвгдежзийклмнопрстуфхцчшщъьюя")]
    [InlineData("ka", "00040437", "აბგდევზთიკლმნოპჟრსტუფქღყშჩცძწჭხჯჰ")]
    public void LayoutThatDoesNotTypeItsLanguageIsLeftAlone(
        string code, string klid, string alphabet) {
      DetectionLayout other = Invented(code, klid, alphabet, "зобар");
      string typed = other.KeyMap.Render(_english.KeyMap.Type("plimo", capsLock: false)!)!;

      AssertDecision(null, typed, other, _english);
    }

    // The dead key makes the two Renderings differ in length, and "2" is still compared with "ě".
    [Fact]
    public void DigitKeyIsNoCodeBesideADeadKey() {
      DetectionLayout czech = Latin("00000405", "zóběr");

      AssertDecision("zóběr", "y=ob2r", _english, czech);
      AssertDecision(null, "y=ob2k", _english, czech);
    }

    [Fact]
    public void DeadKeyOfTheOtherLayoutCombines() {
      AssertDecision("zobáro", "zob'aro", _english, Latin("0000040A", "zobáro"));
    }

    [Fact]
    public void AccentOfTheCurrentLayoutBecomesAnApostrophe() {
      AssertDecision("zob't", "zob´t", Latin("0000040A"), Latin("00000409", "zob't"));
    }

    [Fact]
    public void WordWithAWaitingDeadKeyIsKept() {
      AssertDecision(null, "plimo´", Latin("0000040A"), Latin("00000409", "plimo"));
    }

    [Fact]
    public void WordTypedWithAltGrIsNotCorrectedToALayoutWithoutIt() {
      AssertDecision(null, "są", Latin("00000415"), Latin("00000409", "sa"));
    }

    // Spec wrong-layout-detection: the Space after "всіх" only completes the grave dead key.
    [Fact]
    public void WordsJoinedByADeadKeyAreScoredApart() {
      DetectionLayout spanish = Latin("0000040A");
      var ukrainian = new DetectionLayout(
          KeyMapFixtures.UkrainianEnhanced, DetectionWorld.Ukrainian);
      IReadOnlyList<Keystroke> first = ukrainian.KeyMap.Type("всіх", capsLock: false)!;
      IReadOnlyList<Keystroke> second = ukrainian.KeyMap.Type("привіт", capsLock: false)!;
      var space = new Keystroke(0x39, Shift: false, CapsLock: false);

      Decision decision = new WrongLayoutDetector([spanish, ukrainian]).Decide(
          [.. first, space, .. second], spanish.KeyMap.Layout, Sensitivity.Balanced);

      Assert.Equal(Decision.Correct(ukrainian.KeyMap.Layout, "всіх привіт"), decision);
    }

    [Fact]
    public void RussianMnemonicStillCounts() {
      DetectionLayout mnemonic = Invented(
          "ru", "00020419", "абвгдеёжзийклмнопрстуфхцчшщъыьэюя", "добрам");

      AssertDecision("добрам", Typed(mnemonic, "добрам"), _english, mnemonic);
    }

    private static void AssertKind(
        DecisionKind expected, string typed, params DetectionLayout[] layouts) {
      Assert.Equal(expected, Decide(typed, layouts).Kind);
    }

    private static string Typed(DetectionLayout layout, string word) {
      return _english.KeyMap.Render(layout.KeyMap.Type(word, capsLock: false)!)!;
    }

    // The Decision for a text typed in the first Layout; no text expected means it is kept.
    private static void AssertDecision(
        string? expected, string typed, params DetectionLayout[] layouts) {
      Assert.Equal(
          expected is null ? Decision.Keep : Decision.Correct(layouts[1].KeyMap.Layout, expected),
          Decide(typed, layouts));
    }

    private static Decision Decide(string typed, params DetectionLayout[] layouts) {
      IReadOnlyList<Keystroke> word = layouts[0].KeyMap.Type(typed, capsLock: false)!;
      return new WrongLayoutDetector(layouts)
          .Decide(word, layouts[0].KeyMap.Layout, Sensitivity.Balanced);
    }

    private static DetectionLayout Latin(string klid, params string[] words) {
      return Invented("en", klid, "abcdefghijklmnopqrstuvwxyz", words);
    }

    // "+" marks a short text that only the frequency list has, as part of a longer word.
    private static DetectionLayout Invented(
        string code, string klid, string alphabet, params string[] words) {
      string[] listed = [.. words.Where(word => word[0] != '+')];
      return new DetectionLayout(KeyMapFixtures.Load(klid), TestProfiles.Load($$"""
          {
            "format": 1, "code": "{{code}}", "displayName": "{{code}}",
            "layoutIds": ["{{klid}}"], "alphabet": "{{alphabet}}",
            "words1": [{{Listed(listed.Where(word => word.Length == 1))}}],
            "words2": [{{Listed(listed.Where(word => word.Length == 2))}}],
            "commonWords": [{{Listed(words.Select(word => word.TrimStart('+')))}}],
            "bigrams": {}, "trigrams": {}
          }
          """));
    }

    private static string Listed(IEnumerable<string> words) {
      return string.Join(", ", words.Select(word => $"\"{word}\""));
    }
  }
}
