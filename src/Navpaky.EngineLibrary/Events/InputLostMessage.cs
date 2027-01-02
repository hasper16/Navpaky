using Navpaky.Core;

namespace Navpaky.EngineLibrary.Events {
  internal sealed record InputLostMessage(long Time) : EventMessage(Time) {
    protected override InputEvent ToEvent(TimeSpan time, LayoutNumbers layouts) {
      return new InputLost(time);
    }
  }
}
