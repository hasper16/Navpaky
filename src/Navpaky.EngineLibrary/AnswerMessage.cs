using Navpaky.EngineLibrary.Actions;

namespace Navpaky.EngineLibrary {
  internal sealed record AnswerMessage(IReadOnlyList<ActionMessage> Actions, StateMessage State);
}
