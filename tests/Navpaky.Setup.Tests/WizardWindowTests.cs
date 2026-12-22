using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Navpaky.Core;
using Navpaky.Setup.Install;
using Navpaky.Setup.Wizard;
using Navpaky.Ui;
using Wpf.Ui.Appearance;
using Xunit;

namespace Navpaky.Setup.Tests {
  // Tasks 6.1 and 6.8 of add-install-wizard: the window shows each page with its buttons. With
  // NAVPAKY_RENDER_DIR set, it also renders every page in light and dark, en and uk, for the
  // comparison with prototype v3.1.
  [Collection(nameof(SharedLanguage))]
  public sealed class WizardWindowTests : IDisposable {
    private const string _notRestoredEnglish =
        "The install didn't finish, and Navpaky's files may already be in place. Your "
            + "earlier data isn't fully back in place yet. Don't use Navpaky until it is. "
            + "Close this wizard, restart Windows, quit Navpaky if it starts, and run the "
            + "wizard again.";

    private const string _notRestoredUkrainian =
        "Встановлення не завершено, і файли Navpaky, можливо, вже на місці. Ваші "
            + "попередні дані ще не повністю повернуто. Доки цього не зроблено, не "
            + "користуйтеся Navpaky. Закрийте цей майстер, перезапустіть Windows, вийдіть із "
            + "Navpaky, якщо він запуститься, і знову запустіть майстер.";

    private const string _backupLeftEnglish =
        "The install could not start because data from an earlier attempt still needs "
            + "to be dealt with. This attempt changed nothing. Restart Windows, quit Navpaky "
            + "if it starts, and run the wizard again.";

    private const string _backupLeftUkrainian =
        "Не вдалося почати встановлення, бо ще залишилися дані попередньої спроби. Ця "
            + "спроба нічого не змінила. Перезапустіть Windows, вийдіть із Navpaky, якщо він "
            + "запуститься, і знову запустіть майстер.";

    private readonly string _root = Directory.CreateTempSubdirectory("navpaky-window").FullName;
    private readonly DataFolderPair _data;
    private readonly List<string> _logs = [];
    private readonly List<(int Session, string Path)> _processes = [];
    private SetupOutcome _outcome = SetupOutcome.Succeeded;

    public WizardWindowTests() {
      _data = new DataFolderPair(
          Path.Join(_root, "Roaming", "Navpaky"), Path.Join(_root, "Local", "Navpaky"));
    }

    public void Dispose() {
      Sta.Run(() => Localizer.Instance.Use(CultureInfo.GetCultureInfo("en")));
      Directory.Delete(_root, recursive: true);
      _logs.ForEach(File.Delete);
    }

    // Task 2.1 of fix-v1-followups: the view-model tests change the language from the test
    // thread, and a window these tests closed listens until its dispatcher runs Unloaded.
    [Fact]
    public void ALanguageChangeFromAnotherThreadReachesTheWindowOnItsOwnThread() {
      WizardWindow? window = null;
      string? before = null;
      string? after = null;
      Sta.Run(() => {
        window = Open(kept: null).Window;

        // The wizard starts in the Windows language.
        Localizer.Instance.Use(CultureInfo.GetCultureInfo("en"));
        before = window.StepText.Text;
      });
      try {
        Exception? failure = Record.Exception(
            () => Localizer.Instance.Use(CultureInfo.GetCultureInfo("uk")));
        Sta.Run(() => {
          Sta.Flush();
          after = window!.StepText.Text;
        });

        Assert.Null(failure);
        Assert.Equal("Крок 1 з 6", after);
        Assert.NotEqual(before, after);
      } finally {
        Sta.Run(() => window!.Close());
      }
    }

    [Fact]
    public void PickingALanguageInTheListSwitchesTheWindowAtOnce() {
      Sta.Run(() => {
        (WizardWindow window, WizardViewModel model) = Open(kept: null);
        try {
          Assert.Equal(model.Language, window.Languages.SelectedValue);

          window.Languages.SelectedValue = UiLanguage.Ukrainian;
          Sta.Flush();

          Assert.Equal(UiLanguage.Ukrainian, model.Language);
          Assert.Equal("Крок 1 з 6", window.StepText.Text);
        } finally {
          window.Close();
        }
      });
    }

    [Fact]
    public void EachPageShowsItsOwnButtons() {
      Sta.Run(() => {
        (WizardWindow window, WizardViewModel model) = Open(kept: null);
        try {
          Assert.Equal(["Next"], Buttons(window));
          Walk(model, WizardPage.Licence);
          Assert.Equal(["Back", "Next"], Buttons(window));
          Assert.False(window.Next.IsEnabled);
          Walk(model, WizardPage.Options);
          Assert.Equal(["Back", "Install"], Buttons(window));
          Walk(model, WizardPage.Done);
          Assert.Equal(["Finish"], Buttons(window));
        } finally {
          window.Close();
        }
      });
    }

