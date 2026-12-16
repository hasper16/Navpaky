using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using Navpaky.App.Localization;
using Navpaky.App.Updates;
using Navpaky.Core;
using Navpaky.Ui;
using Navpaky.Win32;
using Navpaky.Win32.Store;
using Velopack;

namespace Navpaky.App {
  internal static class Program {
    // Runs only the font check on this build and exits with 0 when both brand fonts load (CI).
    private const string _checkFonts = "--check-fonts";

    private static readonly TimeSpan _answerWait = TimeSpan.FromSeconds(50);

    // Read once, before anything else: the Store copy has no Velopack and no install hooks.
    public static StartupMode Mode { get; private set; } = new(null, null);

    // Velopack runs first: during install, update and uninstall it calls Navpaky with its own
    // arguments and exits before any window, hook or single-instance claim exists.
    [STAThread]
    public static int Main(string[] args) {
      if (args.Contains(_checkFonts)) {
        _ = new System.Windows.Application();
        return BrandFonts.Check() ? 0 : 1;
      }

      Mode = StartupMode.From(PackageIdentity.Current());
      if (Mode.IsStore) {
        return RunApp();
      }

      string root = InstallRoot();
      bool machine = MachineInstall.IsMachineRoot(root);
      if (AllUsersUninstall.Applies(args, machine)) {
        return StartAllUsersUninstall();
      }

      // All users: updates go through the wizard. A package left on the PC is never applied at
      // start or sign-in, where it would ask every user for an administrator's approval.
      // Read-only portable folders cannot be updated in place.
      bool autoApply = !machine
          && (!PortableMode.IsPortableRoot(root) || PortableMode.IsWritable(root));
      VelopackApp.Build()
          .SetAutoApplyOnStartup(autoApply)
          .OnAfterInstallFastCallback(_ => ApplyInstall(machine))
          .OnBeforeUninstallFastCallback(_ => Uninstall(machine))
          .Run();
      return RunApp();
    }

    // Velopack runs Navpaky from <root>\current; the root holds the Navpaky.exe launcher.
    internal static string InstallRoot() {
      return InstallRoot(Environment.ProcessPath!);
    }

    internal static string InstallRoot(string processPath) {
      return Path.GetDirectoryName(Path.GetDirectoryName(processPath))!;
    }

    private static int RunApp() {
      var app = new App();
      app.InitializeComponent();
      return app.Run();
    }

    // Applies the install wizard's choices (design D4 of add-install-wizard). A step that fails
    // leaves no acknowledgement, so the wizard reports the install as failed; without the wizard
    // only the install marker is written, and its failure must not fail the install.
    private static void ApplyInstall(bool machine) {
      try {
        new InstallHook(
            DataFolders.ForCurrentUser(null),
            InstallRoot(),
            (on, exe) => new SignInLaunch().Set(on, exe),
            on => RecordSignIn(machine, on),
            new UserDesktopShortcut()).Run();
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException
          or System.Runtime.InteropServices.COMException) {
        Trace.WriteLine($"Navpaky could not apply its installation: {e.GetType().Name}");
      }
    }

    private static void RecordSignIn(bool machine, bool on) {
      if (machine) {
        MachineInstall.ForThisPc().MarkActiveSetupDone();
      } else {
        SignInChoice.ForThisInstall().Record(on);
      }
    }

    // A step that fails leaves the rest of the uninstall to go on, as Velopack does anyway.
    private static void UninstallForAllUsers() {
      try {
        string root = InstallRoot();
        new MachineHooks(
            () => MachineInstall.ForThisPc().Unregister(root),
            SessionCloser.For(root).CloseOrStop).BeforeUninstall();
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException
          or System.Security.SecurityException
          or System.Runtime.InteropServices.COMException) {
        Trace.WriteLine($"Navpaky could not finish the all-users uninstall: {e.GetType().Name}");
      }
    }

    private static int StartAllUsersUninstall() {
      UseWindowsLanguage();
      try {
        return AllUsersUninstall.Run(
            Environment.IsPrivilegedProcess,
            Environment.ProcessPath!,
            InstallRoot(),
            () => SessionCloser.For(InstallRoot()).Close(),
            next => Process.Start(next)?.Dispose(),
            TellUninstallNotStarted);
      } catch (Win32Exception e) {
        // 1223: the administrator's approval was declined; nothing changed.
        Trace.WriteLine($"Navpaky uninstall not started: {e.NativeErrorCode}");
        return e.NativeErrorCode;
      }
    }

    private static void TellUninstallNotStarted(string message) {
      System.Windows.MessageBox.Show(
          message,
          Strings.UninstallTitle,
          System.Windows.MessageBoxButton.OK,
          System.Windows.MessageBoxImage.Warning);
    }

    // The uninstall texts follow the Windows display language, mapped as the "system" choice
    // is; settings are not read, so uninstalling never writes to the data folder.
    private static void UseWindowsLanguage() {
      Strings.Culture = UiCulture.For(UiLanguage.System, CultureInfo.CurrentUICulture);
    }

    private static void Uninstall(bool machine) {
      if (machine) {
        UninstallForAllUsers();
      }

      UseWindowsLanguage();
      var uninstaller = new Uninstaller(
          DataFolders.ForCurrentUser(null),
          () => new SignInLaunch().Set(false, string.Empty),
          () => new UserDesktopShortcut().Remove(InstallRoot()),
          AskDeleteData);
      if (machine) {
        PersonalInstall personal = ThisPc.PersonalInstall();
        new AllUsersLeaving(
            ThisPc.UserInstallEntry().Location,
            ThisPc.SavedInstallEntry().Location,
            personal.At,
            personal.IsGone,
            PassToPersonal,
            uninstaller).Run();
        return;
      }

      new PersonalUninstaller(
          () => ThisPc.InstallEntryKeeper().Forget(),
          () => MachineInstall.ForThisPc().IsLeft(MachineInstall.MachineRoot),
          () => PassOn.ForThisPc().Run(InstallRoot()),
          () => MachineInstall.ForThisPc().ClearActiveSetupMark(),
          uninstaller,
          Environment.GetEnvironmentVariable(PersonalUninstaller.KeepDataVariable) is not null)
          .Run();
    }

    // The hook runs on Main's STA thread, which the shortcut needs.
    private static void PassToPersonal(string personalRoot) {
      new SignInLaunch().PassTo(Path.Join(personalRoot, "Navpaky.exe"));
      UserDesktopShortcut.PassTo(MachineInstall.MachineRoot, personalRoot);
    }

    // Velopack shows "removal complete" once this hook returns, so the hook waits for the
    // answer for 50 s, a margin below the 60 s Velopack 1.2.161 gives it (fix 2.12 of
    // add-final-acceptance). Past that the question stays open, and data goes only on Yes.
    // The question ends as soon as it is answered, so the uninstall goes on at once.
    // When the question cannot start, the data stays, as when the user declines.
    private static void AskDeleteData(DataFolders data) {
      try {
        using Process? question = Process.Start(DataQuestion.StartInfo(data));
        question?.WaitForExit(_answerWait);
      } catch (Exception e) when (e is Win32Exception or FileNotFoundException) {
        Trace.WriteLine($"Navpaky could not ask about its data: {e.GetType().Name}");
      }
    }
  }
}
