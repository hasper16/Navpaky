# Tasks

## 1. Machine registration (design D3)

- [x] 1.1 Test first: `MachineInstall` under a test root in HKCU. It creates or replaces the entry with the version, location, elevating `UninstallString`, `NoModify` and `NoRepair`, copies the display values from Velopack's per-user entry, and deletes that entry. It writes or deletes the Active Setup key by the sign-in flag, with the `reg.exe` stub. `MarkActiveSetupDone` writes the per-user version. `Unregister` removes the entry and the key. `IsMachineRoot` holds for `%ProgramFiles%\Navpaky` in any case and not for a per-user folder. Verify: `dotnet test tests/Navpaky.Win32.Tests --filter MachineInstall`.
- [x] 1.2 Test first: the shared shortcut. `MachineInstall` replaces a per-user Start-menu link that points into the root with a link in a given common folder, and `Unregister` deletes the common one. Both use temporary folders in the test. Verify: `dotnet test tests/Navpaky.Win32.Tests --filter MachineInstall`.

## 2. Close in every session (design D6)

- [x] 2.1 Test first: `CloseSignal`. `IsRaised` is false with no event, and true for an event created by `Raise` in the test, which runs elevated in CI and as a plain user locally. The owner check rejects an event whose owner is the current non-administrator user. Pass the event name in, so tests don't use the real one. Verify: `dotnet test tests/Navpaky.Win32.Tests --filter CloseSignal`.
- [x] 2.2 `App` polls the signal every 2 s when started from a machine root and calls `Shutdown()`. Test first through `CloseSignal` with an injected name and a short timer. Verify: `dotnet test tests/Navpaky.App.Tests --filter CloseForUpdate`.
- [x] 2.3 Test first: the close request is a volatile registry key with a deadline (design D6) instead of the event. Tests pass their own key. Cover:
  - a missing, malformed, expired or too distant deadline, and the limits;
  - the owner and access list of the key and its parent, and a key that can't be read;
  - raising, reading back, ending it once or twice, a leftover key with other permissions, and a newer request that ending the older one keeps.

  Remove the event code. Verify: `dotnet test tests/Navpaky.Win32.Tests --filter CloseSignal`; the tests that raise a request need an elevated run (CI).
- [x] 2.4 Test first: when raising fails, the uninstall from Installed apps stops and starts nothing and says it could not start; the hooks still stop the others. Verify: `dotnet test tests/Navpaky.App.Tests --filter "MachineHooks|AllUsersUninstall"`.

## 3. App hooks for machine mode (design D4, D5)

- [x] 3.1 Test first: `MachineHooks`, with fakes for registration, signal and processes. After update, it re-registers with the hook's version. Before update, it raises the signal, waits, and stops the processes left under the root, not others. Before uninstall, it closes them and unregisters. Per-user roots do nothing. Wire them into `Program.Main` with `SetAutoApplyOnStartup(!machine)`. Verify: `dotnet test tests/Navpaky.App.Tests --filter MachineHooks` and `dotnet build -c Release` with no warnings.
- [x] 3.2 Test first: in machine mode, `InstallHook` marks Active Setup done for the current user, and not in per-user mode. Verify: `dotnet test tests/Navpaky.App.Tests --filter InstallHook`.
- [x] 3.3 Test first: `--uninstall-all-users`. Unelevated, it asks to re-start itself elevated with the same argument. Elevated, it starts `<root>\Update.exe --uninstall` without waiting. Both through a fake starter. Verify: `dotnet test tests/Navpaky.App.Tests --filter AllUsersUninstall`.

- [x] 3.4 Test first: `CloseOthers` returns whether every other Navpaky exited. If one didn't, or closing throws, the elevated `--uninstall-all-users` doesn't start `Update.exe`, shows the matching message (English and Ukrainian) and returns 1. The uninstall hook still unregisters. Verify: `dotnet test tests/Navpaky.App.Tests --filter "MachineHooks|AllUsersUninstall"` and `dotnet build -c Release` with no warnings.