    [Fact]
    public void AFailedInstallShowsRetryAndClose() {
      _outcome = SetupOutcome.Failed;
      Sta.Run(() => {
        (WizardWindow window, WizardViewModel model) = Open(kept: null);
        try {
          Walk(model, WizardPage.Installing);

          Assert.Equal(["Retry", "CloseWizard"], Buttons(window));
          Assert.Equal(Visibility.Visible, window.LogText.Visibility);
          Assert.Equal(Visibility.Collapsed, window.RestartText.Visibility);
        } finally {
          window.Close();
        }
      });
    }

    // Design D2 of fix-failed-install-restart: the stopped copy has no app to start here.
    [Fact]
    public void AFailedInstallThatStoppedNavpakySaysItIsNotBack() {
      _outcome = SetupOutcome.Failed;
      Sta.Run(() => {
        (WizardWindow window, WizardViewModel model) = Open(kept: null);
        _processes.Add((1, Path.Join(model.Folder.Folder, "current", "Navpaky.App.exe")));
        try {
          Walk(model, WizardPage.Installing);

          Assert.Equal(Visibility.Visible, window.RestartText.Visibility);
          Assert.Equal(Localizer.Instance["InstallNotRestarted"], window.RestartText.Text);
        } finally {
          window.Close();
        }
      });
    }

    // Only the first text says that Navpaky is running; the first two say that nothing was
    // changed, and the third must not.
    [Theory]
    [InlineData(
        SetupOutcome.StillRunning,
        UiLanguage.English,
        "Navpaky is still running and could not be closed. Nothing was changed.")]
    [InlineData(
        SetupOutcome.StillRunning,
        UiLanguage.Ukrainian,
        "Navpaky досі працює, і його не вдалося закрити. Нічого не змінено.")]
    [InlineData(
        SetupOutcome.NotStarted,
        UiLanguage.English,
        "The install could not start. Nothing was changed.")]
    [InlineData(
        SetupOutcome.NotStarted,
        UiLanguage.Ukrainian,
        "Не вдалося почати встановлення. Нічого не змінено.")]
    [InlineData(
        SetupOutcome.NotRegistered,
        UiLanguage.English,
        "Navpaky's files were installed, but the install didn't finish. Try again.")]
    [InlineData(
        SetupOutcome.NotRegistered,
        UiLanguage.Ukrainian,
        "Файли Navpaky встановлено, але встановлення не завершено. Спробуйте ще раз.")]
    public void AnInstallThatDidNotFinishSaysWhyAndOffersRetry(
        object outcome, UiLanguage language, string expected) {
      _outcome = (SetupOutcome)outcome;
      Sta.Run(() => {
        (WizardWindow window, WizardViewModel model) = Open(kept: null);
        try {
          model.Language = language;
          Walk(model, WizardPage.Installing);

          Assert.Equal(expected, window.FailureText.Text);
          Assert.Equal(Visibility.Visible, window.FailureText.Visibility);
          Assert.Equal(["Retry", "CloseWizard"], Buttons(window));
        } finally {
          window.Close();
        }
      });
    }

    // Neither may say that a setup is running. The first must not say that nothing changed, and
    // the second not that nothing was installed: an earlier attempt may have installed the files.
    [Theory]
    [InlineData(
        SetupOutcome.DataNotRestored,
        UiLanguage.English,
        _notRestoredEnglish)]
    [InlineData(
        SetupOutcome.DataNotRestored,
        UiLanguage.Ukrainian,
        _notRestoredUkrainian)]
    [InlineData(
        SetupOutcome.BackupLeft,
        UiLanguage.English,
        _backupLeftEnglish)]
    [InlineData(
        SetupOutcome.BackupLeft,
        UiLanguage.Ukrainian,
        _backupLeftUkrainian)]
    public void KeptDataLeftBehindIsExplainedWithoutRetry(
        object outcome, UiLanguage language, string expected) {
      _outcome = (SetupOutcome)outcome;
      Sta.Run(() => {
        (WizardWindow window, WizardViewModel model) = Open(kept: null);
        try {
          model.Language = language;
          Walk(model, WizardPage.Installing);

          Assert.Equal(expected, window.FailureText.Text);
          Assert.Equal(["CloseWizard"], Buttons(window));
        } finally {
          window.Close();
        }
      });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PreviousSettingsPresetTheShownOptions(bool cancelledStartFresh) {
      var kept = new KeptItems(new Settings { DesktopShortcut = true }, null, false);
      Sta.Run(() => {
        (WizardWindow window, WizardViewModel model) = Open(kept);
        try {
          Walk(model, WizardPage.WelcomeBack);
          if (cancelledStartFresh) {
            model.StartsFresh = true;
            model.Next().GetAwaiter().GetResult();
            Sta.Flush();
            model.CancelFresh();
            Sta.Flush();
          }

          Walk(model, WizardPage.Options);

          Assert.Equal((false, true), (model.LaunchAtSignIn, model.DesktopShortcut));
        } finally {
          window.Close();
        }
      });
    }

