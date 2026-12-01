using System.Windows;
using Navpaky.App.Views;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  [Collection(nameof(Sta))]
  public sealed class DuplicateOfferWindowTests {
    [Fact]
    public void TakesNoFocusAndStaysBelowOtherWindowsButInTheTaskbar() {
      Sta.Run(() => {
        Wpf.Ui.Controls.MessageBox window = QuietMessage.Create("Title", "Text", "Yes", "No");

        Assert.False(window.ShowActivated);
        Assert.False(window.Topmost);
        Assert.True(window.ShowInTaskbar);
        Assert.Equal("Title", window.Title);
        Assert.Equal("Text", window.Content);
        Assert.Equal("Yes", window.PrimaryButtonText);
        Assert.Equal("No", window.CloseButtonText);
      });
    }

    [Fact]
    public void AMessageHasOnlyTheCloseButton() {
      Sta.Run(() => {
        Wpf.Ui.Controls.MessageBox window = QuietMessage.Create("Title", "Text", null, "Close");

        Assert.Equal(string.Empty, window.PrimaryButtonText);
        Assert.Equal("Close", window.CloseButtonText);
      });
    }

    // A modal window would block here until it closes, and would disable the app's others.
    // Minimised, so nothing appears on the desktop the tests run on.
    [Fact]
    public void ShowingItDoesNotBlockTheOthers() {
      Sta.Run(() => {
        Sta.EnsureApplication();
        var other = new Window();
        Wpf.Ui.Controls.MessageBox window = QuietMessage.Create("Title", "Text", "Yes", "No");
        window.WindowState = WindowState.Minimized;

        Task<bool> answer = QuietMessage.ShowAsync(window);

        Assert.False(answer.IsCompleted);
        Assert.True(window.IsVisible);
        Assert.True(other.IsEnabled);
        ((Window)window).Close();
        Sta.Flush();
        Assert.True(answer.IsCompletedSuccessfully);
      });
    }
  }
}
