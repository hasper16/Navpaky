using Navpaky.Core;

namespace Navpaky.EngineLibrary.Events {
  internal sealed record FocusChangedMessage(
      long Time, string App, bool IsPassword, bool IsElevated) : EventMessage(Time) {
    protected override InputEvent ToEvent(TimeSpan time, LayoutNumbers layouts) {
      // As a path, because only paths are compared in the form of the Excluded Apps (design D8).
      return new FocusChanged(time, new AppId(App), IsPassword, IsElevated);
    }
  }
}
