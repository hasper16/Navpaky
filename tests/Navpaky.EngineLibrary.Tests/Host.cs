using System.Text;
using System.Text.Json.Nodes;
using Xunit;

namespace Navpaky.EngineLibrary.Tests {
  // A host that speaks to the library in JSON, as the macOS and Linux apps do.
  internal sealed class Host {
    public const string English = "com.example.english";
    public const string Russian = "com.example.russian";

    // The keys of "ghbdtn", a word of no Language that reads "привет" in Russian.
    public static readonly ushort[] Hello = [0x22, 0x23, 0x30, 0x20, 0x14, 0x31];

    private readonly EngineSession _session;
    private long _now = 1_000_000;

    public Host(JsonObject? settings = null, JsonObject? words = null)
        : this(Created(settings, words)) {
    }

    public Host(EngineSession session) {
      _session = session;
      Focus();
    }

    public JsonObject LastState { get; private set; } = [];

    public static JsonObject Settings(Action<JsonObject>? change = null) {
      JsonObject settings = new() {
        ["autoCorrectionEnabled"] = true,
        ["triggerKeys"] = new JsonArray("space", "enter"),
        ["excludedApps"] = new JsonArray(),
        ["skipAfterManualLayoutSwitch"] = true,
        ["sensitivity"] = "balanced",
        ["statisticsEnabled"] = false,
        ["analysisLogEnabled"] = false,
        ["repeatedHotkeyFixesPreviousWord"] = false,
        ["correctSwappedLetters"] = false,
        ["correctNeighbouringKey"] = false,
        ["correctUkrainianEAndY"] = false,
      };
      change?.Invoke(settings);
      return settings;
    }

    public static byte[] Start(JsonObject? settings = null, JsonObject? words = null) {
      JsonObject start = new() { ["settings"] = settings ?? Settings() };
      if (words is not null) {
        start["words"] = words;
      }

      return Bytes(start);
    }

    public static byte[] Bytes(JsonNode json) {
      return Encoding.UTF8.GetBytes(json.ToJsonString());
    }

    // A captured Key Map under the host's own name.
    public static JsonObject Layout(string klid, string id, string? language) {
      string path = Path.Join(AppContext.BaseDirectory, "fixtures", "keymaps", $"{klid}.json");
      JsonObject layout = JsonNode.Parse(File.ReadAllText(path))!.AsObject();
      layout.Remove("layoutId");
      layout["id"] = id;
      if (language is not null) {
        layout["language"] = language;
      }

      return layout;
    }

    public static JsonObject KeyFields(
        ushort scanCode, string kind = "character", bool held = false, bool altGr = false) {
      return new() {
        ["scanCode"] = scanCode,
        ["kind"] = kind,
        ["shift"] = false,
        ["capsLock"] = false,
        ["altGr"] = altGr,
        ["control"] = false,
        ["alt"] = false,
        ["windows"] = false,
        ["focusConfirmed"] = true,
        ["held"] = held,
      };
    }

    public static string TypesOf(JsonArray actions) {
      return string.Join(' ', actions.Select(action => action!["type"]!.GetValue<string>()));
    }

    public void Wait(TimeSpan time) {
      _now += (long)time.TotalMicroseconds;
    }

    public Host WithEnglishAndRussian() {
      Install(Layout("00000409", English, "en"), Layout("00000419", Russian, "ru"));
      return this;
    }

    public JsonArray Install(params JsonObject[] layouts) {
      string first = layouts[0]["id"]!.GetValue<string>();
      JsonNode[] copies = [.. layouts.Select(layout => layout.DeepClone())];
      Send("layoutsInstalledChanged", new() { ["layouts"] = new JsonArray(copies) });
      return SwitchTo(first);
    }

    public JsonArray SwitchTo(string layout, bool byUser = false) {
      return Send("layoutChanged", new() { ["layout"] = layout, ["byUser"] = byUser });
    }

    public JsonArray Focus(string app = "com.example.editor", bool isPassword = false) {
      return Send("focusChanged", new() {
        ["app"] = app,
        ["isPassword"] = isPassword,
        ["isElevated"] = false,
      });
    }

    public Host Type(params ushort[] scanCodes) {
      foreach (ushort scanCode in scanCodes) {
        Key(scanCode);
      }

      return this;
    }

    public JsonArray Key(
        ushort scanCode, string kind = "character", bool held = false, bool altGr = false) {
      return Send("keyDown", KeyFields(scanCode, kind, held, altGr));
    }

    public JsonArray HoldSpace() {
      return Key(0x39, "space", held: true);
    }

    public JsonArray Finish(bool applied = true) {
      return Send("replacementFinished", new() { ["applied"] = applied });
    }

    // The actions the engine answers with.
    public JsonArray Send(string type, JsonObject? fields = null) {
      JsonObject message = fields ?? [];
      message["type"] = type;
      message["time"] = _now += 50_000;
      Assert.Equal(EngineStatus.Ok, _session.Handle(Bytes(message), out byte[]? answer));
      JsonObject json = JsonNode.Parse(answer)!.AsObject();
      LastState = json["state"]!.AsObject();
      return json["actions"]!.AsArray();
    }

    public EngineStatus TrySend(string json) {
      EngineStatus status = _session.Handle(Encoding.UTF8.GetBytes(json), out byte[]? answer);
      Assert.Equal(status == EngineStatus.Ok, answer is not null);
      return status;
    }

    public JsonObject Words() {
      Assert.Equal(EngineStatus.Ok, _session.Words(out byte[]? answer));
      return JsonNode.Parse(answer)!.AsObject();
    }

    private static EngineSession Created(JsonObject? settings, JsonObject? words) {
      Assert.Equal(
          EngineStatus.Ok, EngineSession.Create(Start(settings, words), out EngineSession? made));
      return made!;
    }
  }
}
