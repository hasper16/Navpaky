using System.Windows;
using MessageBox = Wpf.Ui.Controls.MessageBox;

namespace Navpaky.Ui {
  // WPF UI's message box sized to its content on every layout pass (design D1 of
  // fix-v1-followups and of fix-store-ui-texts).
  internal sealed class FittingMessageBox : MessageBox {
    // WPF UI's 450 less the content margins: plain text keeps WPF UI's width, so only a button
    // row that needs more widens the box.
    private const double _textWidth = 426;

    public FittingMessageBox() {
      // A derived type has no default style of its own.
      SetResourceReference(StyleProperty, typeof(MessageBox));

      // WPF UI's 450 splits into equal button columns too narrow for longer labels.
      MaxWidth = 600;
    }

    // WPF UI sets the size once, from a measure that ignores the buttons and that layout rounding
    // can undercut; WPF's own sizing measures content and buttons on every pass.
    protected override void OnLoaded() {
      if (Content is string text) {
        Content = new System.Windows.Controls.TextBlock {
          Text = text,
          TextWrapping = TextWrapping.Wrap,
          MaxWidth = _textWidth,
        };
      }

      base.OnLoaded();
      SetCurrentValue(SizeToContentProperty, SizeToContent.WidthAndHeight);
    }
  }
}
