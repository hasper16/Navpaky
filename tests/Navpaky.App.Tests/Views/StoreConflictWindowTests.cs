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
  }
}