    // Every text is whole in every interface language (spec: Whole texts in every language).
    [Fact]
    public void EveryPageShowsWholeTexts() {
      var kept = new KeptItems(
          new Settings { Hotkey = Hotkey.DoubleCtrl, DesktopShortcut = true }, 42, true);
      List<string> clipped = [];
      Sta.Run(() => {
        BrandFonts.Apply();
        (WizardWindow window, WizardViewModel model) = Open(kept);
        try {
          foreach (WizardPage page in model.Pages.Where(p => p != WizardPage.Installing)) {
            Walk(model, page);
            clipped.AddRange(Clipped(window, model, $"{page}"));
            if (page == WizardPage.WelcomeBack) {
              model.StartsFresh = true;
              model.Next().GetAwaiter().GetResult();
              clipped.AddRange(Clipped(window, model, "confirm fresh"));
              model.CancelFresh();
            } else if (page == WizardPage.Folder) {
              model.ForAllUsers = true;
              clipped.AddRange(Clipped(window, model, "all users"));
              model.ForAllUsers = false;
            }
          }
        } finally {
          window.Close();
        }
      });

      Assert.True(clipped.Count == 0, string.Join(Environment.NewLine, clipped));
    }

    [Fact]
    public void AnExistingInstallShowsWholeTexts() {
      string existing = Path.Join(_root, "navpaky-app");
      var probe = new FakeFolders { Free = 40_000_000_000 };
      probe.Install(existing);
      for (int extra = 1; extra <= 12; extra++) {
        probe.Add(Path.Join(existing, $"extra-{extra:D2}.txt"));
      }

      List<string> clipped = [];
      Sta.Run(() => {
        BrandFonts.Apply();
        (WizardWindow window, WizardViewModel model) = Open(kept: null, probe, existing);
        try {
          Walk(model, WizardPage.Folder);
          clipped.AddRange(Clipped(window, model, "existing"));
        } finally {
          window.Close();
        }
      });

      Assert.True(clipped.Count == 0, string.Join(Environment.NewLine, clipped));
    }

    [Fact]
    public void AFailedInstallShowsWholeTexts() {
      List<string> clipped = [];
      Sta.Run(() => {
        BrandFonts.Apply();
        foreach (SetupOutcome outcome in Enum.GetValues<SetupOutcome>()
            .Where(outcome => outcome != SetupOutcome.Succeeded)) {
          _outcome = outcome;
          (WizardWindow window, WizardViewModel model) = Open(kept: null);
          try {
            Walk(model, WizardPage.Installing);
            clipped.AddRange(Clipped(window, model, $"{outcome}"));
          } finally {
            window.Close();
          }
        }
      });

      Assert.True(clipped.Count == 0, string.Join(Environment.NewLine, clipped));
    }

    [Fact]
    public void RendersEveryPage() {
      string? folder = Environment.GetEnvironmentVariable("NAVPAKY_RENDER_DIR");
      Assert.SkipWhen(folder is null, "Set NAVPAKY_RENDER_DIR to render the pages.");
      Directory.CreateDirectory(folder);
      var kept = new KeptItems(
          new Settings { Hotkey = Hotkey.DoubleCtrl, DesktopShortcut = true }, 42, true);
      Sta.Run(() => {
        ApplicationTheme[] themes = [ApplicationTheme.Light, ApplicationTheme.Dark];
        foreach (ApplicationTheme theme in themes) {
          foreach (UiLanguage language in UiCulture.Languages.Select(item => item.Choice)) {
            RenderAll(folder, theme, language, kept);
          }
        }
      });
    }

