using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Navpaky.Core;
using Navpaky.Core.Detection;
using Navpaky.Core.Languages;
using Navpaky.Core.Statistics;
using Xunit;

namespace Navpaky.EngineLibrary.Tests {
  // Sends the same input to the library and to an engine of its own, which knows the Layouts by
  // their Windows numbers, and compares every action and the state after each input.
  public sealed class SameAnswersTests {
    private static readonly JsonSerializerOptions _web = new(JsonSerializerDefaults.Web);

    private readonly Dictionary<LayoutId, string> _names = [];
    private readonly List<string> _seen = [];
    private readonly Engine _engine;
    private readonly Host _host;
    private JsonNode _last = new JsonObject();
    private TimeSpan _now;

    public SameAnswersTests() {
      _engine = new Engine(
          LanguageSet.Bundled(_ => { }),
          new Settings(
              AutoCorrectionEnabled: true,
              TriggerKeys: TriggerKeys.Space | TriggerKeys.Enter,
              SkipAfterManualLayoutSwitch: true,
              Sensitivity: Sensitivity.Balanced,
              StatisticsEnabled: true,
              AnalysisLogEnabled: true,
              RepeatedHotkeyFixesPreviousWord: true,
              CorrectSwappedLetters: true,
              CorrectNeighbouringKey: false,
              CorrectUkrainianEAndY: false),
          TimeProvider.System);
      _host = new Host(Host.Settings(s => {
        s["statisticsEnabled"] = true;
        s["analysisLogEnabled"] = true;
        s["repeatedHotkeyFixesPreviousWord"] = true;
        s["correctSwappedLetters"] = true;
      }));
      Send("focusChanged", new() {
        ["app"] = "com.example.editor",
        ["isPassword"] = false,
        ["isElevated"] = false,
      }, time => new FocusChanged(time, new AppId("com.example.editor"), false, false));
    }

    [Fact]
    public void CorrectionUndoAndTheWordLists() {
      Install(("00000409", "en"), ("00000419", "ru"));

      Type(Host.Hello);
      Space();
      Finish();
      Undo();
      Finish();
      Type(Host.Hello);
      Space();
      Edit("ghbdtn", null, remove: true);
      Edit("бвгдж", Language.Russian, remove: false);
      Type(Host.Hello);
      Space();
      Finish(applied: false);

      AssertSeen(
          "replaceText", "switchLayout", "undoPerformed", "wordListsChanged", "logAnalysis",
          "recordStat");
      AssertSameWords();
    }

    // "z" alone may be a word of either Language, so it waits for the next one.
    [Fact]
    public void DeferredWord() {
      Install(("00000409", "en"), ("00000419", "ru"));

      Type(0x2C);
      Space();
      Assert.Equal("defer", (string?)_last["decision"]);
      Type(Host.Hello);
      Space();
      Finish();
      Undo();
      Finish();

      AssertSeen("replaceText", "switchLayout", "undoPerformed");
    }

    [Fact]
    public void HotkeyAndSelection() {
      Install(("00000409", "en"), ("00000419", "ru"));

      Type(Host.Hello);
      Hotkey();
      Finish();
      Hotkey();
      Finish();
      Hotkey("ghbdtn");
      Finish();

      AssertSeen("replaceText", "typeOverSelection", "switchLayout");
    }

    [Fact]
    public void AltGrAndDeadKeys() {
      Install(("00000415", "pl"), ("00000405", "cs"));

      Key(0x2C, altGr: true);
      Type(0x1E, 0x10);
      Space();
      SwitchTo("cs");
      Type(0x0D, 0x1E, 0x30);
      Space();
      Hotkey();
      Finish();

      AssertSeen("logAnalysis", "recordStat", "replaceText");
    }

    private static JsonObject Expected(EngineAction action, Func<LayoutId, string> nameOf) {
      return action switch {
        ReplaceText replace => new() {
          ["type"] = "replaceText",
          ["expected"] = replace.Expected,
          ["replacement"] = replace.Replacement,
          ["erase"] = new StringInfo(replace.Expected).LengthInTextElements,
          ["mustMatch"] = replace.MustMatch,
        },
        TypeOverSelection typeOver => new() {
          ["type"] = "typeOverSelection",
          ["selected"] = typeOver.Selected,
          ["replacement"] = typeOver.Replacement,
        },
        SwitchLayout layout => new() {
          ["type"] = "switchLayout",
          ["layout"] = nameOf(layout.Target),
        },
        UndoPerformed => new() { ["type"] = "undoPerformed" },
        WordListsChanged => new() { ["type"] = "wordListsChanged" },
        RecordStat stat => new() {
          ["type"] = "recordStat",
          ["counter"] = Camel(stat.Counter),
          ["duration"] = Microseconds(stat.Duration),
        },
        LogAnalysis log => new() {
          ["type"] = "logAnalysis",
          ["word"] = log.Word,
          ["layout"] = nameOf(log.Layout),
          ["renderings"] = new JsonArray([.. log.Renderings.Select(rendering => new JsonObject {
            ["layout"] = nameOf(rendering.Layout),
            ["text"] = rendering.Text,
          })]),
          ["decision"] = Camel(log.Decision),
          ["protectedWord"] = log.ProtectedWord,
          ["typo"] = log.Typo,
        },
        _ => throw new NotSupportedException(action.GetType().Name),
      };
    }

