using System.Windows;
using System.Windows.Controls;
using Navpaky.App.Updates;
using MessageBox = Wpf.Ui.Controls.MessageBox;

namespace Navpaky.App.Views {
  // The Store copy's conflict window (spec store-package, "Conflict window in the Store copy"),
  // a quiet message with the import box.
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
          MaxWidth = 430,
        },
        IsChecked = true,
        Margin = new Thickness(0, 12, 0, 0),
      };
      var content = new StackPanel();
      content.Children.Add(new TextBlock {
        Text = StoreConflictTexts.For(copy),
        TextWrapping = TextWrapping.Wrap,
        MaxWidth = 460,
      });
      content.Children.Add(import);
      window.Content = content;
      return (window, import);
    }

    public static async Task<StoreConflictAnswer> AskAsync(GitHubCopy copy) {
      (MessageBox window, CheckBox import) = Create(copy);
      if (!await QuietMessage.ShowAsync(window)) {
        return StoreConflictAnswer.NotNow;
      }

      return import.IsChecked == true
          ? StoreConflictAnswer.RemoveWithImport
          : StoreConflictAnswer.Remove;
    }
  }
}
