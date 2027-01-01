using Navpaky.Core;

namespace Navpaky.EngineLibrary.Events {
  internal sealed record ReplacementFinishedMessage(long Time, bool Applied)
      : EventMessage(Time) {
    protected override InputEvent ToEvent(TimeSpan time, LayoutNumbers layouts) {
      return new ReplacementFinished(time, Applied);
    }
  }
}
