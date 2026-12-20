using System.Windows.Automation;
using System.Windows.Controls;
using Navpaky.App.Updates;
using Navpaky.App.Views;
using Xunit;

namespace Navpaky.App.Tests.Views {
  [Collection(nameof(Sta))]
  public sealed class StoreConflictWindowTests {
    [Fact]
    public void NamesTheCopyAndOffersRemovalWithTheImportSelected() {
      Sta.Run(() => {
        (Wpf.Ui.Controls.MessageBox window, CheckBox import) =
            StoreConflictWindow.Create(GitHubCopy.PerUser);

        Assert.Equal(Strings.StoreConflictTitle, window.Title);
        Assert.Equal(Strings.StoreConflictRemove, window.PrimaryButtonText);
        Assert.Equal(Strings.LocationNotNow, window.CloseButtonText);
        Assert.Contains(
            ((StackPanel)window.Content).Children.OfType<TextBlock>(),
            text => text.Text == Strings.StoreConflictPerUser);
        Assert.Equal(Strings.StoreConflictImport, ((TextBlock)import.Content).Text);
        Assert.Equal(Strings.StoreConflictImport, AutomationProperties.GetName(import));
        Assert.True(import.IsChecked);
        Assert.False(window.ShowActivated);
        Assert.False(window.Topmost);
        Assert.True(window.ShowInTaskbar);
      });
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 1)]
    public void FlashesOnlyWhenWindowsRefusesTheForeground(bool activated, int flashes) {
      int flashed = 0;

      StoreConflictWindow.Present(() => activated, () => flashed++);

      Assert.Equal(flashes, flashed);
    }

    // The window takes focus now, so a stray Enter must not choose the removal.
    [Fact]
    public void EnterDoesNotChooseTheRemoval() {
      Sta.Run(() => {
        Sta.EnsureApplication();
        (Wpf.Ui.Controls.MessageBox window, _) = StoreConflictWindow.Create(GitHubCopy.PerUser);
        window.Loaded += (_, _) => window.Left = -20_000;
        _ = window.ShowDialogAsync(showAsDialog: false);
        Sta.Flush();
        try {
          Assert.DoesNotContain(
              TitleBarButtons.Descendants(window).OfType<Button>(),
              button => button.IsDefault && Equals(button.Content, Strings.StoreConflictRemove));
        } finally {
          window.TemplateButtonCommand.Execute(Wpf.Ui.Controls.MessageBoxButton.Close);
          Sta.Flush();
        }
      });
    }
  }
}
