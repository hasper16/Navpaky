using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using H.NotifyIcon;
using Navpaky.App.Feedback;
using Navpaky.App.Localization;
using Navpaky.App.Onboarding;
using Navpaky.App.Store;
using Navpaky.App.Telemetry;
using Navpaky.App.Tray;
using Navpaky.App.Updates;
using Navpaky.App.ViewModels;
using Navpaky.App.Views;
using Navpaky.Core;
using Navpaky.Core.Diagnostics;
using Navpaky.Core.Statistics;
using Navpaky.Core.Words;
using Navpaky.Ui;
using Navpaky.Win32;
using Navpaky.Win32.Diagnostics;
using Navpaky.Win32.Focus;
using Navpaky.Win32.Hotkeys;
using Navpaky.Win32.Layouts;
using Navpaky.Win32.Store;
using Velopack.Locators;
#if DEBUG
using Navpaky.Win32.Updates;
#endif
using Wpf.Ui.Appearance;
using SymbolRegular = Wpf.Ui.Controls.SymbolRegular;

namespace Navpaky.App {
  [SuppressMessage(
      "Design",
      "CA1001:Types that own disposable fields should be disposable",
      Justification = "WPF ends the Application through OnExit, which disposes the fields.")]
  internal sealed partial class App {
    private const string _restartedAfterFreeze = SecondLaunch.RestartedAfterFreeze;
    private const string _installedApps = "ms-settings:appsfeatures";
#if DEBUG
    private const string _checkFreeze = "--check-freeze";
    private const string _checkSelfPause = "--check-self-pause";
    private const string _checkAutoResume = "--check-auto-resume";
    private const string _checkQuit = "--check-quit";
    private const string _checkSettings = "--check-settings";
    private const string _updateFeed = "--update-feed";
    private const string _updatePin = "--update-pin";
    private const string _updateKey = "--update-key";
#endif

    // The tray says how many minutes of a Pause remain and notices its end.
    private static readonly TimeSpan _trayRefreshPeriod = TimeSpan.FromSeconds(20);

    // Design D2 of add-statistics-and-diagnostics: counters reach the disk every 60 s.
    private static readonly TimeSpan _statsFlushPeriod = TimeSpan.FromSeconds(60);

    // How long a restarted Navpaky waits for the frozen one to exit before it starts anyway.
    private static readonly TimeSpan _oldProcessExitWait = TimeSpan.FromSeconds(10);

    // Read before Navpaky sets its own interface language: .NET starts it from the Windows
    // display language (GetUserDefaultUILanguage), which the "system" choice follows.
    private static readonly CultureInfo _windowsLanguage = CultureInfo.CurrentUICulture;

    private readonly SignInLaunch _signIn = new();

    private readonly PackagedSignInLaunch? _packagedSignIn =
        Program.Mode.IsStore ? StoreSignIn.ForThisPackage() : null;

    private readonly SignInChoice _signInChoice = SignInChoice.ForThisInstall();
    private readonly InstallEntryStartup _installs = ThisPc.InstallEntryStartup();

    private DataFolders _data = null!;
    private string _localFolder = null!;
    private string _analysisFolder = null!;
    private WordListsStore _wordsStore = null!;
    private SettingsStore _settingsStore = null!;
    private RestartStateStore _restartStore = null!;
    private StatsStore _statsStore = null!;
    private WordListsSaver? _wordsSaver;
    private bool _isPortable;
    private PortableDataChoice? _portableChoice;
    private bool _portableCanUpdate = true;
    private bool _confirmingRemoval;
    private bool _removingData;

    // The start-at-sign-in choice last written to or read from Windows; UI thread only.
    private bool _launchAtSignIn;
    private SignInLock _signInLock;
    private PackagedSignInSync? _packagedSignInSync;
    private SettingsViewModel? _settingsModel;

    // The desktop-shortcut choice last applied; UI thread only.
    private bool? _desktopShortcut;

    private SingleInstanceGuard? _guard;
    private SettingsHub? _hub;
    private TrayViewModel? _tray;
    private TrayIconView? _trayView;
    private ThemeFollower? _themeFollower;

    // The open quick panel's model, to show a Layout switched from it; UI thread only.
    private QuickPanelViewModel? _quickPanelModel;

    // The last app window the user worked in, never the taskbar; written on the UI thread only.
    private nint _typedInWindow;
    private ForegroundApps? _foregroundApps;
    private DispatcherTimer? _trayTimer;
    private DispatcherTimer? _statsTimer;
    private WordsViewModel? _words;
    private WordTransferViewModel? _wordTransfer;
    private SettingsWindow? _settingsWindow;
    private StatisticsWindow? _statisticsWindow;

    // Written on the UI thread only; the worker reads it when a Switch happens.
    private volatile WelcomeWindow? _welcomeWindow;
    private WelcomeViewModel? _welcome;
    private ExportWindow? _exportWindow;
    private CursorIndicator? _indicator;
    private SwitchSoundPlayer? _sounds;
#if DEBUG
    private bool _checkingTray;
    private bool _autoResume;
    private bool _autoQuit;
#endif
    private InputWorker? _worker;
    private FreezeGuard? _freezeGuard;
    private QueuedIncidentLog? _incidents;
    private UpdateScheduler? _updates;
    private ExecutableWatch? _executableWatch;
    private CloseForUpdate? _closeForUpdate;
    private DuplicateOffer? _duplicateOffer;
    private StoreConflict? _storeConflict;
    private TakeoverFlow? _takeover;

    // Whether the keyboard hooks were installed at the start; UI thread only.
    private bool _hasHooks;
    private TelemetryHost? _telemetry;
    private ChordRecorder? _chords;

    // The worker's Word counts as of the latest Trigger Key; only the worker thread writes it.
    private volatile StrongBox<WordCounts>? _wordCounts;

    // When typing last kept the audio output awake; only the worker thread writes it.
    private long _lastSoundWake;

    protected override void OnStartup(StartupEventArgs e) {
      base.OnStartup(e);
      bool store = Program.Mode.IsStore;
      bool machine = !store && MachineInstall.IsMachineRoot(Program.InstallRoot());
      int? replaced = TakeoverArgument.ProcessId(e.Args, machine);
      if (replaced is { } personal) {
        OldProcess.WaitForExit(personal, _oldProcessExitWait);
      }

      WaitForFrozenInstance(e.Args);

      // The guard comes first: a second instance must leave without touching settings or the
      // tray.
      _guard = SingleInstanceGuard.TryAcquire(SingleInstanceGuard.NameForCurrentUser());
      if (_guard is null) {
        _ = LeaveToTheOther(
            SecondLaunch.Message(e.Args, replaced is not null, OtherChannelInstalled(store)),
            quietly: replaced is not null);
        return;
      }

      ApplicationThemeManager.ApplySystemTheme();
      BrandTheme.Follow();
      BrandFonts.Apply();
      _themeFollower = new ThemeFollower(Dispatcher, RefreshTray);
      IconText.HideFromScreenReaders();
      EventManager.RegisterClassHandler(
          typeof(Window),
          FrameworkElement.LoadedEvent,
          new RoutedEventHandler((window, _) => Localizer.BindLanguage((Window)window)));
      UseUiLanguage(UiLanguage.System);

      string installRoot = Program.InstallRoot();
      _isPortable = !store
          && ((VelopackLocator.IsCurrentSet && VelopackLocator.Current.IsPortable)
              || PortableMode.IsPortableRoot(installRoot));
      bool showReadOnlyNotice = false;
      bool showChoiceSaveFailed = false;
      if (Program.Mode.StoreFamily is { } family) {
        _data = DataFolders.ForPackage(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), family);
      } else if (_isPortable) {
        bool writable = PortableMode.IsWritable(installRoot);
        PortableStartupResult startup = PortableStartup.Resolve(
            installRoot,
            writable,
            AskPortableLocation,
            () => showReadOnlyNotice = true,
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            () => showChoiceSaveFailed = true);
        if (startup.Folders is not { } folders) {
          if (showChoiceSaveFailed) {
            _ = ShowChoiceSaveFailedAndShutdownAsync();
          } else {
            Shutdown();
          }

          return;
        }

        _data = folders;
        _portableChoice = startup.Choice;
        _portableCanUpdate = startup.CanUpdate;
      } else {
        _data = DataFolders.ForCurrentUser(
            VelopackLocator.IsCurrentSet ? VelopackLocator.Current : null);
      }

