using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using Navpaky.App.Updates;
using Navpaky.Ui;
using Navpaky.Win32;
using MessageBox = Wpf.Ui.Controls.MessageBox;

namespace Navpaky.App.Views {
  // The Store copy's conflict window (spec store-package, "Conflict window in the Store copy"),
  // a quiet message with the import box that comes to the front once shown (design D3).
  internal static class StoreConflictWindow {
    public static (MessageBox Window, CheckBox Import) Create(GitHubCopy copy) {
      MessageBox window = QuietMessage.Create(
          Strings.StoreConflictTitle,
          string.Empty,
          Strings.StoreConflictRemove,
          Strings.LocationNotNow);
      var import = new CheckBox {
        Content = new TextBlock {
          Text = Strings.StoreConflictImport,
          TextWrapping = TextWrapping.Wrap,
        },
        IsChecked = true,
        Margin = new Thickness(0, 12, 0, 0),
      };
      AutomationProperties.SetName(import, Strings.StoreConflictImport);
      var content = new StackPanel {
        Width = FittingMessageBox.TextWidth,
        HorizontalAlignment = HorizontalAlignment.Left,
      };
      content.Children.Add(new TextBlock {
        Text = StoreConflictTexts.For(copy),
        TextWrapping = TextWrapping.Wrap,
      });
      content.Children.Add(import);
      window.Content = content;

      // WPF UI makes the primary button the default; the window takes focus, so a stray Enter
      // would choose the removal.
      window.Loaded += (_, _) => {
        foreach (Button button in TitleBarButtons.Descendants(window).OfType<Button>()) {
          button.IsDefault = false;
        }
      };
      return (window, import);
    }

    public static async Task<StoreConflictAnswer> AskAsync(GitHubCopy copy) {
      (MessageBox window, CheckBox import) = Create(copy);
      window.ContentRendered += (_, _) => Present(
          window.Activate, () => TaskbarButton.Flash(new WindowInteropHelper(window).Handle));
      if (!await QuietMessage.ShowAsync(window)) {
        return StoreConflictAnswer.NotNow;
      }

      return import.IsChecked == true
          ? StoreConflictAnswer.RemoveWithImport
          : StoreConflictAnswer.Remove;
    }

    // Windows refuses the foreground while the user works in another app; the flash stands in.
    public static void Present(Func<bool> activate, Action flash) {
      if (!activate()) {
        flash();
      }
    }
  }
}
