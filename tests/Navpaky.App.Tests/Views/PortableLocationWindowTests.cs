using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Navpaky.App.Updates;
using Navpaky.App.Views;
using Xunit;

namespace Navpaky.App.Tests.Views {
  [Collection(nameof(Sta))]
  public sealed class PortableLocationWindowTests {
    [Fact]
    public void OffersProfileAndBesideWithNeitherPreselectedUntilChosen() {
      PortableDataChoice? initialChoice = null;
      bool continueBeforePick = true;
      bool continueAfterPick = false;
      PortableDataChoice? selectedAfterContinue = null;

      Sta.Run(() => {
        Sta.EnsureApplication();
        var window = new PortableLocationWindow();
        try {
          var profile = (RadioButton)window.FindName("ProfileOption");
          var beside = (RadioButton)window.FindName("BesideOption");
          var proceed = (Button)window.FindName("ContinueButton");

          initialChoice = window.Choice;
          continueBeforePick = proceed.IsEnabled;

          beside.IsChecked = true;
          continueAfterPick = proceed.IsEnabled;
          selectedAfterContinue = window.SelectedChoice;

          Assert.False(profile.IsChecked);
        } finally {
          window.Close();
        }
      });

      Assert.Null(initialChoice);
      Assert.False(continueBeforePick);
      Assert.True(continueAfterPick);
      Assert.Equal(PortableDataChoice.Beside, selectedAfterContinue);
    }

    [Fact]
    public void ClosingWithoutConfirmingLeavesChoiceNull() {
      PortableDataChoice? choice = PortableDataChoice.Profile;

      Sta.Run(() => {
        Sta.EnsureApplication();
        var window = new PortableLocationWindow();
        var profile = (RadioButton)window.FindName("ProfileOption");
        profile.IsChecked = true;
        window.Close();
        choice = window.Choice;
      });

      Assert.Null(choice);
    }

    [Fact]
    public void ClickingContinueRecordsChoiceAndCloses() {
      PortableDataChoice? choice = null;

      Sta.Run(() => {
        Sta.EnsureApplication();
        var window = new PortableLocationWindow();
        var beside = (RadioButton)window.FindName("BesideOption");
        var proceed = (Button)window.FindName("ContinueButton");
        beside.IsChecked = true;
        proceed.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        choice = window.Choice;
      });

      Assert.Equal(PortableDataChoice.Beside, choice);
    }

    [Fact]
    public void SelectedChoiceIsNullBeforePickAndClickingContinueStaysOpen() {
      PortableDataChoice? selected = PortableDataChoice.Profile;
      PortableDataChoice? choice = PortableDataChoice.Profile;

      Sta.Run(() => {
        Sta.EnsureApplication();
        var window = new PortableLocationWindow();
        try {
          var proceed = (Button)window.FindName("ContinueButton");
          proceed.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
          selected = window.SelectedChoice;
          choice = window.Choice;
        } finally {
          window.Close();
        }
      });

      Assert.Null(selected);
      Assert.Null(choice);
    }
  }
}
