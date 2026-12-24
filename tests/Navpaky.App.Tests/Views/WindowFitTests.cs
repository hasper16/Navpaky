using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Navpaky.App.Onboarding;
using Navpaky.App.Telemetry;
using Navpaky.App.Tests.Telemetry;
using Navpaky.App.Tray;
using Navpaky.App.ViewModels;
using Navpaky.App.Views;
using Navpaky.Core;
using Navpaky.Core.Languages;
using Navpaky.Core.Statistics;
using Navpaky.Core.Tests;
using Navpaky.Core.Words;
using Navpaky.Setup.Tests;
using Navpaky.Ui;
using Navpaky.Win32.Hotkeys;
using Wpf.Ui.Controls;
using Xunit;

namespace Navpaky.App.Tests.Views {
  // Every text of every window is whole in every interface language (spec: Whole texts in every
  // language). The language changes while the window is open, as the user changes it.
  [Collection(nameof(Sta))]
  public sealed class WindowFitTests {
    private static readonly DateOnly _today = new(2026, 11, 22);

    // Every section is on the one scrolling page.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SettingsShowWholeTexts(bool everyServer) {
      AssertWhole(Clipped((hub, check) => {
        using var settings = new SettingsViewModel(
            hub,
            new PortableSettingsOptions(
                CanConfigureUpdates: true,
                Navpaky.App.Updates.PortableDataChoice.Profile,
                () => { }));
        using var hotkey = new HotkeyViewModel(hub, _ => HotkeyConflict.None);
        using var apps = new ExcludedAppsViewModel(hub, key => key);
        var words = new WordsViewModel(_ => { }, () => TimeSpan.Zero);
        ProtectedWord[] many = [.. Enumerable.Range(0, 1101).Select(
            i => new ProtectedWord($"zorbit{i}", WordSource.User, DateTimeOffset.UnixEpoch))];
        words.Show(new WordListsDocument(many, []));
        var transfer = new WordTransferViewModel(
            () => WordListsDocument.Empty, _ => { }, () => true, new ManualClock()) {
          IsAvailable = false,
        };
        transfer.CheckAvailable();
        var signUp = new SignUpViewModel(_ => Task.FromResult(true));
        SettingsSection[] sections = [
            new(
                "PageGeneral",
                SymbolRegular.Settings24,
                new GeneralPage(settings, _ => { }, dark: false)),
            new("PageCorrection", SymbolRegular.Book24, new CorrectionPage(settings)),
            new("PageHotkey", SymbolRegular.Keyboard24, new HotkeyPage(hotkey)),
            new(
                "PageAppsAndWords",
                SymbolRegular.AppsList24,
                new AppsAndWordsPage(apps, words, transfer)),
            new(
                "PageDiagnostics",
                SymbolRegular.ShieldCheckmark24,
                new DiagnosticsPage(
                    settings,
                    signUp,
                    everyServer ? InventedServers.Every : new TelemetryEndpoints(),
                    () => [],
                    () => { },
                    () => { })),
            new("PageAbout", SymbolRegular.Info24, new AboutPage()),
        ];
        var window = new SettingsWindow(sections);
        Show(window, () => check(window, everyServer ? "settings-servers" : "settings"));
      }));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WelcomeShowsWholeTextsOnEveryStep(bool offersReports) {
      AssertWhole(Clipped(
          (hub, check) => {
            using var model = new WelcomeViewModel(
                hub, [new LayoutId(0x00000409)], offersReports: offersReports);
            using var hotkey = new HotkeyViewModel(hub, _ => HotkeyConflict.None);
            var window = new WelcomeWindow(model, hotkey, chords: null, () => { });
            Show(window, () => {
              for (int step = 0; step <= WelcomeViewModel.LastStep; step++) {
                model.NoteTryItCorrection();
                check(window, offersReports ? $"step {step}-servers" : $"step {step}");
                model.Next();
              }
            });
          },
          new Settings(InstallQuestionsAnswered: false)));
    }

