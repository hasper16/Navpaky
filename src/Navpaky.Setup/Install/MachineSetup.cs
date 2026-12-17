using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using Navpaky.Core;
using Navpaky.Win32;
using Navpaky.Win32.Store;

namespace Navpaky.Setup.Install {
  // The wizard started elevated for an all-users install (design D2 of add-machine-wide-install).
  // Only an attempt id, a flag and, for an update, a failed lookup code that only reaches the log
  // come from the unelevated side: the setup, its folder, its log and the target are all derived
  // here, so a standard user whose administrator typed a password can't steer an elevated write
  // or start.
  internal sealed class MachineSetup {
    public const string Argument = "--all-users-setup";

    // The elevated step could not confirm that the setup it stopped is gone (design D2): the
    // wizard then offers no Retry, as for a per-user setup that may still run.
    public const int MayStillRunExitCode = 2;

    // Nothing was changed: a Navpaky is still running, or closing it failed.
    public const int StillRunningExitCode = 3;
    public const int NotStartedExitCode = 4;

    // The setup succeeded, so the new files are in place, but the install isn't registered.
    public const int NotRegisteredExitCode = 5;

    // Only updating an older all-users install was asked, and it is no longer registered or
    // older (design D4 of update-all-users-beside-own-install). Nothing was installed.
    public const int NotOlderExitCode = 6;

    // A user of this PC has the Microsoft Store copy, and Navpaky has one installed copy per user
    // (spec install-wizard, "All-users install and other users' Store copies"). Nothing changed.
    public const int StoreCopyExitCode = 7;

    private const string _update = "update";

    private readonly bool _elevated;
    private readonly Func<string, SetupFile> _prepareSetup;
    private readonly ISetupLauncher _launcher;
    private readonly Action<string, string, bool?> _register;
    private readonly Func<bool> _closeOthers;
    private readonly string _machineRoot;
    private readonly string _tempRoot;

    // register gets the install root, the installed version and the sign-in choice for every user,
    // null to keep the sign-in setup as it is; closeOthers
    // says whether every Navpaky under that root exited.
    public MachineSetup(
        bool elevated,
        Func<string, SetupFile> prepareSetup,
        ISetupLauncher launcher,
        Action<string, string, bool?> register,
        Func<bool> closeOthers,
        string machineRoot,
        string tempRoot) {
      _elevated = elevated;
      _prepareSetup = prepareSetup;
      _launcher = launcher;
      _register = register;
      _closeOthers = closeOthers;
      _machineRoot = machineRoot;
      _tempRoot = tempRoot;
    }

    // The same limit the unelevated wizard gives the whole setup.
    public TimeSpan Timeout { get; init; } = TimeSpan.FromMinutes(5);

    public TimeSpan KillWait { get; init; } = TimeSpan.FromSeconds(30);

    // Whether the all-users install is already registered, which an update must keep as it is.
    public required Func<bool> IsRegistered { get; init; }

    // Creates the work folder so that only administrators can write to it, or says it couldn't;
    // tests replace it, since they run unelevated.
    public Func<string, bool> CreateWorkFolder { get; init; } = AdminFolder.TryCreate;

    // The version this wizard installs; tests replace it.
    public string OwnVersion { get; init; } = SetupVersion.Own;

    // Every user's packages, which only an administrator may list; tests replace it.
    public Func<StorePackageLookup> FindStoreCopy { get; init; } = StorePackages.ForAllUsers;

    public static string[] Arguments(Guid attempt, bool signIn) {
      return [Argument, attempt.ToString("N"), signIn ? "on" : "off"];
    }

    // An update doesn't look again, so the wizard's own failed lookup code goes to its log
    // (design D6 of close-release-followups).
    public static string[] UpdateArguments(Guid attempt, int? storeLookupFailure) {
      string[] args = [Argument, attempt.ToString("N"), _update];
      return storeLookupFailure is { } code
          ? [.. args, code.ToString(CultureInfo.InvariantCulture)]
          : args;
    }

    // SignIn is null when only an older all-users install may be updated.
    public static (Guid Attempt, bool? SignIn, int? StoreLookupFailure)? Parse(
        IReadOnlyList<string> args) {
      int? failure = null;
      if (args is [Argument, _, _update, var code]) {
        if (!int.TryParse(
            code, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int parsed)) {
          return null;
        }

        failure = parsed;
        args = args.Take(3).ToArray();
      }

      if (args is not [Argument, var id, var mode] || mode is not ("on" or "off" or _update)
          || !Guid.TryParseExact(id, "N", out Guid attempt)) {
        return null;
      }

      return (attempt, mode == _update ? null : mode == "on", failure);
    }

    // Where the elevated wizard keeps the setup and its log: the elevated account's own temp
    // folder, which the wizard can read for progress when that account is the same user.
    public static string WorkFolder(string tempRoot, Guid attempt) {
      return Path.Join(tempRoot, $"navpaky-setup-{attempt:N}");
    }

    public static string LogOf(string tempRoot, Guid attempt) {
      return Path.Join(WorkFolder(tempRoot, attempt), "setup.log");
    }

