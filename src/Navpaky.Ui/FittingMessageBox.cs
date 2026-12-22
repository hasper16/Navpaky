using System.Windows;
using MessageBox = Wpf.Ui.Controls.MessageBox;

namespace Navpaky.Ui {
  // WPF UI's message box sized to its content on every layout pass (design D1 of
  // fix-v1-followups and of fix-store-ui-texts).
  internal sealed class FittingMessageBox : MessageBox {
    // WPF UI's 450 less the content margins. Content this wide never sizes the box from wrapping
    // text, whose width shifts with layout rounding; only a wider button row widens the box.
    public const double TextWidth = 426;

    public FittingMessageBox() {
      // A derived type has no default style of its own.
      SetResourceReference(StyleProperty, typeof(MessageBox));

      // WPF UI sizes each button from this width; its 450 is too narrow for longer labels, and
      // 600 cut them in German, French, Italian, Greek, Bulgarian and Kazakh.
      MaxWidth = 800;
    }

    // WPF UI sets the size once, from a measure that ignores the buttons and that layout rounding
    // can undercut; WPF's own sizing measures content and buttons on every pass.
    protected override void OnLoaded() {
      base.OnLoaded();
      SetCurrentValue(SizeToContentProperty, SizeToContent.WidthAndHeight);
    }

    protected override void OnContentChanged(object oldContent, object newContent) {
      base.OnContentChanged(oldContent, newContent);
      if (newContent is string text) {
        Content = new System.Windows.Controls.TextBlock {
          Text = text,
          TextWrapping = TextWrapping.Wrap,
          Width = TextWidth,
        };
      }
    }
  }
}
