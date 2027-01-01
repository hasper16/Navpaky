namespace Navpaky.EngineLibrary.Actions {
  internal sealed record WordListsMergedMessage(int Added, int Present, int NoRoom)
      : ActionMessage;
}
