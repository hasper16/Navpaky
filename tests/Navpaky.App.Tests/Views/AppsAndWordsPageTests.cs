using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Navpaky.App.Localization;
using Navpaky.App.ViewModels;
using Navpaky.App.Views;
using Navpaky.Core;
using Navpaky.Core.Languages;
using Navpaky.Core.Tests;
using Navpaky.Core.Words;
using Xunit;

namespace Navpaky.App.Tests.Views {
  // Owner decision (fix-redesign-findings): words show as chips, as in prototype v24, and the
  // field that adds a word opens from the row's Add button.
  [Collection(nameof(Sta))]
  public sealed class AppsAndWordsPageTests {
    [Theory]
    [InlineData("ProtectedList")]
    [InlineData("LearnedList")]
    public void WordsAreChips(string list) {
      bool chips = false;
      Sta.Run(() => {
        Sta.EnsureApplication();
        Open(page => {
          var items = (ItemsControl)page.FindName(list);
          chips = items.ItemsPanel.LoadContent() is WrapPanel;
        });
      });

      Assert.True(chips);
    }

    [Theory]
    [InlineData("OpenProtected", "ProtectedEditor")]
    [InlineData("OpenLearned", "LearnedEditor")]
    public void AddOpensTheField(string open, string editor) {
      var before = Visibility.Visible;
      var after = Visibility.Collapsed;
      Sta.Run(() => {
        Sta.EnsureApplication();
        Open(page => {
          var field = (FrameworkElement)page.FindName(editor);
          before = field.Visibility;
          ((ButtonBase)page.FindName(open)).RaiseEvent(
              new RoutedEventArgs(ButtonBase.ClickEvent));
          after = field.Visibility;
        });
      });

      Assert.Equal(Visibility.Collapsed, before);
      Assert.Equal(Visibility.Visible, after);
    }

    [Fact]
    public void EveryLanguageCanTakeALearnedWord() {
      LocalizedChoice[] choices = [];
      Sta.Run(() => {
        Sta.EnsureApplication();
        Open(page => choices =
            [.. ((ComboBox)page.FindName("LearnedLanguage")).Items.Cast<LocalizedChoice>()]);
      });

      Assert.Equal(Enum.GetValues<Language>().Cast<object>(), choices.Select(c => c.Value));
      Assert.All(choices, choice => Assert.NotNull(
          Strings.ResourceManager.GetString(choice.Key, CultureInfo.InvariantCulture)));
    }

    // An exported word that an import refuses would be lost on the way to another PC.
    [Fact]
    public void EditorsTakeNoLongerWordThanAnImport() {
      int[] lengths = [];
      Sta.Run(() => {
        Sta.EnsureApplication();
        Open(page => lengths = [
            ((TextBox)page.FindName("NewProtected")).MaxLength,
            ((TextBox)page.FindName("NewLearned")).MaxLength,
        ]);
      });

      Assert.Equal([WordListFile.MaxWordLength, WordListFile.MaxWordLength], lengths);
    }

    // Spec tray-and-settings: a screen reader reads the result without the focus moving.
    [Fact]
    public void ResultOfATransferIsALiveRegion() {
      var setting = AutomationLiveSetting.Off;
      string shown = string.Empty;
      Sta.Run(() => {
        Sta.EnsureApplication();
        using var hub = new SettingsHub(new Settings(), _ => { }, new ManualClock());
        using var apps = new ExcludedAppsViewModel(hub, key => key);
        WordTransferViewModel transfer = Transfer();
        var page = new AppsAndWordsPage(
            apps, new WordsViewModel(_ => { }, () => TimeSpan.Zero), transfer);
        transfer.CheckAvailable();
        Sta.Flush();
        var status = (TextBlock)page.FindName("FilesStatus");
        setting = AutomationProperties.GetLiveSetting(status);
        shown = status.Text;
      });

      Assert.Equal(AutomationLiveSetting.Polite, setting);
      Assert.Equal(Strings.WordsUnavailable, shown);
    }

    private static WordTransferViewModel Transfer() {
      return new WordTransferViewModel(
          () => WordListsDocument.Empty, _ => { }, () => true, new ManualClock()) {
        IsAvailable = false,
      };
    }

    private static void Open(Action<AppsAndWordsPage> check) {
      using var hub = new SettingsHub(new Settings(), _ => { }, new ManualClock());
      using var apps = new ExcludedAppsViewModel(hub, key => key);
      var words = new WordsViewModel(_ => { }, () => TimeSpan.Zero);
      check(new AppsAndWordsPage(apps, words, Transfer()));
    }
  }
}