      _localFolder = _data.Local;
      _analysisFolder = Path.Join(_localFolder, "analysis");
      _wordsStore = new WordListsStore(_data.Settings);
      _settingsStore = new SettingsStore(_data.Settings);
      _restartStore = new RestartStateStore(_localFolder);
      _statsStore = new StatsStore(_localFolder);
      _wordsSaver = new WordListsSaver(_wordsStore, TimeProvider.System, ReportWordsNotSaved);

      if (!store) {
        _installs.Start();
      }

      _incidents = new QueuedIncidentLog(new IncidentLog(_localFolder), ReportIncidentNotSaved);
      if (Program.Mode.DetectionError is { } code) {
        RecordIncident(new Incident(
            DateTimeOffset.UtcNow, IncidentType.PackageCheckFailed, [(PackageCheckError)code]));
      }

      // Windows holds the truth about starting at sign-in: Task Manager can change it.
      _launchAtSignIn = ReadSignIn();
      Settings loaded = _settingsStore.Load().ForNewSession() with {
        LaunchAtSignIn = _launchAtSignIn,
      };
      _desktopShortcut = loaded.DesktopShortcut;
      _hub = new SettingsHub(
          loaded, _settingsStore.Save, TimeProvider.System, ReportSettingsNotSaved);
      UseUiLanguage(loaded.UiLanguage);
      _indicator = new CursorIndicator();
#if DEBUG
      _indicator.Placed += WriteUiState;
#endif
      _sounds = new SwitchSoundPlayer();
      _tray = new TrayViewModel(_hub, TimeProvider.System, () => _worker?.ResumeSelfPause()) {
        HasUpdateItem = !store,
      };
      var trayIcon = (TaskbarIcon)FindResource("TrayIcon");
      var commands = new TrayCommands(
          OpenSettings,
          OpenStatistics,
          OnUpdatesItem,
          OpenWelcome,
          OpenAbout,
          () => Shutdown(),
          OpenQuickPanel);
      _trayView = new TrayIconView(trayIcon, _tray, commands);
#if DEBUG
      AddDebugMenuItems(_trayView);
#endif
      _trayView.Refresh();

      // Efficiency Mode throttles the process; the keyboard hook must stay fast.
      trayIcon.ForceCreate(enablesEfficiencyMode: false);
      _telemetry = new TelemetryHost(
          _localFolder,
          Dispatcher,
          _hub,
          TelemetryEndpoints.Shipped,
          () => _worker?.Statistics ?? StatsDocument.Empty,
          () => _worker?.InstalledLayouts ?? []);
      _telemetry.Start();
      StartInput(_hub.Current);
      _hub.Changed += OnSettingsChanged;
      LaunchSplash.Show(
          Strings.SplashGreeting,
          (Strings.Culture ?? CultureInfo.CurrentUICulture).TwoLetterISOLanguageName
              .ToUpperInvariant(),
          ApplicationThemeManager.GetAppTheme() == ApplicationTheme.Dark);

      // After the subscription, so the first start's launch at sign-in reaches Windows.
      _hub.Update(settings => WelcomeViewModel.FirstStartDefaults(settings, _isPortable));
      if (!store) {
        _signInChoice.TryRecord(_launchAtSignIn);
      }

      StartTrayFollowers();
      StartUpdates();
      if (!store) {
        StartCloseForUpdate();
        StartLocationChecks();
      }

      // The unelevated Store copy's conflict offer comes before a due Welcome and opens it.
      bool storeConflict = store && !Environment.IsPrivilegedProcess;
      bool welcomeDue = WelcomeViewModel.OpensAtStart(_hub.Current);
      if (welcomeDue && !storeConflict) {
        OpenWelcome();
      }

      if (showReadOnlyNotice) {
        (string title, string text) = PortableNotice.For(_portableCanUpdate);
        _ = ShowQuietly(text, title);
      }

      if (!store) {
        StartTakeover(machine, takesOver: replaced is not null);
        if (!Environment.IsPrivilegedProcess) {
          _ = ShowStoreCopyNoticeAsync();
        }
      } else if (storeConflict) {
        StartStoreConflict(welcomeDue);
      }
#if DEBUG
      if (e.Args.Contains(_checkFreeze)) {
        FreezeTwiceForCheck();
      }

      if (e.Args.Contains(_checkUi)) {
        StartUiCheck();
      }

      if (e.Args.Contains(_checkSettings)) {
        // For tools/Navpaky.DesktopChecks: the settings window open from the start, as after
        // choosing Settings in the tray.
        OpenSettings();
      }

