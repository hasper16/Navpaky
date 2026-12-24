using System.Text.Json;
using Navpaky.Core.Detection;
using Navpaky.Core.Languages;
using Navpaky.Core.Tests.Languages;
using Xunit;
using static Navpaky.Core.Tests.Detection.DetectionWorld;

namespace Navpaky.Core.Tests.Detection {
  // "привыт" comes from the spec; the other words are invented.
  public sealed class SameScriptTests {
    private const string _cyrillic = "абвгдежзийклмнопрстуфхцчшщьыэюяіїє";
    private const string _latin = "abcdefghijklmnopqrstuvwxyz";
    private const int _rareRank = 20_000;

    [Fact]
    public void UkrainianTypedInRussianLayoutIsCorrected() {
      Assert.Equal(
          Decision.Correct(KeyMapFixtures.Ukrainian.Layout, "привіт"),
          Decide(KeyMapFixtures.Russian, "привыт"));
    }

    [Fact]
    public void WordWithoutADifferingKeyIsKept() {
      WrongLayoutDetector detector = Detector("дорба", bigrams: "{}");

      Assert.Equal(Decision.Keep, DecideInRussian(detector, "дорба", Sensitivity.Aggressive));
    }

    [Fact]
    public void NonWordTargetIsKeptEvenUnderAggressive() {
      // Frequent letter groups make "сіпо" strong letter evidence, but it is not a word.
      WrongLayoutDetector detector = Detector(
          "дорба", bigrams: """{ "сі": 0.5, "іп": 0.5, "по": 0.5 }""");

      Assert.Equal(Decision.Keep, DecideInRussian(detector, "сыпо", Sensitivity.Aggressive));
    }

    // "сыпо" could be a Russian word that its list lacks; "сіпо" is a word of the Ukrainian list.
    [Fact]
    public void RareWordWaitsWhenTwoOtherLanguagesShareTheScript() {
      Assert.Equal(
          Decision.DeferRare([new(KeyMapFixtures.Ukrainian.Layout, "сіпо")]),
          DecideAmongThree(_rareRank, russianShare: 0.5));
    }

    [Fact]
    public void RareWordIsCorrectedWhenOneOtherLanguageSharesTheScript() {
      var detector = new WrongLayoutDetector([Russian(0.5), Ukrainian(_rareRank)]);

      AssertCorrected(DecideInRussian(detector, "сыпо", Sensitivity.Balanced));
    }

    [Fact]
    public void CommonWordIsCorrectedAmongThree() {
      AssertCorrected(DecideAmongThree(_rareRank - 1, russianShare: 0.5));
    }

    [Fact]
    public void LearnedWordIsCorrectedAmongThree() {
      AssertCorrected(DecideAmongThree(_rareRank, russianShare: 0.5, "сіпо"));
    }

    // Teaching Navpaky the word would not help: it is a word as typed, so it waits either way.
    [Fact]
    public void RareWordThatIsAlsoAWordAsTypedDoesNotWaitForBeingRare() {
      Assert.Equal(
          Decision.Defer(KeyMapFixtures.Ukrainian.Layout, "сіпо"),
          DecideAmongThree(_rareRank, russianShare: 0.5, russianWord: "сыпо"));
    }

    // Letter groups that Russian lacks, or has far less often than Ukrainian, are evidence enough.
    [Theory]
    [InlineData(0)]
    [InlineData(0.2)]
    public void RareWordThatReadsClearlyBetterIsCorrectedAmongThree(double russianShare) {
      AssertCorrected(DecideAmongThree(_rareRank, russianShare));
    }

