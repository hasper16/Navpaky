using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Windows;
using Navpaky.Setup.Install;
using Navpaky.Setup.Wizard;
using Navpaky.Ui;
using Navpaky.Win32;
using Navpaky.Win32.Store;
using Wpf.Ui.Appearance;

namespace Navpaky.Setup {
  /// <summary>
  /// The install wizard's application object.
  /// </summary>
  [SuppressMessage(
      "Design",
      "CA1001:Types that own disposable fields should be disposable",
      Justification = "WPF ends the Application through OnExit, which disposes the fields.")]
  public partial class App : Application {
    private SingleInstance? _instance;
    private ThemeFollower? _theme;
    private WizardWindow? _window;

    /// <inheritdoc/>
    protected override void OnStartup(StartupEventArgs e) {
      base.OnStartup(e);
      _instance = SingleInstance.TryClaim(
          "NavpakySetup", () => Dispatcher.InvokeAsync(() => _window?.BringToFront()));
      if (_instance is null) {
        Shutdown();
        return;
      }

      ApplicationThemeManager.ApplySystemTheme();
      BrandTheme.Follow();
      BrandFonts.Apply();
      _theme = new ThemeFollower(Dispatcher, () => { });
      Localizer.BindEveryWindow();
      string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
      int? lookupFailure = null;
      if (StoreCopyStart.StoreSettingsOf(
          StorePackages.ForCurrentUser(),
          local,
          code => lookupFailure = code) is { } storeSettings) {
        _ = ShowStoreCopyAsync(storeSettings);
        return;
      }

      _window = new WizardWindow(Model(lookupFailure));
      MainWindow = _window;
      _window.Show();
    }

    /// <inheritdoc/>
    protected override void OnExit(ExitEventArgs e) {
      _theme?.Dispose();
      _instance?.Dispose();
      base.OnExit(e);
    }

    private static DataFolderPair DataFolders() {
      string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
      string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
      return new DataFolderPair(Path.Join(roaming, "Navpaky"), Path.Join(local, "Navpaky"));
    }

    private static WizardViewModel Model(int? storeLookupFailure) {
      string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
      DataFolderPair data = DataFolders();
      RestoreLeftovers(data);
      var probe = new DiskFolders();
      ExistingInstall? existing = InstallLookup.Existing(new UninstallEntry(), probe);
      MachineInstall machine = MachineInstall.ForThisPc();
      string root = MachineInstall.MachineRoot;
      string? allUsersVersion = machine.IsUsable(root) ? PackageManifest.Read(root)?.Version : null;
      var folders = new WizardFolders(
          existing,
          Path.Join(local, "Programs", "Navpaky"),
          data,
          SetupPayload.RequiredBytes(),
          probe,
          root,
          machine.IsRegistered(root),
          InstallLookup.CanUpdateAllUsers(existing, allUsersVersion, SetupVersion.Own),
          AllUsersOffered: SetupPayload.Embeds());
      var runner = new SetupRunner(SetupPayload.Prepare, new ProcessSetupLauncher()) {
        StoreLookupFailure = storeLookupFailure,
      };
      return new WizardViewModel(
          KeptItems.Find(data),
          folders,
          (choices, mode, log, progress) => Task.Run(
              () => runner.RunAsync(choices, mode, data, log, progress)),
          StartNavpaky,
          new StartMenuShortcut(Path.Join(
              Environment.GetFolderPath(Environment.SpecialFolder.Programs),
              DesktopShortcut.FileName)),
          new RunningCopy(),
          storeLookupFailure);
    }

    // A backup a crashed run left is put back before the wizard looks for kept data (design D4);
    // one that can't be moved now stays for the next run.
    private static void RestoreLeftovers(DataFolderPair data) {
      try {
        FreshBackups.RestoreLeftovers(data);
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
        Trace.WriteLine($"Start-fresh backup not restored: {e.GetType().Name}");
      }
    }

    private static void StartNavpaky(string launcher) {
      try {
        Process.Start(new ProcessStartInfo(launcher) { UseShellExecute = true })?.Dispose();
      } catch (Win32Exception e) {
        Trace.WriteLine($"Navpaky not started: {e.NativeErrorCode}");
      }
    }

    private async Task ShowStoreCopyAsync(string storeSettings) {
      // The message boxes are the only windows: closing one must not end the wizard before the
      // settings are kept and Installed apps opens.
      ShutdownMode = ShutdownMode.OnExplicitShutdown;
      await StoreCopyWindow.ShowAsync(storeSettings, DataFolders());
      Shutdown();
    }
  }
}
