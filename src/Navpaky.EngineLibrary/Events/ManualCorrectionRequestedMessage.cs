using Navpaky.Core;

namespace Navpaky.EngineLibrary.Events {
  internal sealed record ManualCorrectionRequestedMessage(
      long Time, string? Selection = null, bool SelectionUnreadable = false)
      : EventMessage(Time) {
    protected override InputEvent ToEvent(TimeSpan time, LayoutNumbers layouts) {
      return new ManualCorrectionRequested(time, Selection, SelectionUnreadable);
    }
  }
}