    // Task 2.2 of warn-reinstall-extra-files: the list stays bounded.
    [Fact]
    public void TheFolderPageListsEightExtrasAndCountsTheRest() {
      string existing = Path.Join(_root, "navpaky-app");
      var probe = new FakeFolders { Free = 40_000_000_000 };
      probe.Install(existing);
      for (int extra = 1; extra <= 12; extra++) {
        probe.Add(Path.Join(existing, $"extra-{extra:D2}.txt"));
      }

      Sta.Run(() => {
        (WizardWindow window, WizardViewModel model) = Open(kept: null, probe, existing);
        try {
          model.Language = UiLanguage.English;
          Walk(model, WizardPage.Folder);
          Sta.Flush();

          Assert.Equal(Visibility.Visible, window.FolderExtras.Visibility);
          Assert.Equal(
              [.. Enumerable.Range(1, 8).Select(extra => $"extra-{extra:D2}.txt"), "and 4 more"],
              window.FolderExtrasList.Children.OfType<TextBlock>().Select(line => line.Text));
          Assert.False(window.Next.IsEnabled);

          window.FolderExtrasConfirm.IsChecked = true;
          Sta.Flush();

          Assert.True(window.Next.IsEnabled);
        } finally {
          window.Close();
        }
      });
    }

    // Task 4.3 of add-machine-wide-install.
    [Fact]
    public void TheAdministratorWarningShowsOnlyForAllUsers() {
      Sta.Run(() => {
        (WizardWindow window, WizardViewModel model) = Open(kept: null);
        try {
          Walk(model, WizardPage.Folder);
          Sta.Flush();

          Assert.Equal(Visibility.Collapsed, window.FolderAllUsers.Visibility);
          Assert.Equal(Visibility.Visible, window.FolderHint.Visibility);
          Assert.True(window.Browse.IsEnabled);

          window.ModeAllUsers.IsChecked = true;
          Sta.Flush();

          Assert.True(model.ForAllUsers);
          Assert.Equal(Visibility.Visible, window.FolderAllUsers.Visibility);
          Assert.Equal(Visibility.Collapsed, window.FolderHint.Visibility);
          Assert.Equal(Visibility.Collapsed, window.FolderModeLocked.Visibility);
          Assert.False(window.Browse.IsEnabled);
        } finally {
          window.Close();
        }
      });
    }

    [Theory]
    [InlineData(
        false,
        UiLanguage.English,
        "For all users: it turns on at each user's first sign-in, and each user can turn it off.")]
    [InlineData(
        true,
        UiLanguage.English,
        "Only for your account. It doesn't change the setup for other users.")]
    [InlineData(
        true,
        UiLanguage.Ukrainian,
        "Лише для вашого облікового запису. Для інших користувачів нічого не зміниться.")]
    public void TheSignInHintSaysWhoTheChoiceIsFor(
        bool registered, UiLanguage language, string expected) {
      Sta.Run(() => {
        (WizardWindow window, WizardViewModel model) =
            Open(kept: null, allUsersRegistered: registered);
        try {
          model.Language = language;
          model.ForAllUsers = true;
          Walk(model, WizardPage.Options);

          Assert.Equal(expected, window.SignInRow.Hint);
        } finally {
          window.Close();
        }
      });
    }

    [Theory]
    [InlineData(UiLanguage.English, "To update, download and run the new wizard")]
    [InlineData(UiLanguage.Ukrainian, "Щоб оновити, завантажте й запустіть новий майстер")]
    public void TheAdministratorWarningSaysHowUpdatesWork(UiLanguage language, string expected) {
      Sta.Run(() => {
        (WizardWindow window, WizardViewModel model) = Open(kept: null);
        try {
          model.Language = language;
          Sta.Flush();

          Assert.Contains(expected, window.FolderAllUsers.Text, StringComparison.Ordinal);
        } finally {
          window.Close();
        }
      });
    }

    [Fact]
    public void AnExistingInstallDisablesTheModeAndSaysWhy() {
      string existing = Path.Join(_root, "navpaky-app");
      var probe = new FakeFolders { Free = 40_000_000_000 };
      probe.Install(existing);

      Sta.Run(() => {
        (WizardWindow window, WizardViewModel model) = Open(kept: null, probe, existing);
        try {
          model.Language = UiLanguage.English;
          Walk(model, WizardPage.Folder);
          Sta.Flush();

          Assert.False(window.FolderModes.IsEnabled);
          Assert.Equal(Visibility.Visible, window.FolderModeLocked.Visibility);
          Assert.StartsWith(
              "Navpaky is already installed for your account", window.FolderModeLocked.Text);
        } finally {
          window.Close();
        }
      });
    }

    [Fact]
    public void AFolderWithoutExtrasShowsNoWarning() {
      Sta.Run(() => {
        (WizardWindow window, WizardViewModel model) = Open(kept: null);
        try {
          Walk(model, WizardPage.Folder);
          Sta.Flush();

          Assert.Equal(Visibility.Collapsed, window.FolderExtras.Visibility);
          Assert.True(window.Next.IsEnabled);
        } finally {
          window.Close();
        }
      });
    }

