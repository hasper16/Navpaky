using Navpaky.Core;

namespace Navpaky.EngineLibrary.Events {
  internal sealed record SelfPauseChangedMessage(long Time, bool Paused) : EventMessage(Time) {
    protected override InputEvent ToEvent(TimeSpan time, LayoutNumbers layouts) {
      return new SelfPauseChanged(time, Paused);
    }
  }
}
