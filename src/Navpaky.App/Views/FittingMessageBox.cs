using Wpf.Ui.Controls;

namespace Navpaky.App.Views {
  // WPF UI's message box with a height that always fits its text (design D1 of
  // fix-v1-followups).
  internal sealed class FittingMessageBox : MessageBox {
    public FittingMessageBox() {
      // A derived type has no default style of its own.
      SetResourceReference(StyleProperty, typeof(MessageBox));
    }

    // WPF UI sets the height once, from a measure that layout rounding can undercut; WPF's own
    // sizing measures the content at the final width on every pass.
    protected override void OnLoaded() {
      base.OnLoaded();
      SetCurrentValue(SizeToContentProperty, System.Windows.SizeToContent.Height);
    }
  }
}
