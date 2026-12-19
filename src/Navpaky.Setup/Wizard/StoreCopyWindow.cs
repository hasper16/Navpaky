using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Navpaky.Core;
using Navpaky.Setup.Install;
using Navpaky.Ui;
using MessageBox = Wpf.Ui.Controls.MessageBox;
using MessageBoxResult = Wpf.Ui.Controls.MessageBoxResult;

namespace Navpaky.Setup.Wizard {
  // Shown instead of the wizard while the current user has the Microsoft Store copy (spec
  // install-wizard, "No install beside the Store copy" and "Keep the Store copy's settings").
  internal static class StoreCopyWindow {
    public static (FittingMessageBox Box, CheckBox Keep) Create() {
      var keep = new CheckBox {
        Content = new TextBlock {
          Text = Text("StoreCopyKeep"),
          TextWrapping = TextWrapping.Wrap,
        },
        IsChecked = true,
        Margin = new Thickness(0, 12, 0, 0),
      };
      AutomationProperties.SetName(keep, Text("StoreCopyKeep"));
      var content = new StackPanel {
        Width = FittingMessageBox.TextWidth,
        HorizontalAlignment = HorizontalAlignment.Left,
      };
      content.Children.Add(new TextBlock {
        Text = Text("StoreCopyText"),
        TextWrapping = TextWrapping.Wrap,
      });
      content.Children.Add(keep);
      var box = new FittingMessageBox {
        Title = Text("StoreCopyTitle"),
        Content = content,
        PrimaryButtonText = Text("StoreCopyOpen"),
        CloseButtonText = Text("StoreCopyClose"),
      };
      return (box, keep);
    }

    public static async Task ShowAsync(string storeSettings, DataFolderPair data) {
      (FittingMessageBox box, CheckBox keep) = Create();
      if (await box.ShowDialogAsync() != MessageBoxResult.Primary) {
        return;
      }

      if (keep.IsChecked == true && Keep(storeSettings, data) is { } problem) {
        await new MessageBox {
          Title = Text("StoreCopyTitle"),
          Content = problem,
          CloseButtonText = Text("StoreCopyClose"),
        }.ShowDialogAsync();
      }

      OpenInstalledApps();
    }

    // Returns what to tell the user, or null when everything was kept. A backup a crashed run left
    // comes back first, as at the wizard's start: put back later, it would replace the kept files.
    public static string? Keep(string storeSettings, DataFolderPair data) {
      try {
        FreshBackups.RestoreLeftovers(data);
        if (FreshBackups.AnyLeft(data)) {
          return Text("StoreCopyKeepFailed");
        }

        IReadOnlyList<string> notCopied = StoreSettingsKeep.Copy(storeSettings, data.Roaming);
        return notCopied.Count == 0
            ? null
            : Text("StoreCopyNotKept").Replace("{0}", string.Join(", ", notCopied),
                StringComparison.Ordinal);
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
        Trace.WriteLine($"Store copy settings not kept: {e.GetType().Name}");
        return Text("StoreCopyKeepFailed");
      }
    }

    // Through explorer.exe by full path, as Navpaky opens Settings pages (Sonar S4036).
    private static void OpenInstalledApps() {
      string explorer = Path.Join(
          Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
      try {
        Process.Start(explorer, "ms-settings:appsfeatures")?.Dispose();
      } catch (System.ComponentModel.Win32Exception e) {
        Trace.WriteLine($"Installed apps not opened: {e.NativeErrorCode}");
      }
    }

    private static string Text(string key) {
      return Localizer.Instance[key];
    }
  }
}