    // The longest line under the language's name comes from each state of the tray.
    [Theory]
    [InlineData("on")]
    [InlineData("off")]
    [InlineData("paused")]
    [InlineData("until restart")]
    [InlineData("self-paused")]
    [InlineData("paused for a day")]
    [InlineData("word left alone")]
    [InlineData("list full")]
    [InlineData("low screen")]
    public void QuickPanelShowsWholeTexts(string state) {
      AssertWhole(Clipped((hub, check) => {
        var clock = new ManualClock();
        var tray = new TrayViewModel(hub, clock, () => { }) {
          Layout = new LayoutId(0x422),
          CurrentApp = new CurrentApp(new AppId(@"C:\Apps\Zorbit.exe"), "Zorbit"),
        };
        DayStats day = DayStats.Empty(_today);
        for (int i = 0; i < 188; i++) {
          day = day.Add(StatCounter.AutoCorrections);
        }

        var model = new QuickPanelViewModel(
            hub, tray, () => new StatsDocument([day]), () => _today) {
          Layouts = LayoutChoice.Of(
              [new LayoutId(0x409), new LayoutId(0x20409), new LayoutId(0x422)],
              layout => layout.Value == 0x409 ? "US" : "United States-International"),
        };
        var panel = new QuickPanel(model, new QuickPanelActions(
            () => { }, _ => { }, () => { }, _ => { }, () => { }, () => { }, () => { }, () => { },
            () => { }));
        hub.Changed += _ => model.Refresh();
        switch (state) {
          case "off":
            tray.ToggleAutoCorrection();
            break;
          case "paused":
            tray.Pause(PausePreset.ThreeHours);
            break;
          case "until restart":
            tray.Pause(PausePreset.UntilRestart);
            break;
          case "self-paused":
            tray.SelfPausedUntil = clock.GetUtcNow() + TimeSpan.FromMinutes(5);
            break;
          case "paused for a day":
            tray.Pause(PausePreset.OneDay);
            break;
          case "word left alone":
            model.ShowLeftWord("zorbitplumvexquandrel");
            break;
          case "list full":
            model.ShowLeftWord(null);
            break;
          case "low screen":
            panel.ShowIn(new Rect(-20_000, 0, 1024, 560), new Point(-20_000, 560));
            break;
          default:
            break;
        }

        Show(panel, () => check(panel, state));
      }));
    }

    [Fact]
    public void StatisticsShowsWholeTexts() {
      AssertWhole(Clipped((_, check) => {
        var window = new StatisticsWindow(
            new StatisticsViewModel(() => StatsDocument.Empty, () => _today));
        Show(window, () => check(window, "statistics"));
      }));
    }

    [Fact]
    public void ExportShowsWholeTexts() {
      AssertWhole(Clipped((_, check) => {
        var window = new ExportWindow(new ExportViewModel(_ => string.Empty, _ => { }));
        Show(window, () => check(window, "export"));
      }));
    }

    [Fact]
    public void ThePortableLocationChoiceShowsWholeTexts() {
      AssertWhole(Clipped((_, check) => {
        var window = new PortableLocationWindow();
        Show(window, () => check(window, "location"));
      }));
    }

    // The whole list: Assert.Empty shows only its start.
    private static void AssertWhole(List<string> clipped) {
      Assert.True(clipped.Count == 0, string.Join(Environment.NewLine, clipped));
    }

    private static void Show(Window window, Action check) {
      window.WindowStartupLocation = WindowStartupLocation.Manual;
      window.Left = -20_000;
      window.ShowActivated = false;
      window.ShowInTaskbar = false;
      window.Show();
      try {
        check();
      } finally {
        window.Close();
      }
    }

    // The app's own order: the language changes first, then the view-models rebuild their texts.
    private static List<string> Clipped(
        Action<SettingsHub, Action<Window, string>> open, Settings? settings = null) {
      List<string> clipped = [];
      Sta.Run(() => {
        CultureInfo before = Localizer.Instance.Culture;
        CultureInfo? strings = Strings.Culture;
        try {
          Sta.EnsureApplication();
          BrandFonts.Apply();
          using var hub = new SettingsHub(settings ?? new Settings(), _ => { }, new ManualClock());
          hub.Changed += changed => Use(UiCulture.For(changed.UiLanguage, before));
          Use(CultureInfo.GetCultureInfo("en"));
          open(hub, (window, state) => {
            foreach (InterfaceLanguage language in UiCulture.Languages) {
              hub.Update(current => current with { UiLanguage = language.Choice });
              Sta.Flush();
              Render(window, $"{language.Culture.Name}-{state}");
              clipped.AddRange(TextFit.Clipped(window)
                  .Select(text => $"{language.Culture.Name}, {state}: {text}"));
              Sta.Flush();
            }
          });
        } finally {
          Localizer.Instance.Use(before);
          Strings.Culture = strings;
        }
      });
      return clipped;
    }

    // With NAVPAKY_RENDER_DIR set, a picture of every window for a look by hand.
    private static void Render(Window window, string name) {
      string? folder = Environment.GetEnvironmentVariable("NAVPAKY_RENDER_DIR");
      if (folder is null) {
        return;
      }

      // A page that scrolls is drawn whole, not only what the window shows of it.
      var root = window is SettingsWindow settings
          ? settings.PageStack
          : (FrameworkElement)window.Content;
      var drawing = new DrawingVisual();
      using (DrawingContext context = drawing.RenderOpen()) {
        var area = new Rect(0, 0, root.ActualWidth, root.ActualHeight);
        context.DrawRectangle(Brushes.White, null, area);
        context.DrawRectangle(new VisualBrush(root), null, area);
      }

      var bitmap = new RenderTargetBitmap(
          (int)root.ActualWidth, (int)root.ActualHeight, 96, 96, PixelFormats.Pbgra32);
      bitmap.Render(drawing);
      var png = new PngBitmapEncoder();
      png.Frames.Add(BitmapFrame.Create(bitmap));
      Directory.CreateDirectory(folder);
      using FileStream file = File.Create(Path.Join(folder, $"{name}.png"));
      png.Save(file);
    }

    private static void Use(CultureInfo culture) {
      Strings.Culture = culture;
      Localizer.Instance.Use(culture);
    }
  }
}