    // With enough Languages chance makes a rare word of another script too, here "csgj".
    [Theory]
    [InlineData(9, DecisionKind.Correct)]
    [InlineData(10, DecisionKind.Defer)]
    public void RareWordOfAnotherScriptWaitsAmongManyLanguages(int count, DecisionKind expected) {
      IEnumerable<string> before =
          from a in _latin from b in _latin from c in _latin from d in "xy" select $"{a}{b}{c}{d}";
      string words = string.Join("\", \"", before.Take(_rareRank).Append("csgj"));
      DetectionLayout[] layouts = [
          Russian(0.5),
          Filler("uk", "00000422", _cyrillic),
          Filler("be", "00000423", _cyrillic),
          new DetectionLayout(KeyMapFixtures.EnglishUs, Invented(
              "en", "00000409", words, Groups(0.5, "cs", "sg", "gj"),
              Groups(0.5, "csg", "sgj"), _latin)),
          Filler("de", "00000407", _latin), Filler("es", "0000040A", _latin),
          Filler("fr", "0000040C", _latin), Filler("it", "00000410", _latin),
          Filler("pt", "00000816", _latin), Filler("cs", "00000405", _latin)];

      Decision decision = DecideInRussian(
          new WrongLayoutDetector(layouts.Take(count)), "сыпо", Sensitivity.Balanced);

      Assert.Equal((expected, "csgj"), (decision.Kind, decision.Text));
    }

    private static void AssertCorrected(Decision decision) {
      Assert.Equal(Decision.Correct(KeyMapFixtures.Ukrainian.Layout, "сіпо"), decision);
    }

    private static Decision DecideAmongThree(
        int rank, double russianShare, string? learned = null, string russianWord = "дорба") {
      var belarusian = new DetectionLayout(
          KeyMapFixtures.Load("00000423"), Invented("be", "00000423", "дорба", "{}"));
      var detector = new WrongLayoutDetector(
          [
              Russian(russianShare, russianWord),
              Ukrainian(rank) with { Learned = new HashSet<string>([learned ?? string.Empty]) },
              belarusian,
          ]);
      return DecideInRussian(detector, "сыпо", Sensitivity.Balanced);
    }

    private static DetectionLayout Russian(double share, string word = "дорба") {
      return new DetectionLayout(KeyMapFixtures.Russian, Invented(
          "ru", "00000419", word, Groups(share, "сы", "ып", "по"), Groups(share, "сып", "ыпо")));
    }

    // "сіпо" at the given place of the word list, after other invented words.
    private static DetectionLayout Ukrainian(int rank) {
      IEnumerable<string> before =
          from a in _cyrillic from b in _cyrillic from c in _cyrillic select $"{a}{b}{c}";
      string words = string.Join("\", \"", before.Take(rank).Append("сіпо"));
      return new DetectionLayout(KeyMapFixtures.Ukrainian, Invented(
          "uk", "00000422", words, Groups(0.5, "сі", "іп", "по"), Groups(0.5, "сіп", "іпо")));
    }

    private static DetectionLayout Filler(string code, string klid, string alphabet) {
      return new DetectionLayout(
          KeyMapFixtures.Load(klid), Invented(code, klid, alphabet[..5], "{}", "{}", alphabet));
    }

    private static string Groups(double share, params string[] groups) {
      return share > 0
          ? JsonSerializer.Serialize(groups.ToDictionary(group => group, _ => share))
          : "{}";
    }

    private static Decision DecideInRussian(
        WrongLayoutDetector detector, string typed, Sensitivity sensitivity) {
      return detector.Decide(
          Keys(KeyMapFixtures.Russian, typed), KeyMapFixtures.Russian.Layout, sensitivity);
    }

    private static WrongLayoutDetector Detector(string ukrainianWord, string bigrams) {
      return new WrongLayoutDetector([
          new DetectionLayout(KeyMapFixtures.Russian, Invented("ru", "00000419", "ывапр", "{}")),
          new DetectionLayout(
              KeyMapFixtures.Ukrainian, Invented("uk", "00000422", ukrainianWord, bigrams))]);
    }

    private static LanguageProfile Invented(
        string code, string klid, string word, string bigrams,
        string trigrams = """{ "сіп": 0.5, "іпо": 0.5 }""",
        string alphabet = _cyrillic) {
      return TestProfiles.Load($$"""
          {
            "format": 1, "code": "{{code}}", "displayName": "{{code}}",
            "layoutIds": ["{{klid}}"], "alphabet": "{{alphabet}}",
            "words1": [], "words2": [], "commonWords": ["{{word}}"],
            "bigrams": {{bigrams}}, "trigrams": {{trigrams}}
          }
          """);
    }
  }
}
