using Navpaky.Ui;
using Wpf.Ui.Controls;

namespace Navpaky.App.Views {
  // A message box that waits in the taskbar: it takes no focus, stays below other windows and
  // doesn't block Navpaky's own (design D6 of resolve-duplicate-install).
  internal static class QuietMessage {
    // primary is null for a message that can only be closed.
    public static MessageBox Create(string title, string text, string? primary, string close) {
      return new FittingMessageBox {
        Title = title,
        Content = text,
        PrimaryButtonText = primary ?? string.Empty,
        IsPrimaryButtonEnabled = primary is not null,
        CloseButtonText = close,
        ShowActivated = false,
        ShowInTaskbar = true,

        // WPF UI's style makes it a tool window, which gets no taskbar button.
        WindowStyle = System.Windows.WindowStyle.SingleBorderWindow,

        // WPF UI's constructor turns it on.
        Topmost = false,
      };
    }

    // Returns whether the primary button closed it.
    public static async Task<bool> ShowAsync(MessageBox message) {
      return await message.ShowDialogAsync(showAsDialog: false) == MessageBoxResult.Primary;
    }
  }
}