## 4. Wizard mode and folder (design D1, D7)

- [x] 4.1 Test first: `InstallLookup.Existing` reports an HKLM entry as an all-users install and an HKCU one as per-user. `InstallTarget.Check` for all users accepts an unwritable empty `%ProgramFiles%\Navpaky` and still refuses a non-empty foreign one. Verify: `dotnet test tests/Navpaky.Setup.Tests --filter "InstallLookup|InstallTarget"`.
- [x] 4.2 Test first: `WizardViewModel.ForAllUsers`:
  - switches the folder and locks it;
  - switching back restores the per-user proposal;
  - an existing per-user install disables all users;
  - an existing machine install forces it.

  Verify: `dotnet test tests/Navpaky.Setup.Tests --filter WizardViewModel`.
- [x] 4.3 Add the two radio buttons, the warning and the reasons to the Folder page, with English and Ukrainian texts. The window test checks that the warning shows only for all users. Verify: `dotnet test tests/Navpaky.Setup.Tests --filter WizardWindow`.

## 5. Elevated setup (design D2, D5)

- [x] 5.1 Test first: `SetupRunner` for all users starts the wizard's own exe through the elevating launcher, with only `--all-users-setup <attempt> <on|off>`. It polls the derived log path and maps a declined prompt (`Win32Exception` 1223) to Failed. `RunHookAgain` reads the version from `current\sq.version`. Verify: `dotnet test tests/Navpaky.Setup.Tests --filter SetupRunner`.
- [x] 5.2 Test first: `MachineSetup`:
  - refuses unelevated;
  - refuses an existing work folder;
  - runs the setup with the derived arguments;
  - registers on exit 0 only;
  - deletes the extracted setup.

  Test it with fakes for elevation, launcher and registration. Add the `Program.Main` entry point that runs it before WPF. Verify: `dotnet test tests/Navpaky.Setup.Tests --filter MachineSetup` and a Release build.

- [x] 5.3 Move `OtherSessions`, `IOtherSessions` and the shared close steps to `Navpaky.Win32` (`SessionCloser`), with their tests and no change in behaviour. The hooks stay in the app. Verify: `dotnet test tests/Navpaky.Win32.Tests --filter SessionCloser` and `dotnet test tests/Navpaky.App.Tests --filter "MachineHooks|AllUsersUninstall"`.
- [x] 5.4 Test first: `MachineSetup` closes every Navpaky before it starts the setup (design D2).
  - Unelevated, or when the setup can't be extracted, it closes nobody.
  - If one still runs, or closing fails, it starts and registers nothing, leaves no work folder, and returns 3 or 4.
  - `SetupRunner` maps both codes. The wizard shows the matching message in English and Ukrainian, offers Retry and puts kept data back.

  Verify: `dotnet test tests/Navpaky.Setup.Tests --filter "MachineSetup|SetupRunner|WizardViewModel|WizardWindow"` and a Release build with no warnings.

## 6. Updates through the wizard (design D8)

