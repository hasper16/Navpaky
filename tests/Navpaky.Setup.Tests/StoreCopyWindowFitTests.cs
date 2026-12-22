using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Navpaky.Setup.Wizard;
using Navpaky.Ui;
using Xunit;

namespace Navpaky.Setup.Tests {
  // fix-store-ui-texts: in Ukrainian the window cut its check box and its primary button short.
  [Collection(nameof(SharedLanguage))]
  public sealed class StoreCopyWindowFitTests {
    public static TheoryData<string> Languages =>
        [.. UiCulture.All.Select(culture => culture.Name)];

    [Theory]
    [MemberData(nameof(Languages))]
    public void EveryLabelShowsWhole(string language) {
      var clipped = new List<string>();
      Sta.Run(() => {
        Localizer.Instance.Use(CultureInfo.GetCultureInfo(language));

        // As the wizard does at start: windows take the brand font once loaded.
        BrandFonts.Apply();
        try {
          (Wpf.Ui.Controls.MessageBox box, _) = StoreCopyWindow.Create();
          box.ShowActivated = false;
          box.Loaded += (_, _) => box.Left = -20_000;
          _ = box.ShowDialogAsync(showAsDialog: false);
          Sta.Flush();
          try {
            clipped.AddRange(TextFit.Clipped(box));
          } finally {
            box.TemplateButtonCommand.Execute(Wpf.Ui.Controls.MessageBoxButton.Close);
            Sta.Flush();
          }
        } finally {
          Localizer.Instance.Use(CultureInfo.GetCultureInfo("en"));
        }
      });

      Assert.Empty(clipped);
    }
  }
}