      if (e.Args.Contains(_checkSelfPause)) {
        _checkingTray = true;
        _autoResume = e.Args.Contains(_checkAutoResume);
        _autoQuit = e.Args.Contains(_checkQuit);
        DropHookTwiceForCheck();
      }
#endif
    }

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e) {
      base.OnSessionEnding(e);
      if (_removingData || _hub is null) {
        return;
      }

      // Windows may end the process soon after sign-out starts, so write settings now.
      FlushSettings();
      _wordsSaver?.Flush();
      SaveStatistics();
    }

    protected override void OnExit(ExitEventArgs e) {
      // First, so nothing starts or is shown any more.
      _duplicateOffer?.Dispose();
      _storeConflict?.Dispose();
      _takeover?.Dispose();
      try {
        if (!_removingData) {
          FlushSettings();
          TraceWordCounts();
        }
      } finally {
        _freezeGuard?.Dispose();
        _worker?.Dispose();
        _statsTimer?.Stop();
        if (!_removingData) {
          SaveStatistics();

          // After the worker, so its last change is saved too.
          _wordsSaver?.Flush();
        }

        _wordsSaver?.Dispose();
        _sounds?.Dispose();
        _themeFollower?.Dispose();

        // After the worker and the freeze guard, so their last Incidents are written too.
        _incidents?.Dispose();
        _trayTimer?.Stop();
        _updates?.Dispose();
        _executableWatch?.Dispose();

        // It watches for the all-users close request for the app's whole life, so a using in
        // StartCloseForUpdate would dispose it right after Start().
        _closeForUpdate?.Dispose();
        _foregroundApps?.Dispose();
        if (!_removingData) {
          _telemetry?.Flush();
        }

        _telemetry?.Dispose();
        _trayView?.Dispose();
        _welcome?.Dispose();
        _hub?.Dispose();
        _guard?.Dispose();
        base.OnExit(e);
      }
    }

    // The welcome window's shortcut switch, when Navpaky was installed without the wizard
    // (add-install-wizard). A copy outside a Velopack install has no root launcher to point at.
    private static void ApplyDesktopShortcut(bool wanted) {
      string root = Program.InstallRoot();
      if (!File.Exists(Path.Join(root, "Update.exe"))) {
        return;
      }

      try {
        var shortcut = new UserDesktopShortcut();
        if (wanted) {
          shortcut.Create(root);
        } else {
          shortcut.Remove(root);
        }
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException
          or System.Runtime.InteropServices.COMException) {
        Trace.WriteLine($"Navpaky could not change its desktop shortcut: {e.GetType().Name}");
      }
    }

    // Code reads Strings in this language and XAML follows the Localizer (design D2). The hub's
    // other listeners run after this one, so view-models rebuild their texts in it.
    private static void UseUiLanguage(UiLanguage language) {
      CultureInfo culture = UiCulture.For(language, _windowsLanguage);
#if DEBUG
      // The desktop checks find windows and items by their English text, whatever is chosen;
      // the saved choice stays as it is.
      if (Environment.GetCommandLineArgs().Contains(_checkUi)) {
        culture = CultureInfo.GetCultureInfo("en");
      }
#endif
      Strings.Culture = culture;
      CultureInfo.CurrentUICulture = culture;
      Localizer.Instance.Use(culture);
    }

    private static void BringToFront(Window window) {
      if (window.WindowState == WindowState.Minimized) {
        window.WindowState = WindowState.Normal;
      }

      window.Activate();
    }

    private static T ReadForExport<T>(Func<T> read, T fallback) {
      try {
        return read();
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
        Trace.WriteLine($"Navpaky could not read a log for export: {e.GetType().Name}");
        return fallback;
      }
    }

    private static HotkeyConflict CheckHotkey(Hotkey hotkey) {
      return HotkeyConflicts.Check(hotkey, LayoutSwitchShortcuts.Read(), HotkeyProbe.IsTaken);
    }

    private static void OpenLanguageSettings() {
      OpenWithShell("ms-settings:regionlanguage");
    }

    // Explorer by its full path opens a Settings page or a web page, as a shell link would.
    private static bool OpenWithShell(string target) {
      string explorer = Path.Join(
          Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
      try {
        Process.Start(explorer, target)?.Dispose();
        return true;
      } catch (Win32Exception) {
        Trace.WriteLine("Navpaky could not open a Settings or web page.");
        return false;
      }
    }

    // Runs the setup that came with this copy, or opens the releases page.
    private static void Install(string executable) {
      string source = InstallSource.For(Path.GetDirectoryName(executable)!, File.Exists);
      if (source == InstallSource.ReleasesPage) {
        OpenWithShell(source);
        return;
      }

      try {
        Process.Start(source)?.Dispose();
      } catch (Win32Exception) {
        Trace.WriteLine("Navpaky could not start its setup.");
      }
    }

    private static async Task AskToInstall(
        string executable, string title, string text, string closeText) {
      var question = new Wpf.Ui.Controls.MessageBox {
        Title = title,
        Content = text,
        PrimaryButtonText = Strings.LocationInstall,
        CloseButtonText = closeText,
      };
      Wpf.Ui.Controls.MessageBoxResult answer = await question.ShowDialogAsync();
      if (answer == Wpf.Ui.Controls.MessageBoxResult.Primary) {
        Install(executable);
      }
    }

    // The type only: a message that can't be shown must not stop Navpaky.
    // Only reads; anything it can't read counts as no other copy.
    private static bool OtherChannelInstalled(bool store) {
      try {
        if (store) {
          return StoreConflict.Which(
              ThisPc.PersonalInstall().Find(),
              MachineInstall.ForThisPc().IsUsable(MachineInstall.MachineRoot)) is not null;
        }

        return !PortableMode.IsPortableRoot(Program.InstallRoot())
            && StorePackages.ForCurrentUser() is StorePackageLookup.Found;
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException
          or System.Security.SecurityException) {
        Trace.WriteLine($"Navpaky could not look for the other copy: {e.GetType().Name}");
        return false;
      }
    }

    private static async Task ShowQuietly(string text, string? title = null) {
      try {
        await QuietMessage.ShowAsync(
            QuietMessage.Create(title ?? Product.Name, text, null, Strings.MovedClose));
      } catch (Exception e) {
        Trace.WriteLine($"Navpaky could not show a message: {e.GetType().Name}");
      }
    }

    private static PortableDataChoice? AskPortableLocation() {
      var window = new PortableLocationWindow();
      window.ShowDialog();
      return window.Choice;
    }

    // Shown again when the page can't be opened, so the window stays until an answer counts.
    private static async Task<bool> ExplainOlderAllUsers() {
      while (await QuietMessage.ShowAsync(QuietMessage.Create(
          Strings.DuplicateTitle,
          Strings.DuplicateOlder,
          Strings.DuplicateGetNew,
          Strings.LocationNotNow))) {
        if (OpenWithShell(InstallSource.ReleasesPage)) {
          return true;
        }
      }

      return false;
    }

    private static Task<bool> AskToRemoveDuplicate() {
      return QuietMessage.ShowAsync(QuietMessage.Create(
          Strings.DuplicateTitle,
          Strings.DuplicateOffer,
          Strings.DuplicateRemove,
          Strings.LocationNotNow));
    }

    private static LocationFolders FoldersOf(IVelopackLocator? locator) {
      string localAppData =
          Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
      return new LocationFolders(
          locator?.RootAppDir,
          [Path.GetTempPath(), Path.Join(localAppData, "Temp")],
          KnownFolders.Downloads());
    }

    private static NavpakyUpdateManager CreateUpdateManager() {
#if DEBUG
      // For the by-hand update checks: a local feed folder instead of GitHub Releases, a test
      // release key (a .pub file) instead of the built-in one, and optionally a test publisher
      // (subject, then issuing CA thumbprint); a test CA publishes no revocation list.
      string[] args = Environment.GetCommandLineArgs();
      int feed = Array.IndexOf(args, _updateFeed);
      int pin = Array.IndexOf(args, _updatePin);
      int key = Array.IndexOf(args, _updateKey);
      if (feed >= 0 && feed + 1 < args.Length) {
        var publisher = pin >= 0 && pin + 2 < args.Length
            ? new PublisherPin(args[pin + 1], [args[pin + 2]])
            : PublisherPin.None;
        IReadOnlyList<ReleaseKey> keys = key >= 0 && key + 1 < args.Length
            ? NavpakyPublisher.ReadKeys(File.OpenRead(args[key + 1]))
            : NavpakyPublisher.ReleaseKeys;
        return new NavpakyUpdateManager(
            new NavpakyFileSource(new DirectoryInfo(args[feed + 1])),
            (package, version) => NavpakyPublisher.Verify(
                package, version, keys, publisher, checkRevocation: false));
      }
#endif
      return NavpakyUpdateManager.FromReleases();
    }

    // The type only: the message names a path inside the user profile.
    private static void ReportStatisticsNotSaved(Exception error) {
      Trace.WriteLine($"Navpaky could not save its statistics: {error.GetType().Name}");
    }

    // The type only: the message names a path inside the user profile.
    private static void ReportIncidentNotSaved(Exception error) {
      Trace.WriteLine($"Navpaky could not write its Incident log: {error.GetType().Name}");
    }

    // The type only: the message names a path inside the user profile.
    private static void ReportSettingsNotSaved(Exception error) {
      Trace.WriteLine($"Navpaky could not save its settings: {error.GetType().Name}");
    }

    // The type only: the message names a path inside the user profile.
    private static void ReportWordsNotSaved(Exception error) {
      Trace.WriteLine($"Navpaky could not save its word lists: {error.GetType().Name}");
    }

    // A Navpaky restarted after a freeze waits for the old process to leave, so the old one
    // releases the single-instance claim and its hooks first.
    private static void WaitForFrozenInstance(string[] args) {
      int flag = Array.IndexOf(args, _restartedAfterFreeze);
      if (flag < 0 || flag + 1 >= args.Length
          || !int.TryParse(args[flag + 1], CultureInfo.InvariantCulture, out int processId)) {
        return;
      }

      OldProcess.WaitForExit(processId, _oldProcessExitWait);
    }

    private void StartInput(Settings settings) {
      WordListsDocument? words = _wordsStore.Load();
      _words = new WordsViewModel(
          edit => _worker?.EditWordList(edit),
          () => TimeSpan.FromMilliseconds(InputClock.Now));
      _words.Show(words ?? WordListsDocument.Empty);
      _wordTransfer = new WordTransferViewModel(
          () => _words.Lists,
          lists => _worker?.ImportWordLists(lists),
          () => _wordsSaver?.Flush() ?? false,
          TimeProvider.System) {
        IsAvailable = words is not null,
      };
      _worker = new InputWorker(settings, RecordIncident, TimeProvider.System) {
        InitialWords = words ?? WordListsDocument.Empty,
        InitialStatistics = LoadStatistics(settings),
        AnalysisLogFolder = _analysisFolder,
      };

      // A file Navpaky could not read stays as it is: this session learns but does not save.
      if (words is null) {
        Trace.WriteLine("Navpaky could not read its word lists and will not save them.");
      } else if (_wordsSaver is not null) {
        _worker.WordListsChanged += _wordsSaver.Changed;
      }

      _worker.WordListsChanged += lists => Dispatcher.BeginInvoke(() => {
        if (!_removingData) {
          _words.Show(lists);
        }
      });
      _worker.WordListsMerged += result => Dispatcher.BeginInvoke(async () => {
        if (!_removingData) {
          await _wordTransfer.FinishAsync(result);
        }
      });
      _worker.LastWordOffered += offered => Dispatcher.BeginInvoke(() => {
        if (!_removingData && _tray is not null) {
          _tray.OffersLastWord = offered;
          _quickPanelModel?.Refresh();
        }
      });
      _worker.LastWordAnswered += word => Dispatcher.BeginInvoke(() => {
        if (!_removingData) {
          _quickPanelModel?.ShowLeftWord(word);
        }
      });
      _worker.SelfPauseChanged += until => Dispatcher.BeginInvoke(() => {
        if (!_removingData) {
          ShowSelfPause(until);
        }
      });
      _chords = new ChordRecorder(on => {
        if (_worker is not null) {
          _worker.RecordChords = on;
        }
      });
      _worker.ChordPressed += (modifiers, key) => Dispatcher.BeginInvoke(() => {
        if (!_removingData) {
          _chords.Offer(modifiers, key);
        }
      });
      _worker.Observed += RememberWordCounts;
      _worker.Observed += FollowLayout;
      _worker.Observed += KeepSoundAwake;

      // Where typing went is read when the Switch happens, before focus can move on.
      _worker.WindowLayoutShown += layout => Dispatcher.BeginInvoke(() => {
        if (_removingData || _tray is null) {
          return;
        }

        _tray.Layout = layout;
        RefreshTray();
        _quickPanelModel?.Refresh();
      });
      _worker.Switched += feedback => {
        bool inTryIt = _welcomeWindow?.IsTryItIn(ForegroundApps.CurrentWindow()) == true;
        Dispatcher.BeginInvoke(() => {
          if (!_removingData) {
            RespondToSwitch(feedback, inTryIt);
          }
        });
      };
      try {
        _worker.Start();
      } catch (Win32Exception) {
        // Without hooks Navpaky cannot see typing; it stays in the tray so the user can quit.
        Trace.WriteLine("Navpaky could not install its keyboard hooks.");
        _wordTransfer.IsAvailable = false;
        return;
      }

      _hasHooks = true;
      _freezeGuard = new FreezeGuard(
          _worker,
          settings,
          _restartStore.LoadLastRestart(),
          RecordIncident,
          RestartAfterFreeze,
          TimeProvider.System) {
        ReportStall = () => _telemetry?.ReportEngineStall(_worker.ManagedThreadId),
      };
      _freezeGuard.Start();
    }

    // Spec statistics-and-diagnostics: with statistics off, stored counters are deleted.
    private StatsDocument LoadStatistics(Settings settings) {
      try {
        if (settings.StatisticsEnabled) {
          return _statsStore.Load();
        }

        _statsStore.Delete();
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
        ReportStatisticsNotSaved(e);
      }

      return StatsDocument.Empty;
    }

    // UI thread only, so a save never races the deletion that turning statistics off asks for.
    private bool SaveStatistics() {
      if (_worker is null || _hub is null) {
        return true;
      }

      try {
        if (_hub.Current.StatisticsEnabled) {
          _statsStore.Save(_worker.Statistics);
        } else {
          _statsStore.Delete();
        }

        return true;
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
        ReportStatisticsNotSaved(e);
        return false;
      }
    }

    // Runs on the worker thread after each input event.
    // Runs on the worker thread for every input: typing keeps monitor audio awake for a
    // Correction's sound, asked for at most once a second.
    private void KeepSoundAwake(InputEvent inputEvent) {
      long now = Environment.TickCount64;
      if (inputEvent is not KeyDown { Kind: KeyKind.Character } || now - _lastSoundWake < 1000) {
        return;
      }

      _lastSoundWake = now;
      Dispatcher.BeginInvoke(() => {
        if (_removingData || _hub is null) {
          return;
        }

        if (_hub.Current.PlaySwitchSound) {
          _sounds?.KeepAwake();
        }
      });
    }

    private void RememberWordCounts(InputEvent inputEvent) {
      if (inputEvent is KeyDown { Kind: KeyKind.Space or KeyKind.Enter or KeyKind.Tab }
          && _worker is { } worker) {
        _wordCounts = new StrongBox<WordCounts>(worker.WordCounts);
      }
    }

    // How many Words got no evaluation because a key could not be confirmed outside a Password
    // Field (design D8 of add-auto-correction): counters only, never text.
    private void TraceWordCounts() {
      if (_wordCounts?.Value is not { } counts) {
        return;
      }

      string dropped = counts.Unconfirmed.ToString(CultureInfo.InvariantCulture);
      string line = string.Create(
          CultureInfo.InvariantCulture,
          $"words-ended={counts.Ended} evaluated={counts.Evaluated} unconfirmed={dropped}");
      Trace.WriteLine($"Navpaky {line}");
#if DEBUG
      File.WriteAllText(Path.Join(_localFolder, "word-counts.txt"), line);
#endif
    }

    // Incidents carry enum values only, so neither the trace nor the log holds typed text.
    // Called on the worker, the freeze guard and the UI thread.
    private void RecordIncident(Incident incident) {
      string details = string.Join(',', incident.Details);
      Trace.WriteLine(string.Create(
          CultureInfo.InvariantCulture,
          $"Navpaky Incident {incident.Time:O} {incident.Type} {details}"));
      _incidents?.Record(incident);
    }

    // Runs on the freeze guard's thread while the worker is stuck; the UI thread may still run.
    private void RestartAfterFreeze() {
      // Without the saved time the next process could not keep the once-per-10-minutes limit,
      // so Navpaky keeps running instead; the freeze Incident is already recorded.
      if (!_restartStore.TrySaveLastRestart(DateTimeOffset.UtcNow)) {
        Trace.WriteLine("Navpaky could not save the restart time and will not restart.");
        return;
      }

      try {
        Process.Start(
            Environment.ProcessPath!,
            [_restartedAfterFreeze, Environment.ProcessId.ToString(CultureInfo.InvariantCulture)]);
      } catch (Win32Exception) {
        Trace.WriteLine("Navpaky could not start its replacement and keeps running.");
        return;
      }

      Dispatcher.Invoke(() => _trayView?.Dispose(), TimeSpan.FromSeconds(1));
      FlushSettings();
      _wordsSaver?.Flush();
      Dispatcher.Invoke(SaveStatistics, TimeSpan.FromSeconds(1));

      // The freeze-restart Incident is still queued.
      _incidents?.Dispose();
      Environment.Exit(0);
    }

#if DEBUG
    // For tools/Navpaky.DesktopChecks: two 7 s freezes 15 s apart, which the freeze guard answers
    // with a restart while the checks keep typing.
    private void FreezeTwiceForCheck() {
      _ = Task.Run(async () => {
        await Task.Delay(TimeSpan.FromSeconds(3));
        _worker?.FreezeForCheck(TimeSpan.FromSeconds(7));
        await Task.Delay(TimeSpan.FromSeconds(15));
        _worker?.FreezeForCheck(TimeSpan.FromSeconds(7));
      });
    }

    // For the manual tray check: the next key after 3 s and after 10 s stalls the hook past
    // Windows' limit, so Windows drops it twice and the app pauses itself while the user types.
    // The first key typed after start stalls the hook past Windows' limit, and the first key
    // typed 8 s later does again: two drops, so the app pauses itself while the user keeps
    // typing.
    private void DropHookTwiceForCheck() {
      _worker?.StallHookForCheck(TimeSpan.FromSeconds(3));
      _ = Task.Run(async () => {
        await Task.Delay(TimeSpan.FromSeconds(8));
        _worker?.StallHookForCheck(TimeSpan.FromSeconds(3));
      });
      WriteTrayState();
    }

    // For tools/Navpaky.DesktopChecks: what the tray shows, written after every change.
    private void WriteTrayState() {
      if (!_checkingTray || _tray is null || _trayView is null) {
        return;
      }

      bool paused = _tray.State == TrayState.SelfPaused;
      bool resume = _trayView.FindItem(Strings.MenuResume) is not null;
      WriteCheckFile("check-tray.txt", $"tooltip-self-paused={paused} resume-item={resume}");
    }

    private void AddDebugMenuItems(TrayIconView trayView) {
      var freeze = new MenuItem { Header = "Debug: freeze input for 7 s" };
      freeze.Click += (_, _) => _worker?.FreezeForCheck(TimeSpan.FromSeconds(7));
      trayView.ExtraItems.Add(freeze);
    }

#endif
    private void StartTrayFollowers() {
      _foregroundApps = new ForegroundApps();
      _foregroundApps.Changed += (app, window) => {
        // The app's window as ForegroundApps checked it, for the quick panel. Its Layout is read
        // again: one the panel asked for may not have landed.
        _typedInWindow = window;
        _worker?.ReadWindowLayout(window);
        _tray!.CurrentApp = new CurrentApp(app, AppNames.Of(app));
        RefreshTray();
      };
      _foregroundApps.Start();
      _trayTimer = new DispatcherTimer(
          _trayRefreshPeriod, DispatcherPriority.Background, (_, _) => RefreshTray(), Dispatcher);
      _trayTimer.Start();
      _statsTimer = new DispatcherTimer(
          _statsFlushPeriod,
          DispatcherPriority.Background,
          (_, _) => SaveStatistics(),
          Dispatcher);
      _statsTimer.Start();
    }

    private void StartUpdates() {
      IUpdateService service = StartupUpdates.Create(
          Program.Mode.IsStore,
          !Program.Mode.IsStore && MachineInstall.IsMachineRoot(Program.InstallRoot()),
          _isPortable && !_portableCanUpdate,
          CreateUpdateManager,
          () => Shutdown(),
          RecordIncident,
          TimeProvider.System);

      _updates = new UpdateScheduler(
          service,
          TimeProvider.System,
          action => Dispatcher.BeginInvoke(() => {
            if (!_removingData) {
              action();
            }
          }));
      _updates.StatusChanged += () => {
        if (_removingData || _tray is null || _updates is null) {
          return;
        }

        _tray.Updates = _updates.Status;
        RefreshTray();
      };
      _updates.Start(_hub!.Current.AutoCheckForUpdates);
    }

    // Spec onboarding: a warning at start when this copy may be cleaned up, and a notice when
    // the executable disappears while Navpaky runs.
    private void StartLocationChecks() {
      if (Environment.ProcessPath is not { } executable) {
        return;
      }

#if DEBUG
      const bool debugBuild = true;
#else
      const bool debugBuild = false;
#endif
      LocationFolders folders =
          FoldersOf(VelopackLocator.IsCurrentSet ? VelopackLocator.Current : null);
      if (!_isPortable
          && AppLocation.Classify(executable, folders, debugBuild) == LocationKind.Temporary) {
        _ = AskToInstall(
            executable, Strings.LocationTitle, Strings.LocationWarning, Strings.LocationNotNow);
      }

      _executableWatch = new ExecutableWatch(executable, TimeProvider.System);
      _executableWatch.Disappeared += () => Dispatcher.BeginInvoke(() => AskToInstall(
          executable, Strings.MovedTitle, Strings.MovedNotice, Strings.MovedClose));
      _executableWatch.Start();
    }

    // An all-users install closes in every session before the wizard installs over it and before
    // it is uninstalled (add-machine-wide-install).
    private void StartCloseForUpdate() {
      if (!MachineInstall.IsMachineRoot(Program.InstallRoot())) {
        return;
      }

      _closeForUpdate = new CloseForUpdate(
          () => CloseSignal.IsRaised(CloseSignal.ThisPc),
          () => Dispatcher.BeginInvoke(() => Shutdown()),
          CloseForUpdate.Period);
      _closeForUpdate.Start();
    }

    // A takeover's message doesn't take focus, like the other removal messages.
    private async Task LeaveToTheOther(string? message, bool quietly) {
      if (message is not null && quietly) {
        ApplicationThemeManager.ApplySystemTheme();
        await ShowQuietly(message);
      } else if (message is not null) {
        MessageBox.Show(message, Product.Name, MessageBoxButton.OK, MessageBoxImage.Information);
      }

      Shutdown();
    }

    private void StartTakeover(bool machine, bool takesOver) {
      var takeover = new Takeover(
          _installs.FindAsync,
          MachineInstall.MachineRoot,
          Environment.ProcessId,
          start => Process.Start(start)?.Dispose(),
          () => Shutdown(),
          ShowRemovalResult);
      PersonalRemoval removal = ThisPc.PersonalRemoval(
          _installs.FindAsync,
          root => Dispatcher.InvokeAsync(() => PassOn.ForThisPc().Run(root)).Task);
      _takeover = new TakeoverFlow(
          machine,
          StartDuplicateOffer,
          takeover.RunAsync,
          () => _hasHooks,
          stopping => Task.Run(() => removal.RunAsync(stopping), CancellationToken.None),
          ShowRemovalResult);
      _takeover.Started(takesOver);
    }

    private void ShowRemovalResult(RemovalResult result) {
      string text = DuplicateTexts.For(result);
      if (result == RemovalResult.Removed) {
        _trayView?.Notify(Product.Name, text);
      } else {
        _ = ShowQuietly(text);
      }
    }

    private void StartDuplicateOffer() {
      _duplicateOffer = new DuplicateOffer(
          _installs.FindBothAsync,
          () => _welcomeWindow is not null || WelcomeViewModel.OpensAtStart(_hub!.Current),
          () => _hub!.Current.DuplicateOfferAfter,
          after => _hub!.Update(settings => settings with { DuplicateOfferAfter = after }),
          AskToRemoveDuplicate,
          _ => _takeover!.Agreed(),
          ExplainOlderAllUsers,
          TimeProvider.System,
          action => Dispatcher.BeginInvoke(action));
      _duplicateOffer.Start();
    }

    // Design D6: only reads the Installed apps entries and folders, never writes them.
    private void StartStoreConflict(bool welcomeDue) {
      PersonalInstall personal = ThisPc.PersonalInstall();
      MachineInstall machine = MachineInstall.ForThisPc();
      var marker = new PostponeMarker(Path.Join(_localFolder, "store-conflict.txt"));
      _storeConflict = new StoreConflict(
          () => StoreConflict.Which(
              personal.Find(), machine.IsUsable(MachineInstall.MachineRoot)),
          () => _welcomeWindow is not null || WelcomeViewModel.OpensAtStart(_hub!.Current),
          marker.Until,
          marker.Set,
          StoreConflictWindow.AskAsync,
          imports => _ = RemoveThenWelcomeAsync(imports),
          TimeProvider.System,
          action => Dispatcher.BeginInvoke(action));
      _storeConflict.Start(welcomeDue ? OpenDueWelcome : null);
    }

    // A removal that keeps this copy running opens a Welcome the offer held back (design D2).
    private async Task RemoveThenWelcomeAsync(bool imports) {
      await RemoveGitHubCopyAsync(imports);
      OpenDueWelcome();
    }

    // The user may have completed Welcome from the tray while the offer was open.
    private void OpenDueWelcome() {
      if (!_removingData && WelcomeViewModel.OpensAtStart(_hub!.Current)) {
        OpenWelcome();
      }
    }

    // Design D9. The package list can take a moment, so it is read off the UI thread.
    private async Task ShowStoreCopyNoticeAsync() {
      try {
        var marker = new PostponeMarker(Path.Join(_localFolder, "store-copy-notice.txt"));
        bool isPortable = _isPortable;
        bool show = await Task.Run(() => StoreCopyNotice.ShouldShow(
            isPortable, StorePackages.ForCurrentUser, marker.Until(), DateTimeOffset.UtcNow));
        if (!show) {
          return;
        }

        marker.Set(DateTimeOffset.UtcNow + StoreCopyNotice.Postponed);
        if (await QuietMessage.ShowAsync(QuietMessage.Create(
            Strings.StoreConflictTitle,
            Strings.StoreCopyNoticeText,
            Strings.StoreCopyNoticeOpen,
            Strings.MovedClose))) {
          OpenWithShell(_installedApps);
        }
      } catch (Exception e) {
        // Best effort: the notice must never stop Navpaky.
        Trace.WriteLine($"Navpaky could not show the Store copy notice: {e.GetType().Name}");
      }
    }

    // Design D7, D8: Windows removes the GitHub copy. An import replaces what the running copy
    // holds, so it stops like "Remove data from this PC", writes, and starts again.
    private async Task RemoveGitHubCopyAsync(bool imports) {
      StoreImport? import = null;
      if (imports) {
        string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        import = StoreImport.Read(Path.Join(roaming, Product.Name), Path.Join(local, Product.Name));
        Trace.WriteLine(
            $"Store import: settings {import.SettingsResult}, word lists {import.WordsResult}, "
                + $"statistics {import.StatisticsResult}");
        if (StoreConflictTexts.NotImported(import) is { } problem) {
          await ShowQuietly(problem, Strings.StoreConflictTitle);
        }
      }

      if (import is not { ImportsAnything: true } || _removingData) {
        OpenWithShell(_installedApps);
        return;
      }

      // Nothing has stopped yet, so a failed save leaves the app running with the change pending,
      // and the offer comes again at the next start.
      if (NotSavedBeforeImport(import) is { } notSaved) {
        await ShowQuietly(StoreConflictTexts.NotSaved(notSaved), Strings.StoreConflictTitle);
        return;
      }

      _removingData = true;
      _hub!.Changed -= OnSettingsChanged;
      (_, bool wordsSaved, bool statisticsSaved) =
          StopWritersForRemoval(flushWords: !import.ImportsWords, saveStatistics: true);
      _settingsWindow?.Close();
      _welcomeWindow?.Close();
      _statisticsWindow?.Close();
      _exportWindow?.Close();

      // A part that wasn't written keeps the GitHub copy; the offer comes again after the restart.
      List<string> unsaved = [];
      if (!wordsSaved) {
        unsaved.Add(Path.GetFileName(_wordsStore.FilePath));
      }

      if (!statisticsSaved) {
        unsaved.Add(Path.GetFileName(_statsStore.FilePath));
      }

      IReadOnlyList<string> failed =
          unsaved.Count > 0 ? [] : import.WriteTo(_data.Settings, _localFolder);
      if (StoreConflictTexts.NotWritten(unsaved, failed) is { } notWritten) {
        await ShowQuietly(notWritten, Strings.StoreConflictTitle);
      } else {
        OpenWithShell(_installedApps);
      }

      try {
        Process.Start(
            Environment.ProcessPath!,
            [_restartedAfterFreeze, Environment.ProcessId.ToString(CultureInfo.InvariantCulture)])
            ?.Dispose();
      } catch (Win32Exception) {
        Trace.WriteLine("Navpaky could not start again after the import.");
        await ShowQuietly(Strings.StoreRestartFailed, Strings.StoreConflictTitle);
      }

      Shutdown();
    }

    // What the import doesn't replace keeps the Store copy's pending changes; the first part
    // that can't be saved is named.
    private string? NotSavedBeforeImport(StoreImport import) {
      if (!import.ImportsSettings) {
        try {
          FlushSettings();
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
          ReportSettingsNotSaved(e);
          return Path.GetFileName(_settingsStore.FilePath);
        }
      }

      if (!SaveStatistics()) {
        return Path.GetFileName(_statsStore.FilePath);
      }

      return !import.ImportsWords && _wordsSaver?.Flush() == false
          ? Path.GetFileName(_wordsStore.FilePath)
          : null;
    }

    private void OnUpdatesItem() {
      _updates?.Choose(() => OpenWithShell(InstallSource.ReleasesPage));
    }

    private void RefreshTray() {
      _trayView?.Refresh();
#if DEBUG
      WriteTrayState();
      WriteUiState();
#endif
    }

    // Runs on the worker thread after each input event; only Layout changes reach the UI.
    private void FollowLayout(InputEvent inputEvent) {
      if (inputEvent is LayoutsInstalledChanged installed) {
        Dispatcher.BeginInvoke(() => {
          if (!_removingData) {
            _welcome?.UseLayouts(installed.Layouts);
          }
        });
      }

      // While Navpaky's own window, such as the quick panel, or the taskbar is in front, the tray
      // keeps the Language of the app the user typed in.
      if (inputEvent is LayoutChanged changed
          && ForegroundApps.AppOf(ForegroundApps.CurrentWindow()) is not null) {
        Dispatcher.BeginInvoke(() => {
          if (_removingData || _tray is null) {
            return;
          }

          _tray.Layout = changed.Layout;
          RefreshTray();
        });
      }
    }

    private void RespondToSwitch(SwitchFeedback feedback, bool inTryIt) {
      if (_removingData || _hub is null) {
        return;
      }

      SwitchResponse response = SwitchResponse.For(feedback, _hub.Current);
      if (response.Indicator) {
        _indicator!.Show(
            feedback.Target.LanguageCode,
            ApplicationThemeManager.GetAppTheme() == ApplicationTheme.Dark,
            _hub.Current.CursorIndicatorStyle);
      }

      if (response.Sound) {
        _sounds!.Play(
            _hub.Current.SwitchSound,
            string.Equals(feedback.Target.LanguageCode, "EN", StringComparison.OrdinalIgnoreCase));
      }

      if (feedback.Cause == SwitchCause.Correction) {
        NoteCorrection(inTryIt);
      }
#if DEBUG
      NoteSwitchForCheck(feedback);
      WriteUiState();
#endif
    }

    private void OnSettingsChanged(Settings settings) {
      if (_removingData) {
        return;
      }

      UseUiLanguage(settings.UiLanguage);
      _worker?.UseSettings(settings);
      _freezeGuard?.UseSettings(settings);
      _telemetry?.Apply(settings);
      _updates?.UseAutomaticChecks(settings.AutoCheckForUpdates);
      if (!settings.StatisticsEnabled) {
        SaveStatistics();
      }

      // Only the user's own change of this switch writes to Windows, so an unrelated change
      // never undoes a disable made in Task Manager meanwhile.
      if (_packagedSignIn is not null) {
        if (settings.LaunchAtSignIn != _launchAtSignIn) {
          _launchAtSignIn = settings.LaunchAtSignIn;
          _packagedSignInSync ??= new PackagedSignInSync(_packagedSignIn, OnPackagedSignInSettled);
          _ = _packagedSignInSync.ApplyAsync(settings.LaunchAtSignIn);
        }
      } else if (settings.LaunchAtSignIn != _launchAtSignIn && StartupProgramPath() is { } path) {
        _launchAtSignIn = settings.LaunchAtSignIn;
        _signIn.Set(settings.LaunchAtSignIn, path);
        _signInChoice.TryRecord(settings.LaunchAtSignIn);
      }

      if (!_isPortable && !Program.Mode.IsStore
          && settings.DesktopShortcut != _desktopShortcut) {
        _desktopShortcut = settings.DesktopShortcut;
        ApplyDesktopShortcut(settings.DesktopShortcut == true);
      }

      RefreshTray();
    }

    // The try-it field confirms the Correction; a first real one gets the one-time Undo tip.
    private void NoteCorrection(bool inTryIt) {
      if (inTryIt) {
        _welcome?.NoteTryItCorrection();
      }

      if (CorrectionTip.IsDue(_hub!.Current, inTryIt)) {
        // Counted as shown only once Windows shows it; until then each Correction asks again.
        _trayView?.Notify(Strings.CorrectionTipTitle, Strings.CorrectionTip, TipShown);
      }
    }

    private void TipShown() {
      _hub!.Update(CorrectionTip.Shown);
#if DEBUG
      NoteTipForCheck();
#endif
    }

    // One welcome window at a time: asking again brings it to the front.
    private void OpenWelcome() {
      if (_removingData || _hub is null) {
        return;
      }

      if (_welcomeWindow is null) {
        ReadLaunchAtSignIn();
        var welcome = new WelcomeViewModel(
            _hub,
            _worker?.InstalledLayouts ?? [],
            _isPortable,
            Program.Mode.IsStore,
            TelemetryEndpoints.Shipped.OffersBothReports);
        var hotkey = new HotkeyViewModel(_hub, CheckHotkey);
        _welcome = welcome;
        _welcomeWindow = new WelcomeWindow(
            welcome, hotkey, _chords, OpenLanguageSettings);
        _welcomeWindow.Closed += (_, _) => {
          if (!_removingData) {
            welcome.Close();
            _telemetry?.OnWelcomeClosed(welcome.Progress);
          }

          welcome.Dispose();
          hotkey.Dispose();
          _welcome = null;
          _welcomeWindow = null;
        };
        _welcomeWindow.Show();
      }

      BringToFront(_welcomeWindow);
    }

    // The user may have turned Navpaky off under Startup apps in Task Manager meanwhile.
    private void ReadLaunchAtSignIn() {
      _launchAtSignIn = ReadSignIn();
      _hub!.Update(settings => settings with { LaunchAtSignIn = _launchAtSignIn });
    }

    // Windows holds the truth: Task Manager, Settings or a policy can change it.
    private bool ReadSignIn() {
      if (_packagedSignIn is null) {
        return _isPortable ? _signIn.IsOnUnder(Program.InstallRoot()) : _signIn.IsOn();
      }

      try {
        SignInTaskState state = _packagedSignIn.ReadAsync().GetAwaiter().GetResult();
        _signInLock = SignInLocks.Of(state);
        return PackagedSignInLaunch.IsOn(state);
      } catch (COMException e) {
        Trace.WriteLine($"Navpaky could not read its startup task: {e.HResult}");
        return false;
      }
    }

    // A locked task stays as Windows has it, and the switch shows that state again. When Windows
    // can't be read, the switch goes back so the user can try again.
    private void OnPackagedSignInSettled(bool wanted, SignInTaskState? state) {
      if (_removingData || _hub is null) {
        return;
      }

      bool actual = !wanted;
      if (state is { } known) {
        _signInLock = SignInLocks.Of(known);
        _settingsModel?.UseSignInLock(_signInLock);
        actual = PackagedSignInLaunch.IsOn(known);
      } else {
        _ = ShowQuietly(Strings.SignInChangeFailed, Strings.SettingsTitle);
      }

      // Settings opened during the change may show what Windows held before it.
      _launchAtSignIn = actual;
      _hub.Update(settings => settings with { LaunchAtSignIn = actual });
    }

    private string? StartupProgramPath() {
      if (_isPortable) {
        string launcher = Path.Join(Program.InstallRoot(), "Navpaky.exe");
        if (File.Exists(launcher)) {
          return launcher;
        }
      }

      return Environment.ProcessPath;
    }

    private void OpenSettings() {
      ShowSettings(typeof(GeneralPage));
    }

    private void OpenAbout() {
      ShowSettings(typeof(AboutPage));
    }

    // One settings window at a time: asking again brings it to the front.
    private void ShowSettings(Type page) {
      if (_removingData || _hub is null) {
        return;
      }

      if (_settingsWindow is null) {
        ReadLaunchAtSignIn();
        _settingsWindow = CreateSettingsWindow();
#if DEBUG
        NoteSettingsOpenedForCheck();
#endif
        _settingsWindow.Closed += (_, _) => {
          _settingsWindow = null;
          _settingsModel = null;
        };
        _settingsWindow.Show();
      }

      if (_settingsWindow.WindowState == WindowState.Minimized) {
        _settingsWindow.WindowState = WindowState.Normal;
      }

      _settingsWindow.Activate();
      _settingsWindow.Show(page);
    }

    private SettingsWindow CreateSettingsWindow() {
      PortableSettingsOptions? portable = _isPortable
          ? new PortableSettingsOptions(
              _portableCanUpdate, _portableChoice, ConfirmAndRemovePortableData)
          : null;
      var settings = new SettingsViewModel(
          _hub!, portable, fromStore: Program.Mode.IsStore, signInLock: _signInLock);
      _settingsModel = settings;
      var hotkey = new HotkeyViewModel(_hub!, CheckHotkey);
      var apps = new ExcludedAppsViewModel(_hub!, AppNames.OfKey);
      SettingsSection[] sections = [
          new("PageGeneral", SymbolRegular.Settings24,
              new GeneralPage(
                  settings,
                  sound => _sounds!.Play(sound, towardEnglish: false),
                  ApplicationThemeManager.GetAppTheme() == ApplicationTheme.Dark)),
          new("PageCorrection", SymbolRegular.TextGrammarCheckmark24,
              new CorrectionPage(settings)),
          new("PageHotkey", SymbolRegular.Keyboard24, new HotkeyPage(hotkey, _chords)),
          new("PageAppsAndWords", SymbolRegular.AppsList24,
              new AppsAndWordsPage(apps, _words!, _wordTransfer!)),
          new("PageDiagnostics", SymbolRegular.ShieldCheckmark24,
              new DiagnosticsPage(
                  settings,
                  _telemetry!.NewSignUp(),
                  TelemetryEndpoints.Shipped,
                  _telemetry.ReadSent,
                  OpenStatistics,
                  OpenExport)),
          new("PageAbout", SymbolRegular.Info24, new AboutPage()),
      ];
      var window = new SettingsWindow(sections);
      window.Closed += (_, _) => {
        settings.Dispose();
        hotkey.Dispose();
        apps.Dispose();
      };
      return window;
    }

    // One statistics window at a time: asking again brings it to the front.
    private void OpenQuickPanel() {
      if (_removingData || _hub is null || _tray is null) {
        return;
      }

      var model = new QuickPanelViewModel(
          _hub,
          _tray,
          () => _worker?.Statistics ?? StatsDocument.Empty,
          () => DateOnly.FromDateTime(DateTime.Now)) {
        Layouts = LayoutChoice.Of(_worker?.InstalledLayouts ?? [], LayoutText.Of),
      };
      var actions = new QuickPanelActions(
          SwitchToNextLayout,
          layout => _worker?.SwitchWindowLayout(_typedInWindow, layout),
          () => _worker?.LeaveLastWordAlone(),
          _words!.RemoveProtected,
          OpenSettings,
          OpenWelcome,
          OpenStatistics,
          Shutdown,
          RefreshTray);
      var panel = new QuickPanel(model, actions);
      _quickPanelModel = model;
      panel.Closed += (_, _) => {
        if (_quickPanelModel == model) {
          _quickPanelModel = null;
        }
      };
      panel.ShowAtPointer();
    }

    // The app the user typed in keeps its window in the background (design D4 of
    // fix-redesign-findings).
    private void SwitchToNextLayout() {
      _worker?.SwitchWindowToNextLayout(_typedInWindow);
    }

    private void OpenStatistics() {
      if (_removingData) {
        return;
      }

      if (_statisticsWindow is null) {
        var model = new StatisticsViewModel(
            () => _worker?.Statistics ?? StatsDocument.Empty,
            () => DateOnly.FromDateTime(DateTime.Now));
        _statisticsWindow = new StatisticsWindow(model);
        _statisticsWindow.Closed += (_, _) => _statisticsWindow = null;
        _statisticsWindow.Show();
      }

      BringToFront(_statisticsWindow);
    }

    private void OpenExport() {
      if (_removingData || _hub is null) {
        return;
      }

      if (_exportWindow is null) {
        DiagnosticsFacts facts = GatherDiagnostics();
        var model = new ExportViewModel(
            includeLog => DiagnosticsReport.Build(facts, PersonalNames.Current, includeLog),
            Clipboard.SetText);
        _exportWindow = new ExportWindow(model);
        _exportWindow.Closed += (_, _) => _exportWindow = null;
        _exportWindow.Show();
      }

      BringToFront(_exportWindow);
    }

    // Read once when the dialog opens, so the preview does not change under the user.
    private DiagnosticsFacts GatherDiagnostics() {
      string version = Assembly.GetExecutingAssembly()
          .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
          ?? "0";

      // Each log on its own, so one that cannot be read still leaves the other in the export.
      IReadOnlyList<IncidentEntry> incidents = ReadForExport(
          () => new IncidentLog(_localFolder).Read(), []);
      IReadOnlyList<string> analysis = ReadForExport(
          () => AnalysisLog.ReadAll(_analysisFolder), []);

      return new DiagnosticsFacts(
          DateTimeOffset.Now,
          version.Split('+')[0],
          Environment.OSVersion.Version.ToString(),
          _worker?.InstalledLayouts ?? [],
          _hub!.Current,
          _worker?.Statistics ?? StatsDocument.Empty,
          incidents,
          analysis);
    }

    private void ShowSelfPause(DateTimeOffset? until) {
      if (_tray is null) {
        return;
      }

      _tray.SelfPausedUntil = until;
      RefreshTray();
#if DEBUG
      if (until is null && _autoQuit) {
        // For the desktop checks: quit the way the tray's Quit does, 1 s after resuming.
        _ = Task.Delay(TimeSpan.FromSeconds(1)).ContinueWith(
            _ => Dispatcher.BeginInvoke(() => Shutdown()), TaskScheduler.Default);
      }

      if (until is not null && _autoResume) {
        // For the desktop checks: choose Resume as a person would, 2 s later.
        _ = Task.Delay(TimeSpan.FromSeconds(2)).ContinueWith(
            _ => Dispatcher.BeginInvoke(
                () => _trayView?.FindItem(Strings.MenuResume)
                    ?.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent))),
            TaskScheduler.Default);
      }
