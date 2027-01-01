using Navpaky.Core.Detection;

namespace Navpaky.EngineLibrary.Actions {
  internal sealed record RenderingMessage(string Layout, string Text) {
    public static RenderingMessage Of(TargetRendering rendering, LayoutNumbers layouts) {
      return new RenderingMessage(layouts.NameOf(rendering.Layout), rendering.Text);
    }

    // Without the members, so typed text cannot reach logs.
    public override string ToString() {
      return nameof(RenderingMessage);
    }
  }
}
