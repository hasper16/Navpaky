using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Navpaky.EngineLibrary.Actions;
using Navpaky.EngineLibrary.Events;
using Xunit;

namespace Navpaky.EngineLibrary.Tests {
  // The messages in docs/engine-library.md, as a host's author copies them.
  public sealed class DocumentTests {
    private static readonly string _document =
        File.ReadAllText(Path.Join(AppContext.BaseDirectory, "engine-library.md"));

    [Fact]
    public void StartMessageCreatesAnEngine() {
      string json = Assert.Single(Blocks("start"));

      EngineStatus status = EngineSession.Create(Encoding.UTF8.GetBytes(json), out _);

      Assert.Equal(EngineStatus.Ok, status);
    }

    [Fact]
    public void EveryEventIsDescribedAndAccepted() {
      var host = new Host();
      host.Send("layoutsInstalledChanged", new() {
        ["layouts"] = new JsonArray(
            Host.Layout("00000415", "com.example.polish", "pl")),
      });
      string[] blocks = Blocks("event");

      Assert.All(blocks, json => Assert.Equal(EngineStatus.Ok, host.TrySend(json)));
      Assert.Equal(TypesOf<EventMessage>(), blocks.Select(TypeOf).Order());
    }

    [Fact]
    public void EveryActionIsDescribedAsWritten() {
      string[] blocks = Blocks("action");

      Assert.All(blocks, json => Assert.Equal(
          Compact(json),
          Compact(JsonSerializer.Serialize(
              JsonSerializer.Deserialize(json, MessagesJsonContext.Default.ActionMessage)!,
              MessagesJsonContext.Default.ActionMessage))));
      Assert.Equal(TypesOf<ActionMessage>(), blocks.Select(TypeOf).Order());
    }

    [Fact]
    public void AnswerIsDescribedAsWritten() {
      string json = Assert.Single(Blocks("answer"));

      string written = JsonSerializer.Serialize(
          JsonSerializer.Deserialize(json, MessagesJsonContext.Default.AnswerMessage)!,
          MessagesJsonContext.Default.AnswerMessage);

      Assert.Equal(Compact(json), Compact(written));
    }

    private static string[] Blocks(string kind) {
      string start = $"json {kind}";
      return [.. _document.Split("```")
          .Where(part => part.StartsWith(start, StringComparison.Ordinal))
          .Select(part => part[start.Length..])];
    }

    private static string TypeOf(string json) {
      using JsonDocument document = JsonDocument.Parse(json);
      return document.RootElement.GetProperty("type").GetString()!;
    }

    private static IEnumerable<string> TypesOf<T>() {
      return typeof(T).GetCustomAttributes<JsonDerivedTypeAttribute>()
          .Select(attribute => (string)attribute.TypeDiscriminator!).Order();
    }

    // Without spaces and escapes.
    private static string Compact(string json) {
      return JsonNode.Parse(json)!.ToJsonString();
    }
  }
}
