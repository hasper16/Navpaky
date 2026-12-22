using System.Globalization;
using Navpaky.App.Updates;
using Navpaky.App.Views;
using Navpaky.Setup.Tests;
using Navpaky.Ui;
using Xunit;
using MessageBox = Wpf.Ui.Controls.MessageBox;

namespace Navpaky.App.Tests.Views {
  // fix-store-ui-texts: in Ukrainian the Store windows cut "open Installed apps" short.
  [Collection(nameof(Sta))]
  public sealed class QuietMessageFitTests {
    private static bool _warm;

    public static TheoryData<string> Languages =>
        [.. UiCulture.All.Select(culture => culture.Name)];

    [Theory]
    [MemberData(nameof(Languages))]
    public void TheStoreConflictWindowShowsEveryLabelWhole(string language) {
      foreach (GitHubCopy copy in Enum.GetValues<GitHubCopy>()) {
        Assert.Empty(ClippedIn(language, () => StoreConflictWindow.Create(copy).Window));
      }
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void TheStoreCopyNoticeShowsEveryLabelWhole(string language) {
      Assert.Empty(ClippedIn(language, () => QuietMessage.Create(
          Strings.StoreConflictTitle,
          Strings.StoreCopyNoticeText,
          Strings.StoreCopyNoticeOpen,
          Strings.MovedClose)));
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void TheImportMessagesShowTheirWholeText(string language) {
      Func<string>[] texts = [
        () => string.Join(
            Environment.NewLine,
            Strings.StoreImportSettingsNotBrought,
            Strings.StoreImportWordsNotBrought,
            Strings.StoreImportStatisticsNotBrought),
        () => StoreConflictTexts.NotSaved("settings.json"),
        () => StoreConflictTexts.NotWritten([], ["settings.json", "words.json", "stats.json"])!,
        () => Strings.StoreRestartFailed,
      ];
      foreach (Func<string> text in texts) {
        Assert.Empty(ClippedIn(language, () => QuietMessage.Create(
            Strings.StoreConflictTitle, text(), null, Strings.MovedClose)));
      }
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void TheQuestionsShowTheirWholeTextAndButtons(string language) {
      Func<MessageBox>[] questions = [
        () => QuietMessage.Create(
            Strings.DuplicateTitle,
            Strings.DuplicateOlder,
            Strings.DuplicateGetNew,
            Strings.LocationNotNow),
        () => QuietMessage.Create(
            Strings.DuplicateTitle,
            Strings.DuplicateOffer,
            Strings.DuplicateRemove,
            Strings.LocationNotNow),
        () => PortableRemovalDialog.Confirm(PortableDataChoice.Beside, owner: null),
        () => PortableRemovalDialog.Confirm(PortableDataChoice.Profile, owner: null),
        () => PortableRemovalDialog.Report(Strings.PortableRemoveDataNotDeleted),
      ];
      foreach (Func<MessageBox> question in questions) {
        Assert.Empty(ClippedIn(language, question));
      }
    }

    // In a test process the very first message box keeps a check box label measured before its
    // text settings were final; the checks start after one box. Whether a running app's first
    // box does the same is a by-hand check (docs/manual-tests/deferred-by-hand.md).
    private static void WarmUp() {
      if (_warm) {
        return;
      }

      _warm = true;
      MessageBox box = QuietMessage.Create("Title", "Text", "Yes", "No");
      box.Loaded += (_, _) => box.Left = -20_000;
      _ = box.ShowDialogAsync(showAsDialog: false);
      Sta.Flush();
      box.TemplateButtonCommand.Execute(Wpf.Ui.Controls.MessageBoxButton.Close);
      Sta.Flush();
    }

    private static List<string> ClippedIn(string language, Func<MessageBox> create) {
      var clipped = new List<string>();
      CultureInfo? before = Strings.Culture;
      Sta.Run(() => {
        Strings.Culture = CultureInfo.GetCultureInfo(language);

        // As the app does at start: its resources, then the brand font on every window.
        Sta.EnsureApplication();
        BrandFonts.Apply();
        WarmUp();
        try {
          MessageBox box = create();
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
          Strings.Culture = before;
        }
      });
      return clipped;
    }
  }
}
