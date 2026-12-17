using System.ComponentModel;
using System.Globalization;
using System.IO;
using Navpaky.Core;
using Navpaky.Setup.Install;
using Navpaky.Ui;

namespace Navpaky.Setup.Wizard {
  // The install wizard's pages and choices (spec install-wizard, design D3, D4, D7). Every change
  // refreshes every binding: the pages are small and the window shows one at a time.
  internal sealed class WizardViewModel : INotifyPropertyChanged {
    private static readonly Lazy<string> _licence = new(ReadLicence);

    private readonly WizardFolders _folders;
    private readonly RunSetup _runSetup;
    private readonly Action<string> _startApp;
    private readonly IOwnShortcut _shortcut;
    private readonly IRunningCopy _copy;
    private readonly int? _storeLookupFailure;
    private readonly IReadOnlyList<WizardPage> _pages;
    private readonly IReadOnlyList<WizardPage> _updatePages;
    private readonly CultureInfo _windowsCulture = CultureInfo.CurrentUICulture;

    private UiLanguage _language;
    private bool _licenceAccepted;
    private bool _extrasConfirmed;
    private bool _keepsData = true;
    private bool _confirmingFresh;
    private bool _freshConfirmed;
    private FolderCheck _folder;
    private bool _forAllUsers;

    // The per-user folder, kept while all users is chosen so going back restores it.
    private string _ownPick;
    private bool _launchAtSignIn = true;
    private bool _desktopShortcut;
    private SetupPhase _phase;
    private SetupOutcome? _outcome;
    private bool _shortcutLost;

