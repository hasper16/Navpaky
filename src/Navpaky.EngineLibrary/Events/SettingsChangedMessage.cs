using Navpaky.Core;

namespace Navpaky.EngineLibrary.Events {
  internal sealed record SettingsChangedMessage(long Time, SettingsMessage Settings)
      : EventMessage(Time) {
    protected override InputEvent ToEvent(TimeSpan time, LayoutNumbers layouts) {
      return new SettingsChanged(time, Settings.ToSettings());
    }
  }
}
