using Navpaky.Core;

namespace Navpaky.EngineLibrary.Events {
  internal sealed record LayoutChangedMessage(long Time, string Layout, bool ByUser)
      : EventMessage(Time) {
    protected override InputEvent ToEvent(TimeSpan time, LayoutNumbers layouts) {
      return new LayoutChanged(time, layouts.NumberOf(Layout), ByUser);
    }
  }
}
