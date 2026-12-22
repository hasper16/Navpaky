using System.Windows;
using System.Windows.Controls;
using Navpaky.Core;

namespace Navpaky.Ui {
  /// <summary>
  /// The list of interface languages, each by its own name, after "Same as Windows"; its
  /// <c>SelectedValue</c> is a <see cref="UiLanguage"/>. Settings, the welcome window and the
  /// install wizard share it (design D2 of add-interface-languages).
  /// </summary>
  public sealed class LanguageBox : ComboBox {
    /// <summary>Initializes a new instance of the <see cref="LanguageBox"/> class.</summary>
    public LanguageBox() {
      // A subclass gets no implicit style of its own: it takes the themed combo box's.
      SetResourceReference(StyleProperty, typeof(ComboBox));
      SelectedValuePath = nameof(Tag);
      var system = new ComboBoxItem { Tag = UiLanguage.System };
      system.SetBinding(ContentControl.ContentProperty, LocExtension.Binding("UiLanguageSystem"));
      Items.Add(system);
      foreach (InterfaceLanguage language in UiCulture.Languages) {
        Items.Add(new ComboBoxItem { Tag = language.Choice, Content = language.OwnName });
      }
    }
  }
}
