using System.Text.Json.Nodes;
using Xunit;

namespace Navpaky.EngineLibrary.Tests {
  public sealed class TypingTests {
    [Fact]
    public void WrongLayoutWordIsReplacedAndTheLayoutSwitched() {
      Host host = new Host().WithEnglishAndRussian();

      JsonNode replace = Assert.Single(host.Type(Host.Hello).HoldSpace())!;
      JsonNode switched = Assert.Single(host.Finish())!;

      Assert.Equal("replaceText", (string?)replace["type"]);
      Assert.Equal("ghbdtn", (string?)replace["expected"]);
      Assert.Equal("привет", (string?)replace["replacement"]);
      Assert.Equal(6, (int?)replace["erase"]);
      Assert.False((bool?)replace["mustMatch"]);
      Assert.Equal("switchLayout", (string?)switched["type"]);
      Assert.Equal(Host.Russian, (string?)switched["layout"]);
    }

    [Fact]
    public void UndoRestoresTheWordAndTheLayout() {
      Host host = new Host().WithEnglishAndRussian();
      host.Type(Host.Hello).HoldSpace();
      host.Finish();

      JsonNode replace = Assert.Single(host.Send("undoRequested"))!;
      JsonArray after = host.Finish();

      Assert.Equal("привет ", (string?)replace["expected"]);
      Assert.Equal("ghbdtn ", (string?)replace["replacement"]);
      Assert.Equal("switchLayout undoPerformed wordListsChanged", Host.TypesOf(after));
      Assert.Equal(Host.English, (string?)after[0]!["layout"]);
      Assert.Equal(["type"], after[1]!.AsObject().Select(field => field.Key));
    }

    [Fact]
    public void ManualCorrectionCorrectsTheWordAndConvertsASelection() {
      Host host = new Host().WithEnglishAndRussian();

      JsonArray word = host.Type(Host.Hello).Send("manualCorrectionRequested");
      host.Finish(applied: false);
      JsonArray selection = host.Send(
          "manualCorrectionRequested", new() { ["selection"] = "ghbdtn" });

      Assert.Equal("replaceText", Host.TypesOf(word));
      Assert.Equal("typeOverSelection", Host.TypesOf(selection));
      Assert.Equal("ghbdtn", (string?)selection[0]!["selected"]);
      Assert.Equal("привет", (string?)selection[0]!["replacement"]);
    }

    // Polish types "ż" with AltGr and the key of "z", Czech types "á" with a dead key.
    [Fact]
    public void AltGrAndDeadKeysAreRendered() {
      Host host = new(Host.Settings(s => s["analysisLogEnabled"] = true));
      host.Install(Host.Layout("00000415", "pl", "pl"), Host.Layout("00000405", "cs", "cs"));

      host.Key(0x2C, altGr: true);
      JsonNode polish = Assert.Single(host.HoldSpace())!;
      host.SwitchTo("cs");
      host.Type(0x0D, 0x1E);
      JsonNode czech = Assert.Single(host.HoldSpace())!;

      Assert.Equal("ż", (string?)polish["word"]);
      Assert.Equal("á", (string?)czech["word"]);
    }

    // Czech types "ě" on the key of "2" and "Ě" with Caps Lock.
    [Fact]
    public void CapsLockTextIsRendered() {
      Host host = new(Host.Settings(s => s["analysisLogEnabled"] = true));
      host.Install(Host.Layout("00000405", "cs", "cs"));
      JsonObject key = Host.KeyFields(0x03);
      key["capsLock"] = true;

      host.Send("keyDown", key);

      Assert.Equal("Ě", (string?)Assert.Single(host.HoldSpace())!["word"]);
    }

    [Fact]
    public void CombiningMarkIsErasedWithItsLetter() {
      Host host = new();
      host.Install(
          Host.Layout("00000409", Host.English, "en"), Host.Layout("00000419", "ru", "ru"));
      JsonObject marked = Host.Layout("00000409", "marked", "en");
      marked["keys"]!.AsArray().Single(key => (int?)key!["scanCode"] == 0x1E)!["normal"] =
          "a\u0301";
      host.Install(marked, Host.Layout("00000419", "ru", "ru"));

      JsonArray actions = host.Type(0x1E).Send("manualCorrectionRequested");

      Assert.Equal(1, (int?)actions[0]!["erase"]);
    }

    [Fact]
    public void AnalysisAndCountersAreReported() {
      Host host = new Host(Host.Settings(s => {
        s["analysisLogEnabled"] = true;
        s["statisticsEnabled"] = true;
      })).WithEnglishAndRussian();

      JsonArray decided = host.Type(Host.Hello).HoldSpace();
      JsonArray applied = host.Finish();

      Assert.Equal("recordStat recordStat replaceText logAnalysis", Host.TypesOf(decided));
      Assert.Equal("wordsAnalysed", (string?)decided[0]!["counter"]);
      Assert.Equal("correct", (string?)decided[3]!["decision"]);
      Assert.Equal(Host.English, (string?)decided[3]!["layout"]);
      Assert.Equal(Host.Russian, (string?)decided[3]!["renderings"]![0]!["layout"]);
      Assert.Equal("привет", (string?)decided[3]!["renderings"]![0]!["text"]);
      Assert.Equal("autoCorrections", (string?)applied[1]!["counter"]);
      Assert.Equal(50_000, (long?)applied[1]!["duration"]);
    }

    [Fact]
    public void TypoIsCorrectedWhenTurnedOn() {
      Host host = new Host(Host.Settings(s => s["correctSwappedLetters"] = true))
          .WithEnglishAndRussian();

      // "the" and "wrold".
      host.Type(0x14, 0x23, 0x12).HoldSpace();
      JsonArray actions = host.Type(0x11, 0x13, 0x18, 0x26, 0x20).HoldSpace();

      Assert.Equal("world", (string?)Assert.Single(actions)!["replacement"]);
    }
  }
}
