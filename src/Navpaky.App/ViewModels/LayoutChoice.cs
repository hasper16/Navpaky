using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Navpaky.Core.Languages;

namespace Navpaky.App.ViewModels {
  // One installed Layout in the quick panel (design D3 of improve-quick-panel-and-word-lists).
  internal sealed class LayoutChoice : ObservableObject {
    private LayoutChoice(LayoutId id, string name) {
      Id = id;
      Name = name;
    }

    public LayoutId Id { get; }

    public string Name { get; }

    public bool IsCurrent { get; private set; }

    // The choices in the order of Windows. Layouts of one Language also get the region and the
    // name Windows stores for the Layout, which textOf reads.
    public static IReadOnlyList<LayoutChoice> Of(
        IReadOnlyList<LayoutId> layouts, Func<LayoutId, string?> textOf) {
      ILookup<string, LayoutId> byLanguage = layouts.ToLookup(layout => layout.LanguageCode);
      return [.. layouts.Select(layout => {
        bool shared = byLanguage[layout.LanguageCode].Count() > 1;
        string name = shared
            ? FullName(layout, textOf(layout))
            : LanguageName(layout.LanguageCode);
        return new LayoutChoice(layout, name);
      })];
    }

    // The language as its speakers write it, such as "Українська", or the code when unknown.
    public static string LanguageName(string code) {
      try {
        return NameOf(CultureInfo.GetCultureInfo(code), code);
      } catch (CultureNotFoundException) {
        return code;
      }
    }

    // Told each time, even when nothing changed: a click has already turned the button over.
    public void Mark(LayoutId? current) {
      IsCurrent = Id == current;
      OnPropertyChanged(nameof(IsCurrent));
    }

    private static string FullName(LayoutId layout, string? text) {
      string name;
      try {
        name = NameOf(CultureInfo.GetCultureInfo(layout.LanguageId), layout.LanguageCode);
      } catch (CultureNotFoundException) {
        name = layout.LanguageCode;
      }

      return string.IsNullOrEmpty(text) ? name : $"{name} – {text}";
    }

    // Its own capital, not the interface's: Turkish would make "italiano" "İtaliano". Georgian
    // writes no capital at the start of a word, although Unicode has one.
    private static string NameOf(CultureInfo culture, string code) {
      string name = culture.NativeName;
      if (name.Length == 0) {
        return code;
      }

      return name[0] is >= '\u10D0' and <= '\u10FF'
          ? name
          : culture.TextInfo.ToUpper(name[0]) + name[1..];
    }
  }
}
