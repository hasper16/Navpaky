using System.Reflection;
using System.Text;
using System.Text.Json.Nodes;
using Navpaky.Core;
using Navpaky.EngineLibrary.Actions;
using Navpaky.EngineLibrary.Events;
using Xunit;

namespace Navpaky.EngineLibrary.Tests {
  public sealed class MessageTests {
    private const string _key =
        """
        "time":1,"scanCode":34,"kind":"character","shift":false,"capsLock":false,"altGr":false,
        "control":false,"alt":false,"windows":false,"focusConfirmed":true,"held":false
        """;

    // One message per event of the engine.
    public static TheoryData<string, Type> EveryEvent => new() {
      { $$"""{"type":"keyDown",{{_key}}}""", typeof(KeyDown) },
      { """{"type":"mouseClick","time":1}""", typeof(MouseClick) },
      {
        """{"type":"focusChanged","time":1,"app":"a","isPassword":false,"isElevated":true}""",
        typeof(FocusChanged)
      },
      { """{"type":"focusLost","time":1}""", typeof(FocusLost) },
      { """{"type":"inputLost","time":1}""", typeof(InputLost) },
      { """{"type":"layoutChanged","time":1,"layout":"a","byUser":true}""", typeof(LayoutChanged) },
      {
        """{"type":"layoutsInstalledChanged","time":1,"layouts":[]}""",
        typeof(LayoutsInstalledChanged)
      },
      {
        $$"""{"type":"settingsChanged","time":1,"settings":{{Host.Settings().ToJsonString()}}}""",
        typeof(SettingsChanged)
      },
      { """{"type":"selfPauseChanged","time":1,"paused":true}""", typeof(SelfPauseChanged) },
      { """{"type":"timePassed","time":1}""", typeof(TimePassed) },
      { """{"type":"undoRequested","time":1}""", typeof(UndoRequested) },
      { """{"type":"manualCorrectionRequested","time":1}""", typeof(ManualCorrectionRequested) },
      { """{"type":"replacementFinished","time":1,"applied":true}""", typeof(ReplacementFinished) },
      { """{"type":"leaveLastWordAlone","time":1}""", typeof(LeaveLastWordAlone) },
      {
        """{"type":"wordListEdited","time":1,"text":"abc","remove":false}""",
        typeof(WordListEdited)
      },
      {
        """{"type":"wordListsImported","time":1,"lists":{"protected":[],"learned":[]}}""",
        typeof(WordListsImported)
      },
    };

    public static TheoryData<string> InvalidEvents => [
        string.Empty,
        "{",
        "null",
        "[]",
        """{"time":1}""",
        """{"type":"unknown","time":1}""",
        """{"type":"mouseClick"}""",
        """{"type":"mouseClick","time":1,"extra":2}""",
        """{"type":"mouseClick","time":-1}""",
        """{"type":"mouseClick","time":9007199254740992}""",
        """{"type":"mouseClick","time":"1"}""",
        """{"type":"focusChanged","time":1,"app":null,"isPassword":false,"isElevated":false}""",
        """{"type":"focusChanged","time":1,"app":"a","isElevated":false}""",
        """{"type":"layoutChanged","time":1,"layout":"never installed","byUser":false}""",
        """{"type":"layoutsInstalledChanged","time":1,"layouts":[null]}""",
        """{"type":"layoutsInstalledChanged","time":1,"layouts":[{"id":""}]}""",
        """{"type":"layoutsInstalledChanged","time":1,"layouts":[{"id":"a"},{"id":"a"}]}""",
        """{"type":"layoutsInstalledChanged","time":1,"layouts":[{"id":"a","language":"xx"}]}""",
        """{"type":"layoutsInstalledChanged","time":1,"layouts":[{"id":"a","language":1}]}""",
        """{"type":"layoutsInstalledChanged","time":1,"layouts":[{"id":"a","keys":[null]}]}""",
        """
        {"type":"wordListsImported","time":1,"lists":{"protected":[null],"learned":[]}}
        """,
        """{"type":"wordListEdited","time":1,"text":"\ud800","remove":false}""",
        """{"type":"layoutsInstalledChanged","time":1,"layouts":[{"id":"a","deadKeys":[null]}]}""",
        """
        {"type":"layoutsInstalledChanged","time":1,
         "layouts":[{"id":"a","keys":[],"deadKeys":[null]}]}
        """,
        """
        {"type":"layoutsInstalledChanged","time":1,
         "layouts":[{"id":"a","keys":[],"deadKeys":[{"accent":"~","combinations":{"a":null}}]}]}
        """,
        """
        {"type":"settingsChanged","time":1,"settings":{"autoCorrectionEnabled":true,
         "triggerKeys":["space"],"excludedApps":[null],"skipAfterManualLayoutSwitch":true,
         "sensitivity":"balanced","statisticsEnabled":false,"analysisLogEnabled":false,
         "repeatedHotkeyFixesPreviousWord":false,"correctSwappedLetters":false,
         "correctNeighbouringKey":false,"correctUkrainianEAndY":false}}
        """,
        $$"""{"type":"keyDown",{{_key.Replace("character", "letter")}}}""",
        $$"""{"type":"keyDown",{{_key.Replace("\"character\"", "0")}}}""",
        $$"""{"type":"keyDown",{{_key.Replace("34", "70000")}}}""",
    ];

    [Fact]
    public void TypedTextIsNotInTheTextForm() {
      object[] messages = [
        new ReplaceTextMessage("zorbit", "zorbit", 6, MustMatch: false),
        new RenderingMessage("a", "zorbit"),
        new ManualCorrectionRequestedMessage(1, "zorbit"),
      ];

      Assert.All(messages, message =>
          Assert.DoesNotContain("zorbit", message.ToString(), StringComparison.Ordinal));
    }

