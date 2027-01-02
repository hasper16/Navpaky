using Navpaky.Core;

namespace Navpaky.EngineLibrary.Events {
  internal sealed record LayoutsInstalledChangedMessage(
      long Time, IReadOnlyList<LayoutMessage> Layouts) : EventMessage(Time) {
    protected override InputEvent ToEvent(TimeSpan time, LayoutNumbers layouts) {
      return layouts.Install(time, Layouts);
    }
  }
}
