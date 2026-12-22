using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Navpaky.Setup.Tests {
  // Names the text of every TextBlock in the window that is narrower or shorter than its text.
  internal static class TextFit {
    public static IEnumerable<string> Clipped(Visual root) {
      foreach (TextBlock shown in Descendants<TextBlock>(root)) {
        if (!shown.IsVisible || string.IsNullOrEmpty(shown.Text)) {
          continue;
        }

        // The shown element itself, so its style's line height and padding count too.
        // DesiredSize includes the margin; ActualWidth and ActualHeight don't. Layout rounds the
        // width, and without the spare pixel a full line would seem to need a second one; a line
        // may then use that pixel.
        Thickness margin = shown.Margin;
        double width = shown.TextWrapping == TextWrapping.NoWrap
            ? double.PositiveInfinity
            : shown.ActualWidth + margin.Left + margin.Right + 1;
        shown.Measure(new Size(width, double.PositiveInfinity));
        var needed = new Size(
            Math.Max(0, shown.DesiredSize.Width - margin.Left - margin.Right),
            Math.Max(0, shown.DesiredSize.Height - margin.Top - margin.Bottom));
        shown.InvalidateMeasure();
        if (needed.Width > shown.ActualWidth + 1.5
            || needed.Height > shown.ActualHeight + 0.5
            || !InsideWindow(shown, root)) {
          yield return shown.Text;
        }
      }
    }

    // A TextBlock can keep its full size and still be cut by an ancestor's bounds. What a page
    // scrolls to is not cut, so below a scroll viewer only the width counts.
    private static bool InsideWindow(FrameworkElement shown, Visual root) {
      if (root is not FrameworkElement window) {
        return true;
      }

      Rect bounds = shown.TransformToAncestor(root)
          .TransformBounds(new Rect(0, 0, shown.ActualWidth, shown.ActualHeight));
      bool scrolls = false;
      for (DependencyObject? parent = VisualTreeHelper.GetParent(shown);
          parent is not null && parent != root;
          parent = VisualTreeHelper.GetParent(parent)) {
        scrolls |= parent is ScrollContentPresenter;
        if (parent is FrameworkElement element && element.ActualWidth > 0) {
          Rect box = element.TransformToAncestor(root)
              .TransformBounds(new Rect(0, 0, element.ActualWidth, element.ActualHeight));
          if (bounds.Right > box.Right + 0.5
              || (!scrolls && bounds.Bottom > box.Bottom + 0.5)) {
            return false;
          }
        }
      }

      return bounds.Right <= window.ActualWidth + 0.5
          && (scrolls || bounds.Bottom <= window.ActualHeight + 0.5);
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
