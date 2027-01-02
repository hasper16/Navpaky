using Navpaky.Core;

namespace Navpaky.EngineLibrary.Events {
  internal sealed record MouseClickMessage(long Time) : EventMessage(Time) {
    protected override InputEvent ToEvent(TimeSpan time, LayoutNumbers layouts) {
      return new MouseClick(time);
    }
  }
}
