using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Navpaky.Setup.Tests {
  // Names the text of every TextBlock in the window that is narrower or shorter than its text.
  internal static class TextFit {
    public static IEnumerable<string> Clipped(Visual root) {
      foreach (TextBlock shown in Descendants<TextBlock>(root)) {
        if (shown.Visibility != Visibility.Visible || string.IsNullOrEmpty(shown.Text)) {
          continue;
        }

        var needed = new TextBlock {
          Text = shown.Text,
          TextWrapping = shown.TextWrapping,
          FontFamily = shown.FontFamily,
          FontSize = shown.FontSize,
          FontWeight = shown.FontWeight,
        };
        double width = shown.TextWrapping == TextWrapping.NoWrap
            ? double.PositiveInfinity
            : shown.ActualWidth;
        needed.Measure(new Size(width, double.PositiveInfinity));
        if (needed.DesiredSize.Width > shown.ActualWidth + 0.5
            || needed.DesiredSize.Height > shown.ActualHeight + 0.5
            || !InsideWindow(shown, root)) {
          yield return shown.Text;
        }
      }
    }

    // A TextBlock can keep its full size and still be cut by an ancestor's bounds.
    private static bool InsideWindow(FrameworkElement shown, Visual root) {
      if (root is not FrameworkElement window) {
        return true;
      }

      Rect bounds = shown.TransformToAncestor(root)
          .TransformBounds(new Rect(0, 0, shown.ActualWidth, shown.ActualHeight));
      for (DependencyObject? parent = VisualTreeHelper.GetParent(shown);
          parent is not null && parent != root;
          parent = VisualTreeHelper.GetParent(parent)) {
        if (parent is FrameworkElement element && element.ActualWidth > 0) {
          Rect box = element.TransformToAncestor(root)
              .TransformBounds(new Rect(0, 0, element.ActualWidth, element.ActualHeight));
          if (bounds.Right > box.Right + 0.5 || bounds.Bottom > box.Bottom + 0.5) {
            return false;
          }
        }
      }

      return bounds.Right <= window.ActualWidth + 0.5;
    }

    private static IEnumerable<T> Descendants<T>(DependencyObject root)
        where T : DependencyObject {
      var pending = new Queue<DependencyObject>([root]);
      while (pending.TryDequeue(out DependencyObject? next)) {
        if (next is T found) {
          yield return found;
        }

        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(next); i++) {
          pending.Enqueue(VisualTreeHelper.GetChild(next, i));
        }
      }
    }
  }
}
