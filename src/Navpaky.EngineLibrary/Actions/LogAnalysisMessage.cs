using Navpaky.Core.Detection;

namespace Navpaky.EngineLibrary.Actions {
  internal sealed record LogAnalysisMessage(
      string Word,
      string Layout,
      IReadOnlyList<RenderingMessage> Renderings,
      DecisionKind Decision,
      bool ProtectedWord,
      string? Typo) : ActionMessage;
}