    private static string Camel<T>(T value)
        where T : struct, Enum {
      return JsonNamingPolicy.CamelCase.ConvertName(value.ToString());
    }

    private static long? Microseconds(TimeSpan? time) {
      return (long?)time?.TotalMicroseconds;
    }

    // Parsed again, as a number made in code is not equal to one read from text.
    private static void AssertSame(JsonNode expected, JsonNode actual) {
      Assert.True(
          JsonNode.DeepEquals(JsonNode.Parse(expected.ToJsonString()), actual),
          $"Expected {expected.ToJsonString()}, got {actual.ToJsonString()}");
    }

    private void Install(params (string Klid, string Language)[] layouts) {
      JsonObject[] given = [.. layouts.Select(layout =>
          Host.Layout(layout.Klid, layout.Language, layout.Language))];
      var keyMaps = new List<KeyMap>();
      foreach (((string klid, string language), JsonObject layout) in layouts.Zip(given)) {
        Assert.True(LayoutId.TryParse(klid, out LayoutId id));
        _names[id] = language;
        keyMaps.Add(new KeyMap(
            id,
            layout["keys"].Deserialize<KeyMapEntry[]>(_web)!,
            layout["deadKeys"].Deserialize<DeadKey[]>(_web)));
      }

      Send(
          "layoutsInstalledChanged",
          new() { ["layouts"] = new JsonArray([.. given]) },
          time => new LayoutsInstalledChanged(time, [.. _names.Keys], keyMaps));
      SwitchTo(layouts[0].Language);
    }

    private void SwitchTo(string name) {
      Send(
          "layoutChanged",
          new() { ["layout"] = name, ["byUser"] = false },
          time => new LayoutChanged(time, _names.Single(layout => layout.Value == name).Key));
    }

    private void Type(params ushort[] scanCodes) {
      foreach (ushort scanCode in scanCodes) {
        Key(scanCode);
      }
    }

    private void Key(ushort scanCode, bool altGr = false) {
      Send(
          "keyDown",
          Host.KeyFields(scanCode, altGr: altGr),
          time => new KeyDown(
              time,
              new Keystroke(scanCode, false, false, altGr),
              KeyKind.Character,
              KeyModifiers.None));
    }

    private void Space() {
      Send(
          "keyDown",
          Host.KeyFields(0x39, "space", held: true),
          time => new KeyDown(
              time,
              new Keystroke(0x39, false, false),
              KeyKind.Space,
              KeyModifiers.None,
              Held: true));
    }

    private void Hotkey(string? selection = null) {
      Send(
          "manualCorrectionRequested",
          new() { ["selection"] = selection },
          time => new ManualCorrectionRequested(time, selection));
    }

    private void Undo() {
      Send("undoRequested", [], time => new UndoRequested(time));
    }

    private void Finish(bool applied = true) {
      Send(
          "replacementFinished",
          new() { ["applied"] = applied },
          time => new ReplacementFinished(time, applied));
    }

    private void Edit(string text, Language? language, bool remove) {
      Send(
          "wordListEdited",
          new() {
            ["text"] = text,
            ["language"] = language is null ? null : "ru",
            ["remove"] = remove,
          },
          time => (language, remove) switch {
            (null, false) => WordListEdited.Protect(time, text),
            (null, true) => WordListEdited.Unprotect(time, text),
            (Language learned, false) => WordListEdited.Learn(time, text, learned),
            (Language learned, true) => WordListEdited.Unlearn(time, text, learned),
          });
    }

    private void Send(string type, JsonObject fields, Func<TimeSpan, InputEvent> direct) {
      JsonArray actual = _host.Send(type, fields);
      _now = TimeSpan.FromMicroseconds(fields["time"]!.GetValue<long>());
      IReadOnlyList<EngineAction> actions = _engine.Handle(direct(_now));

      JsonNode[] expected = [.. actions.Select(action => Expected(action, Name))];
      AssertSame(new JsonArray(expected), actual);
      AssertSameState();
      _last = actual.LastOrDefault() ?? _last;
      _seen.AddRange(actual.Select(action => (string)action!["type"]!));
    }

    private string Name(LayoutId layout) {
      return _names[layout];
    }

    private void AssertSameState() {
      JsonObject state = _host.LastState;
      TriggerKeys held = state["heldTriggerKeys"]!.AsArray().Aggregate(
          TriggerKeys.None, (all, key) => all | Enum.Parse<TriggerKeys>((string)key!, true));
      TimeSpan?[] expiries = [_engine.LastWordExpiry, _engine.EarlierWordsExpiry];

      Assert.Equal(_engine.HeldTriggerKeys, held);
      Assert.Equal(Camel(_engine.Gate), (string?)state["gate"]);
      Assert.Equal(_engine.OffersLastWord, (bool?)state["offersLastWord"]);
      Assert.Equal(
          Microseconds(expiries.Where(time => time > _now).Min()), (long?)state["timePassedAt"]);
    }

    private void AssertSameWords() {
      JsonObject words = _host.Words();

      Assert.Equal(
          _engine.Words.Snapshot().Protected.Select(word => word.Text),
          words["protected"]!.AsArray().Select(word => (string)word!["text"]!));
      Assert.Equal(
          _engine.Words.Snapshot().Learned.Select(word => word.Text),
          words["learned"]!.AsArray().Select(word => (string)word!["text"]!));
    }

    private void AssertSeen(params string[] types) {
      Assert.Subset(_seen.ToHashSet(), types.ToHashSet());
    }
  }
}
