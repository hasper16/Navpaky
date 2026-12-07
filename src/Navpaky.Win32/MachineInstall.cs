using System.IO;
using System.Runtime.ExceptionServices;
using System.Security;
using Microsoft.Win32;

namespace Navpaky.Win32 {
  /// <summary>
  /// What makes an all-users install of Navpaky known to the whole PC: the Installed apps entry,
  /// the shared Start-menu shortcut and the Active Setup sign-in launch (add-machine-wide-install,
  /// design D3).
  /// </summary>
  public sealed class MachineInstall {
    private const string _entryKey = InstallEntryNames.MachineKey;
    private const string _activeSetupKey = @"Microsoft\Active Setup\Installed Components\Navpaky";

    // Never changes: a new version would run the stub again and turn sign-in back on for users who
    // turned it off.
    private const string _activeSetupVersion = "1,0,0,0";

    private readonly RegistryRoot _machine;
    private readonly RegistryRoot _user;
    private readonly string _commonPrograms;
    private readonly string _userPrograms;

    /// <summary>
    /// Initializes a new instance of the <see cref="MachineInstall" /> class.
    /// </summary>
    /// <param name="machine">Where the machine-wide keys go.</param>
    /// <param name="user">Where the current user's keys are.</param>
    /// <param name="commonPrograms">The Start-menu programs folder shared by all users.</param>
    /// <param name="userPrograms">The current user's Start-menu programs folder.</param>
    public MachineInstall(
        RegistryRoot machine, RegistryRoot user, string commonPrograms, string userPrograms) {
      _machine = machine;
      _user = user;
      _commonPrograms = commonPrograms;
      _userPrograms = userPrograms;
    }

    /// <summary>
    /// Gets the folder an all-users install goes into: <c>%ProgramFiles%\Navpaky</c>.
    /// </summary>
    public static string MachineRoot => Path.Join(
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Navpaky");

    /// <summary>
    /// Returns the real keys and folders of this PC and the current user.
    /// </summary>
    /// <returns>The machine install of this PC.</returns>
    public static MachineInstall ForThisPc() {
      return new MachineInstall(
          new RegistryRoot(Registry.LocalMachine, "SOFTWARE"),
          new RegistryRoot(Registry.CurrentUser, "Software"),
          Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms),
          Environment.GetFolderPath(Environment.SpecialFolder.Programs));
    }