- [x] 6.1 Test first: `AllUsersUpdates` reports a newer version without downloading it, and the same or a lower one as up to date; a failed check is reported. Its restart does nothing. The scheduler keeps the offer, and the tray item opens the releases page without a check or a restart. Add the tray label (English and Ukrainian) and use the service for the machine root. Per-user tests pass unchanged. Verify: `dotnet test tests/Navpaky.App.Tests --filter "Updates|TrayViewModel"`.
- [x] 6.2 Remove the machine-mode update hooks and the code only they used. Keep the uninstall hook and `SetAutoApplyOnStartup(!machine)`. Verify: `dotnet test tests/Navpaky.App.Tests --filter MachineHooks` and a Release build with no warnings.
- [x] 6.3 Test first: `MachineInstall` writes the Installed apps entry last and its `InstallLocation` last, `IsRegistered` compares it with the root, and `Register` can keep Active Setup as it is, on or off. `MachineSetup` checks this before the setup starts. A retry after an unfinished first install sets up Active Setup, and a failed registration is a failed install. Verify: `dotnet test tests/Navpaky.Win32.Tests --filter MachineInstall` and `dotnet test tests/Navpaky.Setup.Tests --filter MachineSetup`.
- [x] 6.4 Test first: the Options hint says that the sign-in choice applies only to this account when the all-users install is registered, and the Folder page says that updates go through the wizard (English and Ukrainian). Verify: `dotnet test tests/Navpaky.Setup.Tests --filter WizardWindow`.
- [x] 6.5 Test first (CodeRabbit on 8872e3f): each close request is its own value, so ending one keeps the others, also when they have the same deadline; and `InstallLocation` is written after Velopack's per-user entry is deleted. Verify: `dotnet test tests/Navpaky.Win32.Tests --filter "CloseSignal|MachineInstall"`; the tests that raise a request need an elevated run (CI).
- [x] 6.6 Test first: if `Setup.exe` succeeds but reading the version or registering fails, whatever the error, `MachineSetup` returns 5 and the outcome is `NotRegistered`.
  - The wizard shows its message (English and Ukrainian), offers Retry, and never runs the hook again, shows Done or starts Navpaky.
  - Earlier failures keep their codes. A Retry registers a first install and an update.
  - A failed attempt's acknowledgement is deleted before the kept data is put back.

  Verify: `dotnet test tests/Navpaky.Setup.Tests --filter "MachineSetup|SetupRunner|WizardViewModel|WizardWindow"` and a Release build with no warnings.
- [x] 6.7 Test first, with real child processes: `OtherSessions` finds a process under the root that has loaded nothing yet, waits for it and stops it, and leaves one in a folder whose name only starts like the root alone. It reads the path through `ProcessFacts`, whose current callers don't change. Verify: `dotnet test tests/Navpaky.Win32.Tests --filter "OtherSessions|SessionCloser|ForegroundApps|AppIdentity"`.
- [x] 6.8 Test first (design D9):
  - Restoring after a partial failure puts every file back, and the local backup moves as a whole.
  - A failed restore after any failed install gives `DataNotRestored`: its message (English and Ukrainian), only Close, and no hand-off file. A setup that may still run keeps its own outcome.
  - A backup left next to either folder, with or without an acknowledgement, or a failed check, gives `BackupLeft`: its message, only Close, nothing started or written, and the backup unchanged. A Retry after the data was put back still works.

  Verify: `dotnet test tests/Navpaky.Setup.Tests --filter "FreshBackups|WizardViewModel|WizardWindow"` and a Release build with no warnings.
- [x] 6.9 Test first (design D9): `InstallHook` moves the local folder aside with one rename and writes the hand-off file again.
  - A locked file leaves every original in place and gives no acknowledgement; a rerun moves only the local folder.
  - A run stopped before the new hand-off file leads to no acknowledgement. A normal rerun keeps the first backup.
  - `FreshBackups` puts everything back from each of these states and removes that attempt's hand-off file, also at start-up. It keeps another attempt's, and a failed deletion doesn't fail the restore.

  The hook and the restore are in two programs, so each side is tested on the state the other leaves. Verify: `dotnet test tests/Navpaky.App.Tests --filter InstallHook`, `dotnet test tests/Navpaky.Setup.Tests --filter "FreshBackups|WizardViewModel"` and a Release build with no warnings.
- [x] 6.10 Test first (CodeRabbit on 4a84df1): when the install hook that the wizard runs again can't be stopped, `SetupRunner` reports `MayStillRun` in both modes. If the acknowledgement is there, the install still succeeds; if the hook stops without one, it fails as before. Verify: `dotnet test tests/Navpaky.Setup.Tests --filter SetupRunner`.

## 7. Checks and docs

