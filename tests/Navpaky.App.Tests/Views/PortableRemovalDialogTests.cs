using System.Globalization;
using Navpaky.App.Updates;
using Navpaky.App.Views;
using Xunit;

namespace Navpaky.App.Tests.Views {
  // Task 1.2 of fix-v1-followups (spec tray-and-settings, "Remove data from this PC").
  [Collection(nameof(Sta))]
  public sealed class PortableRemovalDialogTests {
    [Fact]
    public void WithProfileStorageTheConfirmationWarnsAboutAnInstalledCopy() {
      Assert.Equal(
          Strings.PortableRemoveDataConfirmProfile, ConfirmText(PortableDataChoice.Profile));
      Assert.Contains("installed", English(nameof(Strings.PortableRemoveDataConfirmProfile)));
    }

    // No remembered location cannot reach the action; the warning is the safe side.
    [Fact]
    public void WithoutAKnownLocationTheConfirmationWarnsAboutAnInstalledCopy() =>
        Assert.Equal(Strings.PortableRemoveDataConfirmProfile, ConfirmText(null));

    [Fact]
    public void WithStorageNextToNavpakyTheConfirmationLeavesInstalledCopiesOut() {
      Assert.Equal(Strings.PortableRemoveDataConfirm, ConfirmText(PortableDataChoice.Beside));
      Assert.DoesNotContain("installed", English(nameof(Strings.PortableRemoveDataConfirm)));
    }

    [Fact]
    public void TheConfirmationOffersRemoveAndClose() {
      (string Primary, string Close) buttons = default;

      Sta.Run(() => {
        Sta.EnsureApplication();
        Wpf.Ui.Controls.MessageBox box =
            PortableRemovalDialog.Confirm(PortableDataChoice.Profile, owner: null);
        buttons = (box.PrimaryButtonText, box.CloseButtonText);
      });

      Assert.Equal(
          (Strings.PortableRemoveDataConfirmButton, Strings.WindowClose), buttons);
    }

    // Other tests switch Strings.Culture, so the wording check names its language.
    private static string English(string key) =>
        Strings.ResourceManager.GetString(key, CultureInfo.GetCultureInfo("en"))!;

    private static object? ConfirmText(PortableDataChoice? choice) {
      object? text = null;
      Sta.Run(() => {
        Sta.EnsureApplication();
        object content = PortableRemovalDialog.Confirm(choice, owner: null).Content;
        text = ((System.Windows.Controls.TextBlock)content).Text;
      });

      return text;
    }
  }
}