    /// <summary>
    /// Returns whether an install root is the all-users one.
    /// </summary>
    /// <param name="root">The install root that holds <c>Update.exe</c>.</param>
    /// <returns><see langword="true" /> for <c>%ProgramFiles%\Navpaky</c>.</returns>
    public static bool IsMachineRoot(string root) {
      return Path.TrimEndingDirectorySeparator(Path.GetFullPath(root))
          .Equals(MachineRoot, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Registers an all-users install: the shared shortcut in place of Velopack's per-user one,
    /// Active Setup, and the Installed apps entry, with fixed display values, in place of the one
    /// Velopack wrote for the current user.
    /// </summary>
    /// <param name="root">The install root.</param>
    /// <param name="version">The installed version.</param>
    /// <param name="signIn">
    /// <see langword="true" /> to turn on launch at sign-in at every user's first sign-in;
    /// <see langword="false" /> to leave it off; <see langword="null" /> to keep Active Setup
    /// exactly as it is, for an install that was already registered.
    /// </param>
    /// <remarks>
    /// The entry comes last: <see cref="IsRegistered" /> takes it to mean that the rest is done.
    /// </remarks>
    public void Register(string root, string version, bool? signIn) {
      DesktopShortcut.Remove(Path.Join(_userPrograms, DesktopShortcut.FileName), root);
      DesktopShortcut.Create(Path.Join(_commonPrograms, DesktopShortcut.FileName), root);
      if (signIn is { } on) {
        SetActiveSetup(root, on);
      }

      WriteEntry(root, version);
    }

    /// <summary>
    /// Returns whether an earlier <see cref="Register" /> for an install root finished. Files
    /// alone don't count: a setup can leave them without registering the install.
    /// </summary>
    /// <param name="root">The install root.</param>
    /// <returns>
    /// <see langword="true" /> if the Installed apps entry names that root; otherwise,
    /// <see langword="false" />.
    /// </returns>
    public bool IsRegistered(string root) {
      using RegistryKey? entry = Open(_machine, _entryKey);
      return IsRoot(entry?.GetValue(InstallEntryNames.Location) as string, root);
    }

    /// <summary>
    /// Returns whether an all-users install is registered and has its files.
    /// </summary>
    /// <param name="root">The install root.</param>
    /// <returns>
    /// <see langword="true" /> if the install can take over from a per-user one, apart from its
    /// manifest and version; otherwise, <see langword="false" />.
    /// </returns>
    public bool IsUsable(string root) {
      return IsRegistered(root) && InstallFiles.AreComplete(root);
    }

    /// <summary>
    /// Returns whether anything of an all-users install is still registered, even if its files are
    /// damaged or its registration never finished. Such an install can be repaired or finished,
    /// and then needs each user's data and sign-in choice.
    /// </summary>
    /// <param name="root">The install root.</param>
    /// <returns>
    /// <see langword="true" /> if its Installed apps entry or its sign-in setup is there;
    /// otherwise, <see langword="false" />.
    /// </returns>
    /// <exception cref="IOException">
    /// Neither check found anything, and at least one could not be made. Other exceptions of
    /// <see cref="RegistryKey" /> mean the same.
    /// </exception>
    public bool IsLeft(string root) {
      // An install one check finds counts, whatever the other one does.
      ExceptionDispatchInfo? failure = null;
      try {
        using RegistryKey? entry = Open(_machine, _entryKey);
        if (entry is not null) {
          // InstallLocation is written last, so an entry without it is a registration that
          // stopped partway, and counts as left to keep the data.
          string? location = InstallEntryNames.Text(entry, InstallEntryNames.Location);
          if (string.IsNullOrEmpty(location) || IsRoot(location, root)) {
            return true;
          }
        }
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException
          or SecurityException) {
        failure = ExceptionDispatchInfo.Capture(e);
      }

      using RegistryKey? setup = Open(_machine, _activeSetupKey);
      if (setup is not null) {
        return true;
      }

      failure?.Throw();
      return false;
    }

    /// <summary>
    /// Marks Active Setup as done for the current user, so it never overrides the sign-in choice
    /// this user already made.
    /// </summary>
    public void MarkActiveSetupDone() {
      using RegistryKey key = Create(_user, _activeSetupKey);
      key.SetValue("Version", _activeSetupVersion);
    }

    /// <summary>
    /// Removes the current user's Active Setup mark, so a later all-users install treats this user
    /// as new. Only for when nothing of an all-users install is left: its setup would run again.
    /// </summary>
    public void ClearActiveSetupMark() {
      Delete(_user, _activeSetupKey);
    }

    /// <summary>
    /// Removes the Installed apps entry, the Active Setup key and the shared shortcut.
    /// </summary>
    /// <param name="root">The install root the shortcut points into.</param>
    public void Unregister(string root) {
      Delete(_machine, _entryKey);
      Delete(_machine, _activeSetupKey);
      DesktopShortcut.Remove(Path.Join(_commonPrograms, DesktopShortcut.FileName), root);
    }

    private static bool IsRoot(string? location, string root) {
      return location is not null
          && Path.TrimEndingDirectorySeparator(location).Equals(
              Path.TrimEndingDirectorySeparator(root), StringComparison.OrdinalIgnoreCase);
    }

    private static RegistryKey Create(RegistryRoot root, string key) {
      return root.Hive.CreateSubKey($@"{root.Software}\{key}");
    }

    private static RegistryKey? Open(RegistryRoot root, string key) {
      return root.Hive.OpenSubKey($@"{root.Software}\{key}");
    }

    private static void Delete(RegistryRoot root, string key) {
      root.Hive.DeleteSubKeyTree($@"{root.Software}\{key}", throwOnMissingSubKey: false);
    }

    private void SetActiveSetup(string root, bool signIn) {
      if (!signIn) {
        Delete(_machine, _activeSetupKey);
        return;
      }

      using RegistryKey key = Create(_machine, _activeSetupKey);
      key.SetValue(string.Empty, "Navpaky");
      key.SetValue("Version", _activeSetupVersion);
      key.SetValue("IsInstalled", 1, RegistryValueKind.DWord);

      // reg.exe, not Navpaky: Active Setup runs the stub before the desktop appears. The value
      // is the one SignInLaunch writes.
      string launcher = Path.Join(root, "Navpaky.exe");
      string stub = @"reg.exe add HKCU\Software\Microsoft\Windows\CurrentVersion\Run /v Navpaky "
          + $"/t REG_SZ /d \"\\\"{launcher}\\\"\" /f";
      key.SetValue("StubPath", stub);
    }

    // Replaces the entry Velopack wrote for the current user. The display values are the ones
    // Velopack takes from our package (release.yml), never that entry's: it can already be the
    // user's own again, whose icon lies in their profile (resolve-duplicate-install, design D9).
    private void WriteEntry(string root, string version) {
      using RegistryKey entry = Create(_machine, _entryKey);
      string app = Path.Join(root, "current", "Navpaky.App.exe");
      entry.SetValue("DisplayName", "Navpaky");
      entry.SetValue("DisplayIcon", app);
      entry.SetValue("Publisher", "Pavlo Yeremenko");
      entry.SetValue("DisplayVersion", version);
      entry.SetValue("UninstallString", $"\"{app}\" --uninstall-all-users");
      entry.SetValue("NoModify", 1, RegistryValueKind.DWord);
      entry.SetValue("NoRepair", 1, RegistryValueKind.DWord);

      Delete(_user, InstallEntryNames.UserKey);

      // Last: IsRegistered reads it.
      entry.SetValue(InstallEntryNames.Location, root);
    }
  }
}