- [x] 7.1 Run in the NavpakyLab VM from checkpoint `staged`, with a wizard and 0.1.0 → 0.2.0 feed built from this branch:
  - an admin installs for all users: one UAC prompt naming the wizard; HKLM entry, no HKCU entry, shared link, Active Setup;
  - NavpakyTest signs in: autostart and Welcome; turns autostart off with no prompt;
  - a pending update at start: no prompt;
  - "Restart to update" as the admin while NavpakyTest runs Navpaky: the update is applied, NavpakyTest's Navpaky closed, HKLM version bumped, no HKCU entry;
  - uninstall from Installed apps: prompt names Navpaky; files, entry, link and Active Setup gone.

  Steps the owner must do (a NavpakyTest sign-in) go through the orchestrator. Verify: evidence in the private lab evidence folder, summarised in the shared notes and the PR.

  2026-11-25: pass, through PowerShell Direct, from `test-session`:
  - the wizard's all-users page and a declined prompt;
  - the elevated install;
  - the Active Setup stub;
  - a pending update at start;
  - an update while NavpakyTest's Navpaky ran;
  - a declined and an approved uninstall.

  The parts that need a sign-in or an administrator's approval also ran the same day, in the VM with owner-approved empty-password lab accounts, and passed. They are recorded in `deferred-by-hand.md`: the standard user's install through another administrator's consent, a second user's first sign-in, the tray update with two users signed in, and the uninstall from Installed apps. The declined update prompt passed on 2026-11-29 (23ddb36). The uninstall while another user's Navpaky runs failed the same day: Velopack killed the uninstalling user's Navpaky before the hook, and its unsaved data was lost. 677c31c fixes it, and the check passed with that build on 2026-11-30, with unsaved words in both sessions. A new user's first sign-in after the uninstall passed the same day. These update checks used the in-app update, which D8 replaces.
- [x] 7.2 Add an "All-users install" section to `docs/manual-tests/deferred-by-hand.md`: an over-the-shoulder password install by a standard user, and a declined UAC at Install, at update and at uninstall. Verify: the section exists.
- [x] 7.3 Run the ponytail review of the branch and the `security-audit` review in guidance mode. Areas: installer, elevation, process execution. Record it in the PR body and fix or defer each finding. Verify: the PR body has the `## Security review` section with the reviewed commit.

- [x] 7.4 Run these in the VM on the final build, with process times and exit codes logged:
  - an update through the wizard, 0.1.0 to 0.2.0, with unsaved data in two sessions;
  - the same update from an install with sign-in off, with the wizard's option on: Active Setup stays absent;
  - a reinstall of 0.2.0 with unsaved data in two sessions;
  - the same reinstall with one Navpaky suspended;
  - a declined wizard prompt;
  - the tray item of an all-users install, as a standard user;
  - the close request, as a standard user;
  - the uninstall with unsaved data in two sessions, the order-only check and the first sign-in after the uninstall (first passed on 677c31c);
  - a "Just for me" update from the tray.

  Verify: evidence in the private lab evidence folder, results in `deferred-by-hand.md`.

  2026-11-30: these ran on acb1e5c, the last code change, and all passed except the tray item, which passed in the 2026-12-01 rerun below. Its 2026-11-30 process watch polled and could miss short processes, so it doesn't show that no `Update.exe` or `consent.exe` ran. Edge's first-run screen covered the releases page, so only its address was confirmed. Before the runs that followed the tray check, the VM's network adapter was disconnected, because Edge's own update was filling the host's disk. It was connected again afterwards.

  2026-12-01, on acb1e5c, with the adapter disconnected for this run only:
  - **Tray item: passed.** The control was first defined as run C's event trace. That trace recorded the launcher's `Update.exe`, but not its command line: the process had already ended. The kernel trace, which records each command line with the start, was added before the control ran and lost no events. It recorded `Update.exe start --`, and so did the native watcher. The owner accepted the kernel trace as the control on 2026-12-01, after the results were known. Between them, the sources recorded no unexpected `Update.exe`, and neither trace recorded `consent.exe`. The only `Update.exe` start allowed is the launcher's `Update.exe start --`, and only on a launcher start.
  - **Close request with Navpaky running and no active request: passed.**

## Workflow follow-up

- Archive the change on `chore/archive-add-machine-wide-install` after the PR is merged.
