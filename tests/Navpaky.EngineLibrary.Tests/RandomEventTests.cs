using System.Text.Json.Nodes;
using Xunit;

namespace Navpaky.EngineLibrary.Tests {
  // Whatever a host sends, it gets an answer or an invalid-message status: nothing that the
  // library accepts may make the engine fail.
  public sealed class RandomEventTests {
    private static readonly string[] _texts = [
      string.Empty, "a", "g", "п", "'", "´", "~", " ", "ss", "é", "👍", "\0", "ghbdtn",
      "ghbdtn ntcn",
    ];

    private static readonly string[] _kinds = [
      "character", "character", "character", "character", "character", "character", "backspace",
      "space", "space", "enter", "tab", "navigation", "modifier", "other",
    ];

    private static readonly string[] _switches = [
      "statisticsEnabled", "analysisLogEnabled", "repeatedHotkeyFixesPreviousWord",
      "correctSwappedLetters", "correctNeighbouringKey", "correctUkrainianEAndY",
    ];

    private static readonly string[] _languages = ["en", "ru", "pl", "cs"];
    private static readonly string[] _klids = ["00000409", "00000419", "00000415", "00000405"];

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void NoEventMakesTheEngineFail(int seed) {
      var random = new Random(seed);
      var host = new Host(Host.Settings(s => {
        s["triggerKeys"] = new JsonArray("space", "enter", "tab");
        s["sensitivity"] = "aggressive";
        foreach (string name in _switches) {
          s[name] = true;
        }
      }));

      for (int i = 0; i < 4000; i++) {
        JsonObject message = i % 200 == 0 ? Layouts(random) : Event(random);
        message["time"] = 2_000_000 + (i * 50_000L);

        EngineStatus status = host.TrySend(message.ToJsonString());

        Assert.True(
            status is EngineStatus.Ok or EngineStatus.InvalidMessage,
            $"Event {i} of seed {seed}, {message["type"]}: {status}");
      }
    }

    private static JsonObject Event(Random random) {
      switch (random.Next(30)) {
        case 0:
          return new() { ["type"] = "undoRequested" };
        case 1:
          return new() { ["type"] = "replacementFinished", ["applied"] = random.Next(4) > 0 };
        case 2:
          return new() {
            ["type"] = "manualCorrectionRequested",
            ["selection"] = random.Next(2) == 0 ? null : Pick(random, _texts),
            ["selectionUnreadable"] = random.Next(4) == 0,
          };
        case 3:
          return new() {
            ["type"] = "layoutChanged",
            ["layout"] = Pick(random, _languages),
            ["byUser"] = random.Next(2) == 0,
          };
        case 4:
          return new() {
            ["type"] = "wordListEdited",
            ["text"] = Pick(random, _texts),
            ["language"] = random.Next(2) == 0 ? null : Pick(random, _languages),
            ["remove"] = random.Next(2) == 0,
          };
        case 5:
          return new() { ["type"] = "leaveLastWordAlone" };
        case 6:
          return new() {
            ["type"] = "focusChanged",
            ["app"] = Pick(random, _texts),
            ["isPassword"] = random.Next(5) == 0,
            ["isElevated"] = false,
          };
        default:
          JsonObject key = Host.KeyFields(
              (ushort)random.Next(0x60),
              Pick(random, _kinds),
              held: random.Next(2) == 0,
              altGr: random.Next(8) == 0);
          key["type"] = "keyDown";
          key["shift"] = random.Next(5) == 0;
          key["capsLock"] = random.Next(8) == 0;
          return key;
      }
    }

    // Captured Key Maps with some of their texts changed.
    private static JsonObject Layouts(Random random) {
      JsonArray layouts = [];
      for (int i = 0; i < _languages.Length; i++) {
        JsonObject layout = Host.Layout(_klids[i], _languages[i], _languages[i]);
        foreach (JsonNode? key in layout["keys"]!.AsArray()) {
          if (random.Next(10) == 0) {
            key!["normal"] = Pick(random, _texts);
            key["altGr"] = Pick(random, _texts);
            key["deadNormal"] = random.Next(2) == 0;
          }
        }

        layouts.Add(layout);
      }

      return new() { ["type"] = "layoutsInstalledChanged", ["layouts"] = layouts };
    }

    private static string Pick(Random random, string[] values) {
      return values[random.Next(values.Length)];
    }
  }
}
