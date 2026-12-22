using System.Globalization;
using System.Windows.Data;

namespace Navpaky.Ui {
  /// <summary>
  /// Turns a heading's text into the one font that has all its letters, so no word mixes two
  /// (design D7 of add-interface-languages).
  /// </summary>
  public sealed class HeadingFontConverter : IValueConverter {
    private HeadingFontConverter() {
    }

    /// <summary>Gets the converter.</summary>
    public static HeadingFontConverter Instance { get; } = new();

    /// <inheritdoc/>
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
      return BrandFonts.ForHeading(value as string ?? string.Empty);
    }

    /// <inheritdoc/>
    public object ConvertBack(
        object value, Type targetType, object parameter, CultureInfo culture) {
      throw new NotSupportedException();
    }
  }
}
