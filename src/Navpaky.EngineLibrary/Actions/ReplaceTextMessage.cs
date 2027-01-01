namespace Navpaky.EngineLibrary.Actions {
  internal sealed record ReplaceTextMessage(
      string Expected, string Replacement, int Erase, bool MustMatch) : ActionMessage;
}