#endif
    }

    private void FlushSettings() {
      _hub?.Flush();
    }

    private async void ConfirmAndRemovePortableData() {
      if (_confirmingRemoval || _removingData) {
        return;
      }

      _confirmingRemoval = true;
      try {
        FittingMessageBox dialog = PortableRemovalDialog.Confirm(_portableChoice, _settingsWindow);
        if (await dialog.ShowDialogAsync() != Wpf.Ui.Controls.MessageBoxResult.Primary) {
          return;
        }

        _removingData = true;
        if (_hub is not null) {
          _hub.Changed -= OnSettingsChanged;
        }

        bool writersStopped = StopWritersForRemoval().WritersStopped;
        _settingsWindow?.Close();
        _welcomeWindow?.Close();
        _statisticsWindow?.Close();
        _exportWindow?.Close();
        PortableRemovalResult removal = PortableDataRemoval.Execute(
            _data,
            Program.InstallRoot(),
            _signIn.RemoveIfUnder,
            skipLocalFolder: !writersStopped);
        if (removal.RemainingFolders.Count > 0 || removal.StartupEntryFailed) {
          var parts = new List<string>();
          if (removal.RemainingFolders.Count > 0) {
            parts.Add(UiText.Format(
                Strings.PortableRemoveDataNotDeleted,
                string.Join(Environment.NewLine, removal.RemainingFolders)));
          }

          if (removal.StartupEntryFailed) {
            parts.Add(Strings.PortableRemoveDataStartupFailed);
          }

          FittingMessageBox warning = PortableRemovalDialog.Report(
              string.Join(Environment.NewLine + Environment.NewLine, parts));
          await warning.ShowDialogAsync();
        }
      } catch (Exception e) when (
          e is IOException or UnauthorizedAccessException or Win32Exception
              or InvalidOperationException or System.Runtime.InteropServices.COMException) {
        Trace.WriteLine($"Navpaky could not remove its portable data: {e.GetType().Name}");
      } finally {
        _confirmingRemoval = false;
        if (_removingData) {
          Shutdown();
        }
      }
    }

    private async Task ShowChoiceSaveFailedAndShutdownAsync() {
      try {
        await ShowQuietly(Strings.PortableChoiceSaveFailed, Strings.PortableDataTitle);
      } finally {
        Shutdown();
      }
    }

    private (bool WritersStopped, bool WordsSaved, bool StatisticsSaved) StopWritersForRemoval(
        bool flushWords = false, bool saveStatistics = false) {
      _trayTimer?.Stop();
      _statsTimer?.Stop();
      _updates?.Dispose();
      _updates = null;
      _executableWatch?.Dispose();
      _executableWatch = null;
      _closeForUpdate?.Dispose();
      _closeForUpdate = null;
      _freezeGuard?.Dispose();
      _freezeGuard = null;
      bool workerStopped = _worker is null || _worker.TryStop();

      // After the worker, so the import merges its last counts too.
      bool statisticsSaved = !saveStatistics || SaveStatistics();
      _worker = null;

      // After the worker, so its last change is saved too, and before the writer goes.
      bool wordsSaved = !flushWords || _wordsSaver?.Flush() != false;

      _wordsSaver?.Dispose();
      _wordsSaver = null;
      bool incidentsStopped = _incidents is null || _incidents.TryStop(TimeSpan.FromSeconds(2));
      _incidents = null;
      _telemetry?.Dispose();
      _telemetry = null;
      _hub?.Dispose();
      _hub = null;
      return (workerStopped && incidentsStopped, wordsSaved, statisticsSaved);
    }
  }
}
