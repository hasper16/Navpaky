using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Navpaky.App.Views;
using Xunit;

namespace Navpaky.App.Tests.Views {
  // Task 1.1 of fix-v1-followups: WPF UI sized its message box once, and for some text lengths
  // the last line got less height than it needs.
  [Collection(nameof(Sta))]
  public sealed class FittingMessageBoxTests {
    [Theory]
    [InlineData(nameof(Strings.PortableRemoveDataConfirm), "en")]
    [InlineData(nameof(Strings.PortableRemoveDataConfirm), "uk")]
    [InlineData(nameof(Strings.PortableRemoveDataConfirmProfile), "en")]
    [InlineData(nameof(Strings.PortableRemoveDataConfirmProfile), "uk")]
    public void EveryLineOfTheTextGetsItsHeight(string key, string language) {
      string text = Strings.ResourceManager.GetString(key, CultureInfo.GetCultureInfo(language))!;
      var shortOf = new List<int>();

      Sta.Run(() => {
        Sta.EnsureApplication();
        for (int length = 20; length <= text.Length; length += 3) {
          if (!Fits(text[..length])) {
            shortOf.Add(length);
          }
        }
      });

      Assert.Empty(shortOf);
    }

    private static bool Fits(string text) {
      var box = new FittingMessageBox {
        Title = Strings.PortableRemoveData,
        Content = text,
        PrimaryButtonText = Strings.PortableRemoveDataConfirmButton,
        CloseButtonText = Strings.WindowClose,
        ShowActivated = false,
      };

      // After WPF UI's own Loaded handler has placed the box.
      box.Loaded += (_, _) => box.Left = -20_000;
      _ = box.ShowDialogAsync(showAsDialog: false);
      Sta.Flush();
      try {
        var presenter = (ContentPresenter)box.Template.FindName("ContentPresenter", box);
        TextBlock shown = Descendant<TextBlock>(presenter);
        var needed = new TextBlock {
          Text = shown.Text,
          TextWrapping = shown.TextWrapping,
          TextAlignment = shown.TextAlignment,
          FontFamily = shown.FontFamily,
          FontSize = shown.FontSize,
        };
        needed.Measure(new Size(presenter.ActualWidth, double.PositiveInfinity));
        return presenter.ActualHeight + 0.01 >= needed.DesiredSize.Height;
      } finally {
        // WPF UI's Close() throws; its buttons close it through this command.
        box.TemplateButtonCommand.Execute(Wpf.Ui.Controls.MessageBoxButton.Close);
        Sta.Flush();
      }
    }

    private static T Descendant<T>(DependencyObject root)
        where T : DependencyObject {
      var pending = new Queue<DependencyObject>([root]);
      while (pending.TryDequeue(out DependencyObject? next)) {
        if (next is T found) {
          return found;
        }

        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(next); i++) {
          pending.Enqueue(VisualTreeHelper.GetChild(next, i));
        }
      }

      throw new InvalidOperationException($"No {typeof(T).Name} below the root.");
    }
  }
}