    [Theory]
    [MemberData(nameof(EveryEvent))]
    public void EventIsRead(string json, Type expected) {
      var numbers = new LayoutNumbers();
      numbers.Install(TimeSpan.Zero, [new LayoutMessage("a")]);

      InputEvent read = Messages.ReadEvent(Encoding.UTF8.GetBytes(json), numbers);

      Assert.Equal(expected, read.GetType());
      Assert.Equal(TimeSpan.FromMicroseconds(1), read.Timestamp);
    }

    [Fact]
    public void NoEventOfTheEngineIsForgotten() {
      Type[] events = [.. KindsOf(typeof(InputEvent))];

      Assert.Equal(
          events.Select(type => type.Name).Order(),
          EveryEvent.Select(row => row.Data.Item2.Name).Order());
    }

    // Only the Windows app creates a RecordIncident; the engine never returns one.
    [Fact]
    public void NoActionOfTheEngineIsForgotten() {
      string[] actions = [.. KindsOf(typeof(EngineAction)).Select(type => type.Name)];

      string[] answers = [.. KindsOf(typeof(ActionMessage), typeof(ActionMessage).Assembly)
          .Select(type => type.Name.Replace("Message", string.Empty, StringComparison.Ordinal))];

      Assert.Equal(actions.Order(), answers.Append(nameof(RecordIncident)).Order());
    }

    // Swift does not keep the order of keys.
    [Fact]
    public void TypeMayComeLast() {
      Host host = new();

      Assert.Equal(EngineStatus.Ok, host.TrySend("""{"time":1,"type":"mouseClick"}"""));
    }

    [Theory]
    [MemberData(nameof(InvalidEvents))]
    public void InvalidEventChangesNothing(string json) {
      Host host = new Host().WithEnglishAndRussian();
      host.Type(Host.Hello[..3]);

      EngineStatus status = host.TrySend(json);
      JsonArray actions = host.Type(Host.Hello[3..]).HoldSpace();

      Assert.Equal(EngineStatus.InvalidMessage, status);
      Assert.Equal("привет", (string?)Assert.Single(actions)!["replacement"]);
    }

    [Fact]
    public void RefusedLayoutsAreNotRemembered() {
      Host host = new Host().WithEnglishAndRussian();
      JsonObject twice = Host.Layout("00000419", "new", "ru");
      twice["keys"]!.AsArray().Add(twice["keys"]![0]!.DeepClone());
      JsonObject message = new() {
        ["type"] = "layoutsInstalledChanged",
        ["time"] = 5_000_000,
        ["layouts"] = new JsonArray(twice),
      };

      Assert.Equal(EngineStatus.InvalidMessage, host.TrySend(message.ToJsonString()));
      Assert.Equal(
          EngineStatus.InvalidMessage,
          host.TrySend("""
              {"type":"layoutChanged","time":5000000,"layout":"new","byUser":false}
              """));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"settings":{}}""")]
    [InlineData("""{"settings":null}""")]
    public void InvalidStartMakesNoEngine(string json) {
      EngineStatus status = EngineSession.Create(
          Encoding.UTF8.GetBytes(json), out EngineSession? session);

      Assert.Equal(EngineStatus.InvalidMessage, status);
      Assert.Null(session);
    }

    public static TheoryData<string, string, Func<Settings, object?>, object> EverySetting =>
        new() {
          { "autoCorrectionEnabled", "false", s => s.AutoCorrectionEnabled, false },
          {
            "triggerKeys",
            """["tab","space"]""",
            s => s.TriggerKeys,
            TriggerKeys.Tab | TriggerKeys.Space
          },
          { "excludedApps", """["b"]""", s => s.ExcludedApps.Entries.Single(), "b" },
          {
            "pausedUntil", "\"2027-01-01T10:00:00+02:00\"", s => s.PausedUntil,
            new DateTimeOffset(2027, 1, 1, 8, 0, 0, TimeSpan.Zero)
          },
          { "skipAfterManualLayoutSwitch", "false", s => s.SkipAfterManualLayoutSwitch, false },
          {
            "sensitivity", "\"cautious\"", s => s.Sensitivity,
            Core.Detection.Sensitivity.Cautious
          },
          { "statisticsEnabled", "true", s => s.StatisticsEnabled, true },
          { "analysisLogEnabled", "true", s => s.AnalysisLogEnabled, true },
          {
            "repeatedHotkeyFixesPreviousWord", "true", s => s.RepeatedHotkeyFixesPreviousWord, true
          },
          { "correctSwappedLetters", "true", s => s.CorrectSwappedLetters, true },
          { "correctNeighbouringKey", "true", s => s.CorrectNeighbouringKey, true },
          { "correctUkrainianEAndY", "true", s => s.CorrectUkrainianEAndY, true },
        };

    [Theory]
    [MemberData(nameof(EverySetting), DisableDiscoveryEnumeration = true)]
    public void SettingReachesTheEngine(
        string name, string value, Func<Settings, object?> read, object expected) {
      JsonObject settings = Host.Settings(s => s[name] = JsonNode.Parse(value));
      string json = $$"""{"type":"settingsChanged","time":1,"settings":{{settings}}}""";

      var changed = (SettingsChanged)Messages.ReadEvent(
          Encoding.UTF8.GetBytes(json), new LayoutNumbers());

      Assert.Equal(expected, read(changed.Settings));
    }

    private static IEnumerable<Type> KindsOf(Type parent, Assembly? where = null) {
      return (where ?? parent.Assembly).GetTypes()
          .Where(type => type.IsSubclassOf(parent) && !type.IsAbstract);
    }
  }
}
