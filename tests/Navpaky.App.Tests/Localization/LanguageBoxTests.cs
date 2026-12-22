using System.Globalization;
using System.Windows.Controls;
using Navpaky.Core;
using Navpaky.Ui;
using Xunit;

namespace Navpaky.App.Tests.Localization {
  // The one language list of Settings, Welcome and the wizard.
  [Collection(nameof(Sta))]
  public sealed class LanguageBoxTests {
    [Fact]
    public void OffersWindowsThenEveryLanguageByItsOwnName() {
      Sta.Run(() => {
        ComboBoxItem[] items = [.. new LanguageBox().Items.Cast<ComboBoxItem>()];

        Assert.Equal(UiLanguage.System, items[0].Tag);
        Assert.Equal(
            UiCulture.Languages.Select(language => language.OwnName),
            items.Skip(1).Select(item => (string)item.Content));
      });
    }

    [Fact]
    public void SelectsByTheChoice() {
      Sta.Run(() => {
        var box = new LanguageBox { SelectedValue = UiLanguage.Greek };

        Assert.Equal("Ελληνικά", ((ComboBoxItem)box.SelectedItem).Content);
        box.SelectedIndex = 0;
        Assert.Equal(UiLanguage.System, box.SelectedValue);
      });
    }

    [Fact]
    public void SameAsWindowsFollowsTheInterfaceLanguage() {
      Sta.Run(() => {
        CultureInfo before = Localizer.Instance.Culture;
        try {
          Localizer.Instance.Use(CultureInfo.GetCultureInfo("en"));
          var box = new LanguageBox { SelectedValue = UiLanguage.System };
          Assert.Equal("Same as Windows", box.SelectionBoxItem);

          Localizer.Instance.Use(CultureInfo.GetCultureInfo("uk"));

          Assert.Equal("Як у Windows", box.SelectionBoxItem);
        } finally {
          Localizer.Instance.Use(before);
        }
      });
    }
  }
}
