using System.Text.Json;
using Navpaky.Core;
using Navpaky.Core.Words;
using Navpaky.EngineLibrary.Actions;
using Navpaky.EngineLibrary.Events;

namespace Navpaky.EngineLibrary {
  /// <summary>
  /// Turns the JSON of a host into the engine's types and back.
  /// </summary>
  internal static class Messages {
    public static StartMessage ReadStart(ReadOnlySpan<byte> json) {
      return JsonSerializer.Deserialize(json, MessagesJsonContext.Default.StartMessage)
          ?? throw new JsonException("The message is null.");
    }

    public static InputEvent ReadEvent(ReadOnlySpan<byte> json, LayoutNumbers layouts) {
      EventMessage message =
          JsonSerializer.Deserialize(json, MessagesJsonContext.Default.EventMessage)
          ?? throw new JsonException("The message is null.");
      return message.ToEvent(layouts);
    }

    public static byte[] Write(
        IReadOnlyList<EngineAction> actions,
        Engine engine,
        LayoutNumbers layouts,
        TimeSpan now) {
      var answer = new AnswerMessage(
          [.. actions.Select(action => ActionMessage.Of(action, layouts))],
          StateMessage.Of(engine, now));
      return JsonSerializer.SerializeToUtf8Bytes(
          answer, MessagesJsonContext.Default.AnswerMessage);
    }

    public static byte[] Write(WordListsDocument lists) {
      return JsonSerializer.SerializeToUtf8Bytes(
          lists, MessagesJsonContext.Default.WordListsDocument);
    }

    // The JSON reader checks no list for null entries.
    public static WordListsDocument Checked(WordListsDocument lists) {
      return lists.Protected.Any(word => word is null) || lists.Learned.Any(word => word is null)
          ? throw new JsonException("A word is null.")
          : lists;
    }

    public static long? Microseconds(TimeSpan? time) {
      return time?.Ticks / TimeSpan.TicksPerMicrosecond;
    }
  }
}