    public WizardViewModel(
        KeptItems? kept,
        WizardFolders folders,
        RunSetup runSetup,
        Action<string> startApp,
        IOwnShortcut shortcut,
        IRunningCopy copy,
        int? storeLookupFailure = null) {
      Kept = kept;
      _storeLookupFailure = storeLookupFailure;
      _folders = folders;
      _runSetup = runSetup;
      _startApp = startApp;
      _shortcut = shortcut;
      _copy = copy;
      _pages = kept is null
          ? [WizardPage.Language, WizardPage.Licence, WizardPage.Folder, WizardPage.Options,
              WizardPage.Installing, WizardPage.Done]
          : [WizardPage.Language, WizardPage.Licence, WizardPage.WelcomeBack, WizardPage.Folder,
              WizardPage.Options, WizardPage.Installing, WizardPage.Done];
      _updatePages = [.. _pages.Where(page => page != WizardPage.Options)];
      _forAllUsers = folders.Existing?.ForAllUsers ?? false;
      _ownPick = InstallLookup.Proposed(
          folders.Existing?.Folder, kept?.Settings?.InstallFolder, folders.DefaultFolder);
      _folder = Check(_forAllUsers ? folders.MachineFolder : _ownPick);
      FreeBytes = folders.Probe.FreeBytes(_folder.Folder);
      Language = kept?.Settings?.UiLanguage ?? UiLanguage.System;
      PresetOptions();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public event EventHandler? Finished;

    public static string LicenceText => _licence.Value;

    // The all-users update applies none of the options (design D2 of
    // update-all-users-beside-own-install).
    public IReadOnlyList<WizardPage> Pages =>
        Mode == InstallMode.AllUsersUpdate ? _updatePages : _pages;

    public WizardPage Page { get; private set; }

    public int StepNumber => Pages.ToList().IndexOf(Page) + 1;

    public int StepCount => Pages.Count;

    public bool CanGoBack => Page is not (WizardPage.Language or WizardPage.Installing
        or WizardPage.Done);

    public bool CanGoNext => Page switch {
      WizardPage.Licence => LicenceAccepted,
      WizardPage.WelcomeBack => !ConfirmingFresh,
      WizardPage.Folder => Folder.Verdict == FolderVerdict.Ok
          && (AllUsersOffered || !ForAllUsers)
          && (Folder.Extras.Count == 0 || ExtrasConfirmed),
      WizardPage.Installing => false,
      _ => true,
    };

    public bool IsInstallStep => Page == WizardPage.Options
        || (Page == WizardPage.Folder && Mode == InstallMode.AllUsersUpdate);

    public UiLanguage Language {
      get {
        return _language;
      }

      set {
        _language = value;
        Localizer.Instance.Use(UiCulture.For(value, _windowsCulture));
        Changed();
      }
    }

    public bool UsesSystemLanguage {
      get => Language == UiLanguage.System;
      set => Pick(value, UiLanguage.System);
    }

    public bool UsesEnglish {
      get => Language == UiLanguage.English;
      set => Pick(value, UiLanguage.English);
    }

    public bool UsesUkrainian {
      get => Language == UiLanguage.Ukrainian;
      set => Pick(value, UiLanguage.Ukrainian);
    }

    public bool LicenceAccepted {
      get => _licenceAccepted;
      set => Set(ref _licenceAccepted, value);
    }

    public KeptItems? Kept { get; }

    public bool KeepsData {
      get {
        return _keepsData;
      }

      set {
        _keepsData = value;
        _freshConfirmed = false;
        if (!value && _forAllUsers && UpdatesAllUsers()) {
          _forAllUsers = false;
          UseFolder(_ownPick);
        }

        PresetOptions();
        Changed();
      }
    }

    public bool StartsFresh {
      get => !KeepsData;
      set => KeepsData = !value;
    }

    public bool ConfirmingFresh => _confirmingFresh;

    public FolderCheck Folder => _folder;

    // An existing install keeps its mode: two installs on one account would both run and update.
    // Beside an older all-users install, the user's own may also update that one, unless Start
    // fresh was chosen: both copies use the same data.
    public bool ModeLocked => _folders.Existing is not null && !UpdateOffered();

    public string? ModeNote {
      get {
        if (!AllUsersOffered) {
          return "FolderModeOneFile";
        }

        if (UpdatesAllUsers()) {
          return UpdateOffered() ? "FolderModeBoth" : "FolderModeFresh";
        }

        if (!ModeLocked) {
          return null;
        }

        return ForAllUsers ? "FolderModeAll" : "FolderModeMine";
      }
    }

    // Design D7 of publish-as-folder: only the one-file wizard runs an elevated step.
    public bool AllUsersOffered => _folders.AllUsersOffered;

    public bool ForAllUsers {
      get {
        return _forAllUsers;
      }

      set {
        if (ModeLocked || value == _forAllUsers || (value && !AllUsersOffered)) {
          return;
        }

        _forAllUsers = value;
        UseFolder(value ? _folders.MachineFolder : _ownPick);
      }
    }

    public InstallMode Mode {
      get {
        if (!ForAllUsers) {
          return InstallMode.JustForMe;
        }

        return UpdatesAllUsers() ? InstallMode.AllUsersUpdate : InstallMode.AllUsers;
      }
    }

    public bool JustForMe {
      get => !ForAllUsers;
      set => ForAllUsers = !value;
    }

    // The user's yes to the setup deleting the folder's extra entries (warn-reinstall-extra-files).
    public bool ExtrasConfirmed {
      get => _extrasConfirmed;
      set => Set(ref _extrasConfirmed, value);
    }

    public string? FolderProblem => Folder.Verdict switch {
      FolderVerdict.Ok => null,
      FolderVerdict.NotEmpty => "FolderNotEmpty",
      FolderVerdict.OverlapsData => "FolderOverlapsData",
      FolderVerdict.NotWritable => "FolderNotWritable",
      _ => "FolderNotEnoughSpace",
    };

    public long NeededBytes => _folders.NeededBytes;

    public long FreeBytes { get; private set; }

    public bool LaunchAtSignIn {
      get => _launchAtSignIn;
      set => Set(ref _launchAtSignIn, value);
    }

    public bool DesktopShortcut {
      get => _desktopShortcut;
      set => Set(ref _desktopShortcut, value);
    }

    // Who the sign-in choice is for, in an all-users install: an update keeps the setup of the
    // other users (design D8 of add-machine-wide-install).
    public string? SignInScope {
      get {
        if (!ForAllUsers) {
          return null;
        }

        return _folders.AllUsersRegistered ? "OptionSignInOnlyMe" : "OptionSignInAllUsers";
      }
    }

    // What the kept settings had, shown as a hint after "Use previous settings"; null otherwise.
    public bool? SignInBefore => Previous()?.LaunchAtSignIn;

    public bool? ShortcutBefore => Previous()?.DesktopShortcut;

    public SetupPhase Phase => _phase;

    public bool Failed => _outcome is not (null or SetupOutcome.Succeeded);

    public bool MayStillRun => _outcome == SetupOutcome.MayStillRun;

    // After the last two, only a new start of the wizard deals with the kept data (design D9 of
    // add-machine-wide-install).
    public bool CanRetry => Failed && _outcome is not (SetupOutcome.MayStillRun
        or SetupOutcome.DataNotRestored or SetupOutcome.BackupLeft);

    public string FailureText => _outcome switch {
      SetupOutcome.MayStillRun => "InstallMayStillRun",
      SetupOutcome.StillRunning => "InstallStillRunning",
      SetupOutcome.NotStarted => "InstallNotStarted",
      SetupOutcome.NotRegistered => "InstallNotRegistered",
      SetupOutcome.DataNotRestored => "InstallDataNotRestored",
      SetupOutcome.BackupLeft => "InstallBackupLeft",
      SetupOutcome.StoreCopyFound => "InstallStoreCopyFound",
      _ => "InstallFailed",
    };

    // Whether the Navpaky the failed run stopped runs again (design D2 of
    // fix-failed-install-restart); null when the run stopped none.
    public string? RestartNote { get; private set; }

    public string? LogPath { get; private set; }

    // A declined UAC prompt runs no setup, so there may be no log to point at.
    public bool HasLog => LogPath is { } log && File.Exists(log);

    public bool StartNow { get; set; } = true;

    public string DoneNote {
      get {
        if (Mode == InstallMode.AllUsersUpdate) {
          return _shortcutLost ? "DoneShortcutNotBack" : "DoneAllUsersUpdated";
        }

        return Kept is not null && KeepsData ? "DoneKeep" : "DoneNew";
      }
    }

    public Task Next() {
      if (!CanGoNext) {
        return Task.CompletedTask;
      }

      if (Page == WizardPage.WelcomeBack && StartsFresh && !_freshConfirmed) {
        _confirmingFresh = true;
        Changed();
        return Task.CompletedTask;
      }

      if (IsInstallStep) {
        return InstallAsync();
      }

      Show(Pages[StepNumber]);
      return Task.CompletedTask;
    }

    public void Back() {
      if (CanGoBack) {
        _confirmingFresh = false;
        Show(Pages[StepNumber - 2]);
      }
    }

    public void CancelFresh() {
      _confirmingFresh = false;
      KeepsData = true;
    }

    public void ConfirmFresh() {
      _confirmingFresh = false;
      _freshConfirmed = true;
      Show(WizardPage.Folder);
    }

    public void Pick(string folder) {
      if (!Folder.Locked) {
        _ownPick = folder;
        UseFolder(folder);
      }
    }

    public Task Retry() {
      return CanRetry ? InstallAsync() : Task.CompletedTask;
    }

    public void Finish() {
      if (StartNow) {
        _startApp(Path.Join(Folder.Folder, "Navpaky.exe"));
      }

      Finished?.Invoke(this, EventArgs.Empty);
    }

    // The GPL, then the fonts' licences.
    private static string ReadLicence() {
      string[] names = ["LICENSE", "OFL-Inter.txt", "OFL-GruntGrotesk.txt"];
      return string.Join(Environment.NewLine + Environment.NewLine, names.Select(name => {
        using Stream stream = typeof(WizardViewModel).Assembly
            .GetManifestResourceStream($"Navpaky.Setup.{name}")!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
      }));
    }

    private static void TryDelete(string file) {
      try {
        File.Delete(file);
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
        System.Diagnostics.Trace.WriteLine($"Hand-off file not deleted: {e.GetType().Name}");
      }
    }

    private async Task InstallAsync() {
      var attempt = Guid.NewGuid();
      LogPath = ForAllUsers
          ? MachineSetup.LogOf(Path.GetTempPath(), attempt)
          : Path.Join(Path.GetTempPath(), $"NavpakySetup-{attempt:N}.log");
      _outcome = null;
      RestartNote = null;
      _phase = SetupPhase.Copying;
      Show(WizardPage.Installing);

      // Nothing has started or been written yet, and the backup stays as it is: a later start
      // could otherwise put it back over newer data.
      if (FreshBackups.AnyLeft(_folders.Data)) {
        _outcome = SetupOutcome.BackupLeft;
        Changed();
        return;
      }

      InstallChoices choices = Choices(attempt);
      InstallMode mode = Mode;
      string? ownRoot = mode == InstallMode.AllUsersUpdate ? _folders.Existing?.Folder : null;
      bool hadShortcut = ownRoot is not null && _shortcut.Starts(ownRoot);
      string root = Folder.Folder;
      bool ran = _copy.Runs(root);
      SetupOutcome outcome;
      try {
        var progress = new Progress<SetupPhase>(phase => {
          _phase = phase;
          Changed();
        });
        outcome = await _runSetup(choices, mode, LogPath, progress);
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException
          or System.ComponentModel.Win32Exception) {
        outcome = SetupOutcome.Failed;
      }

      // For all users the elevated step looks again and logs into its own folder, which this
      // unelevated process can't write.
      if (!ForAllUsers && _storeLookupFailure is { } code) {
        SetupLog.Note(LogPath, SetupLog.StoreLookupFailed(code));
      }

      // Design D6: Velopack's setup can replace the user's own shortcut with the shared one.
      _shortcutLost = false;
      if (ownRoot is not null && hadShortcut && !_shortcut.Starts(ownRoot)) {
        _shortcutLost = !_shortcut.PutBack(ownRoot);
      }

      if (mode == InstallMode.AllUsersUpdate) {
        StartNow = false;
      }

      Settle(choices, outcome);
      if (ran) {
        StartAgainIfStopped(root);
      }
    }

    // Design D2 of fix-failed-install-restart: only after a failure that leaves no setup running
    // and the data in place.
    private void StartAgainIfStopped(string root) {
      if (_outcome is SetupOutcome.Succeeded or SetupOutcome.MayStillRun
          or SetupOutcome.DataNotRestored || _copy.Runs(root)) {
        return;
      }

      RestartNote = _copy.Start(root) ? "InstallRestarted" : "InstallNotRestarted";
      Changed();
    }

    // Design D4: the Start-fresh backup goes only after a confirmed install and comes back after
    // a failed one. A setup that may still run keeps everything; the next wizard start restores.
    // So does one whose data could not be put back now (design D9 of add-machine-wide-install).
    // A backup that could not be deleted keeps the acknowledgement, so the next start deletes it
    // rather than putting it back.
    private void Settle(InstallChoices choices, SetupOutcome outcome) {
      DataFolderPair data = _folders.Data;
      bool settled = true;
      try {
        if (outcome == SetupOutcome.Succeeded) {
          FreshBackups.Discard(data, choices.Attempt);
        } else if (outcome != SetupOutcome.MayStillRun) {
          // The hook may have left it before the install failed. If putting the data back fails,
          // the next start must not take it for a complete install and delete the backup.
          TryDelete(Path.Join(data.Local, choices.AcknowledgementName));
          FreshBackups.Restore(data, choices.Attempt);
        }
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
        settled = false;
        outcome = outcome == SetupOutcome.Succeeded ? outcome : SetupOutcome.DataNotRestored;
      }

      if (outcome != SetupOutcome.MayStillRun) {
        TryDelete(Path.Join(data.Local, InstallChoices.FileName));
        if (settled) {
          TryDelete(Path.Join(data.Local, choices.AcknowledgementName));
        }
      }

      _outcome = outcome;
      if (outcome == SetupOutcome.Succeeded) {
        Show(WizardPage.Done);
      } else {
        Changed();
      }
    }

    private InstallChoices Choices(Guid attempt) {
      KeptData data = KeptData.New;
      if (Kept is not null) {
        data = KeepsData ? KeptData.Keep : KeptData.Fresh;
      }

      return new InstallChoices(
          attempt, Language, LaunchAtSignIn, DesktopShortcut, data, Folder.Folder);
    }

    private FolderCheck Check(string pick) {
      // The all-users update goes into the all-users folder, not into the user's own install.
      return InstallTarget.Check(
          pick,
          _forAllUsers && UpdatesAllUsers() ? null : _folders.Existing?.Folder,
          _folders.Data,
          _folders.NeededBytes,
          _folders.Probe,
          _forAllUsers);
    }

    private void UseFolder(string pick) {
      _folder = Check(pick);
      _extrasConfirmed = false;
      FreeBytes = _folders.Probe.FreeBytes(_folder.Folder);
      Changed();
    }

    // The kept settings preset the options after "Use previous settings"; the defaults otherwise.
    private void PresetOptions() {
      _launchAtSignIn = Previous()?.LaunchAtSignIn ?? true;
      _desktopShortcut = Previous()?.DesktopShortcut ?? false;
    }

    private bool UpdatesAllUsers() {
      return _folders.UpdatesAllUsers && AllUsersOffered;
    }

    private bool UpdateOffered() {
      return UpdatesAllUsers() && !(Kept is not null && StartsFresh);
    }

    private Settings? Previous() {
      return KeepsData ? Kept?.Settings : null;
    }

    private void Pick(bool chosen, UiLanguage language) {
      if (chosen) {
        Language = language;
      }
    }

    private void Show(WizardPage page) {
      Page = page;
      Changed();
    }

    private void Set(ref bool field, bool value) {
      field = value;
      Changed();
    }

    private void Changed() {
      PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
    }
  }
}