    private static void Walk(WizardViewModel model, WizardPage page) {
      while (model.Page != page && (model.CanGoNext || model.Page == WizardPage.Licence)) {
        model.LicenceAccepted |= model.Page == WizardPage.Licence;
        model.Next().GetAwaiter().GetResult();
        Sta.Flush();
      }

      Assert.Equal(page, model.Page);
    }

    private static List<string> Clipped(
        WizardWindow window, WizardViewModel model, string state) {
      List<string> clipped = [];
      foreach (InterfaceLanguage language in UiCulture.Languages) {
        model.Language = language.Choice;
        Sta.Flush();
        clipped.AddRange(TextFit.Clipped(window)
            .Select(text => $"{language.Culture.Name}, {state}: {text}"));
        Sta.Flush();
      }

      return clipped;
    }

    private static string[] Buttons(WizardWindow window) {
      Sta.Flush();
      FrameworkElement[] buttons = [
          window.Back, window.Next, window.Install, window.Finish, window.Retry,
          window.CloseWizard];
      return [.. buttons.Where(b => b.Visibility == Visibility.Visible).Select(b => b.Name)];
    }

    // The window's watcher puts the Windows theme back meanwhile, so the theme comes last.
    private static void Save(Window window, ApplicationTheme theme, string path) {
      Sta.Wait(TimeSpan.FromMilliseconds(600));
      ApplicationThemeManager.Apply(theme, updateAccent: false);
      BrandTheme.Apply(theme);
      Sta.Flush();
      var root = (FrameworkElement)window.Content;
      var bitmap = new RenderTargetBitmap(
          (int)root.ActualWidth, (int)root.ActualHeight, 96, 96, PixelFormats.Pbgra32);
      bitmap.Render(root);
      var png = new PngBitmapEncoder();
      png.Frames.Add(BitmapFrame.Create(bitmap));
      using FileStream file = File.Create(path);
      png.Save(file);
    }

    private void RenderAll(
        string folder, ApplicationTheme theme, UiLanguage language, KeptItems kept) {
      string name = $"{theme}-{language}".ToLowerInvariant();
      (WizardWindow window, WizardViewModel model) = Open(kept);
      try {
        model.Language = language;
        foreach (WizardPage page in model.Pages.Where(p => p != WizardPage.Installing)) {
          Walk(model, page);
          Save(window, theme, Path.Join(folder, $"{name}-{(int)page}-{page}.png"));
          if (page == WizardPage.WelcomeBack) {
            model.StartsFresh = true;
            model.Next().GetAwaiter().GetResult();
            Save(window, theme, Path.Join(folder, $"{name}-{(int)page}-{page}-confirm.png"));
            model.CancelFresh();
          }
        }
      } finally {
        window.Close();
      }

      _outcome = SetupOutcome.Failed;
      (window, model) = Open(kept: null);
      try {
        model.Language = language;
        Walk(model, WizardPage.Installing);
        Save(window, theme, Path.Join(folder, $"{name}-5-Installing-failed.png"));
      } finally {
        window.Close();
        _outcome = SetupOutcome.Succeeded;
      }
    }

    private (WizardWindow Window, WizardViewModel Model) Open(
        KeptItems? kept,
        FakeFolders? probe = null,
        string? existing = null,
        bool allUsersRegistered = false) {
      var folders = new WizardFolders(
          existing is null ? null : new ExistingInstall(existing, ForAllUsers: false),
          Path.Join(_root, "Programs", "Navpaky"),
          _data,
          230_000_000,
          probe ?? new FakeFolders { Free = 40_000_000_000 },
          Path.Join(_root, "Program Files", "Navpaky"),
          allUsersRegistered);
      var model = new WizardViewModel(
          kept,
          folders,
          (_, _, log, _) => {
            // As a setup that ran: it stopped Navpaky and leaves its log; Dispose deletes it.
            _processes.Clear();
            File.WriteAllText(log, string.Empty);
            _logs.Add(log);
            return Task.FromResult(_outcome);
          },
          _ => { },
          new StartMenuShortcut(Path.Join(_root, "Navpaky.lnk")),
          new RunningCopy { Processes = () => _processes, Session = 1 });
      var window = new WizardWindow(model) {
        WindowStartupLocation = WindowStartupLocation.Manual,
        Left = -20_000,
        ShowActivated = false,
      };
      window.Show();
      Sta.Flush();
      return (window, model);
    }
  }
}
