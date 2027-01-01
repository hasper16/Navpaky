namespace Navpaky.EngineLibrary.Actions {
  internal sealed record TypeOverSelectionMessage(string Selected, string Replacement)
      : ActionMessage;
}