    // signIn null: only update an older all-users install, with the sign-in setup as it is.
    public async Task<int> RunAsync(Guid attempt, bool? signIn, int? storeLookupFailure = null) {
      string work = WorkFolder(_tempRoot, attempt);

      // A folder that is already there could be someone else's.
      if (!_elevated || Directory.Exists(work)) {
        return 1;
      }

      StorePackageLookup lookup = LookUp(signIn, storeLookupFailure);
      if (lookup is StorePackageLookup.Found) {
        return StoreCopyExitCode;
      }

      bool workCreated = false;

      SetupFile? payload = null;
      try {
        // With the same account elevated, its unelevated programs can write to its temp folder
        // and could swap the setup before it starts.
        if (!CreateWorkFolder(work)) {
          return 1;
        }

        workCreated = true;

        payload = _prepareSetup(work);

        // Design D7 of publish-as-folder: a setup in place sits in a folder the user can change.
        if (!payload.Value.IsCopy) {
          return 1;
        }

        // Decided before the setup changes anything. The wizard's sign-in choice comes from the
        // settings of whoever runs it, so an update must not apply it to every user.
        bool? signInForAll = IsRegistered() ? null : signIn;

        // Velopack's setup kills every Navpaky it finds before any hook runs, so they close, and
        // save, first. Nothing has changed yet; the copy and the work folder are deleted below.
        if (WhyNotClosed() is { } exitCode) {
          return exitCode;
        }

        // Checked as late as possible and never taken from the unelevated side, so no wizard
        // downgrades the install this way.
        if (signIn is null && !(IsRegistered() && PackageVersions.IsOlder(
            PackageManifest.Read(_machineRoot)?.Version, OwnVersion))) {
          return NotOlderExitCode;
        }

        return await RunSetupAsync(payload.Value, attempt, signInForAll).ConfigureAwait(false);
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException
          or Win32Exception or System.Security.SecurityException
          or System.Runtime.InteropServices.COMException) {
        Trace.WriteLine($"All-users setup failed: {e.GetType().Name}");
        return 1;
      } finally {
        // A failed lookup installs as before and leaves its code in the attempt's own log,
        // inside the folder this run made.
        if (workCreated && lookup is StorePackageLookup.Failed failed) {
          SetupLog.Note(LogOf(_tempRoot, attempt), SetupLog.StoreLookupFailed(failed.Code));
        }

        if (payload is { } file) {
          DeleteWork(file, work);
        }
      }
    }

    private static void DeleteWork(SetupFile payload, string work) {
      // The folder wizard's own setup stays: only a copy made for this attempt goes.
      if (payload.IsCopy) {
        TryDelete(() => File.Delete(payload.Path));
      }

      // Fails when the setup left its log, which the failure message names.
      TryDelete(() => Directory.Delete(work));
    }

    private static void TryDelete(Action delete) {
      try {
        delete();
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
        Trace.WriteLine($"Setup work file or folder not deleted: {e.GetType().Name}");
      }
    }

    // After any error, no one knows what is still running, so the setup may not start.
    private int? WhyNotClosed() {
      try {
        return _closeOthers() ? null : StillRunningExitCode;
      } catch (Exception e) {
        Trace.WriteLine($"All-users setup could not close Navpaky: {e.GetType().Name}");
        return NotStartedExitCode;
      }
    }

    // The new files are in place, so after any error here the wizard must not say that nothing
    // changed.
    private int Register(bool? signInForAll) {
      try {
        if (PackageManifest.Read(_machineRoot)?.Version is { } version) {
          _register(_machineRoot, version, signInForAll);
          return 0;
        }
      } catch (Exception e) {
        Trace.WriteLine($"All-users install not registered: {e.GetType().Name}");
      }

      return NotRegisteredExitCode;
    }

    // Kill returns before the process is gone, and may fail; only a confirmed exit allows Retry.
    private async Task<int> Stop(ISetupProcess setup) {
      try {
        setup.KillTree();
      } catch (Exception e) when (e is Win32Exception or AggregateException
          or InvalidOperationException) {
        Trace.WriteLine($"All-users setup not stopped: {e.GetType().Name}");
      }

      return await setup.WaitForExitAsync(KillWait).ConfigureAwait(false) ? 1 : MayStillRunExitCode;
    }

    private async Task<int> RunSetupAsync(SetupFile payload, Guid attempt, bool? signInForAll) {
      using ISetupProcess setup = _launcher.Start(
          payload.Path,
          ["--silent", "--log", LogOf(_tempRoot, attempt), "--installto", _machineRoot]);
      if (!await setup.WaitForExitAsync(Timeout).ConfigureAwait(false)) {
        return await Stop(setup).ConfigureAwait(false);
      }

      return setup.ExitCode == 0 ? Register(signInForAll) : 1;
    }

    // An update keeps the all-users install that is already there, so it doesn't look; the
    // wizard's own failed lookup is logged instead.
    private StorePackageLookup LookUp(bool? signIn, int? storeLookupFailure) {
      if (signIn is not null) {
        return FindStoreCopy();
      }

      return storeLookupFailure is { } code
          ? new StorePackageLookup.Failed(code)
          : new StorePackageLookup.None();
    }
  }
}
