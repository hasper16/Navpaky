# Design

## Context

See proposal.md for why.

The wizard (`src/Navpaky.Setup`) runs unelevated. `SetupRunner` writes the hand-off file `install-choices.json` into the user's `%LOCALAPPDATA%\Navpaky`, extracts Velopack's `Setup.exe` from its own resources and runs `Setup.exe --silent --log <log> --installto <folder>`. It counts the install as successful when the setup exits 0 and the install hook (`Navpaky.App.exe --veloapp-install`, `InstallHook`) has written the acknowledgement. When the acknowledgement is missing, it runs the hook once more itself.

The 2026-11-24 live run in the NavpakyLab VM (notes `install-wizard-hyperv-run.md`) installed Velopack 1.2.161 elevated into `C:\Program Files\Navpaky` and found:

1. Velopack writes the Installed apps entry into the approving administrator's HKCU, and its `UninstallString` runs `Update.exe --uninstall` unelevated. That uninstall exits 0 and leaves every file.
2. The Start-menu shortcut goes into that administrator's profile only.
3. A standard user can't turn off an HKLM Run entry without an administrator's password.
4. With a pending update, Velopack applies it when the app starts (`autoApply: True`), which raises a UAC or credential prompt at every start and sign-in.
5. An update fails ("one or more running processes prevented it") while another user's Navpaky runs.
6. Every update re-creates the HKCU entry in the approving administrator's profile and leaves the HKLM version stale.

Velopack 1.2.161 source, read at tag `1.2.161`:
- `install.rs`: shortcuts, then the install hook, **then** `write_uninstall_entry`. A hook can't remove the HKCU entry of the install it runs in.
- `apply_windows_impl.rs`: an unwritable root re-launches `Update.exe apply` as administrator. The elevated child runs `--veloapp-obsolete` (old version, 15 s), force-stops the package, swaps `current`, runs `update_uninstall_entry`, **then** `--veloapp-updated` (new version, 15 s), then refreshes shortcuts. Both hooks run elevated, as the approving administrator, and the updated hook runs after the HKCU entry is rewritten.
- `SetAutoApplyOnStartup(bool)` exists on `VelopackApp` in the 1.2.161 package (checked in its XML docs; ctx7 `/velopack/velopack.docs` describes it).

## Goals / Non-Goals

**Goals:**
- One elevation for the install, an elevating uninstall that names Navpaky, and updates that don't break while two users are signed in.
- No elevated code path that runs or writes something at a path the unelevated user controls.

**Non-Goals:**
- Silent all-users installs for IT (`--all-users` switches, Intune, GPO): roadmap item C3.
- Moving an existing per-user install to all users in place, or the reverse.
- Updating an all-users install inside the app (owner decision, 2026-11-30: through the wizard, D8). There is no updater of our own.
- Restarting other users' Navpaky after an update. They get it back at their next sign-in, or by starting it.
- Removing other users' data or sign-in entries on uninstall.
- Removing the single-file `%TEMP%` extraction (roadmap V2), see Risks.

## Decisions

### D1. Mode on the Folder page
The Folder page gets two radio buttons above the folder: "Just for me" (default) and "For all users". No new page: the mode decides the folder, so it belongs there.

`WizardViewModel.ForAllUsers` switches `Folder` between the per-user check and the fixed `%ProgramFiles%\Navpaky` (`Environment.SpecialFolder.ProgramFiles`), and resets the extras confirmation.

`InstallTarget.Check` gains a `forAllUsers` flag. It skips the writability check (D2 does the writing) and keeps the overlap, non-empty, extras and space checks.

An existing install fixes the mode (`InstallLookup.Existing` returns the folder and whether its entry is in HKLM). `UninstallEntry` reads HKCU first, then HKLM; key `navpaky-app` in both.

*Alternative:* a separate mode page. It adds a step to every install, while most users take the default.

### D2. The elevated wizard
For all users, `SetupRunner` doesn't extract or start `Setup.exe` itself. It starts its own executable through `ShellExecuteEx` with the `runas` verb (`ProcessSetupLauncher(elevate: true)`: `UseShellExecute = true`, `Verb = "runas"`), with the arguments:

```
--all-users-setup <attempt:N> <sign-in: on|off>
```

The UAC prompt names the signed Navpaky wizard.

The wizard's entry point moves to a `Program.Main` (`StartupObject`) that checks for `--all-users-setup` before any WPF object exists. The elevated path (`MachineSetup.Run`, worker thread = main thread, no window):
1. Exits with 1 unless the token is elevated.
2. Creates `%TEMP%\navpaky-setup-<attempt>`, refusing one that already exists. This is the elevated user's own temp folder.
3. Extracts its own embedded `Setup.exe` there.
4. Closes every Navpaky under `%ProgramFiles%\Navpaky` and ends the close request (D6). The root is its own constant, not an argument.
   - If one is still running, it exits with 3. If closing throws, it exits with 4. The wizard shows a message for each and offers Retry and Close. Only the first says that Navpaky is still running.
   - It doesn't start `Setup.exe`. Until then it has only created the work folder and `Setup.exe`, and it deletes both again, so the messages can say that nothing was changed. The wizard puts back its own hand-off file as after any failure. A Navpaky that did close stays closed.
   - It closes after extracting, so a failed extraction closes nobody.
5. Runs `Setup.exe --silent --log <that folder>\setup.log --installto %ProgramFiles%\Navpaky`. It waits up to 5 minutes, then kills it (exit 1). The request ended before this, so it can't close a Navpaky that starts during or after the setup.
6. On exit 0, reads the installed version, registers the machine install (D3) and exits 0. Any error here, whatever its type, exits with 5: the new files are in place (D8).
7. Deletes `Setup.exe` in every case, and the work folder when it is empty. A log stays for the failure message.

Only the attempt id and a boolean cross the elevation boundary. The folder, the setup and the log path are all derived by the elevated side.

The unelevated runner keeps its loop. It polls `%TEMP%\navpaky-setup-<attempt>\setup.log` for progress and shows that path on failure. When the administrator is the same account, it's the same file; with an over-the-shoulder administrator, the file isn't there and progress stays on Copying.

A declined or timed-out prompt makes `Process.Start` throw `Win32Exception` (1223). The view model already maps that to Failed, with Retry. The unelevated runner can't kill the elevated process. As today, `KillTree` failing leaves the outcome `MayStillRun`.

*Alternatives:*
- Elevate Velopack's `Setup.exe` directly. It would run from the user's temp folder, the prompt would say "Velopack", and nothing elevated would run after the setup writes its HKCU entry.
- Pass the log or setup path to the elevated side: that is a classic elevated-write primitive for a standard user whose administrator types a password.

### D3. Machine registration (`MachineInstall`, Navpaky.Win32)
One class owns every machine-wide artifact. Its keys sit under an injectable `RegistryKey` root, as in `SignInLaunch`, so tests use HKCU.

- **Installed apps**: copies `DisplayName`, `DisplayIcon` and `Publisher` from Velopack's HKCU entry, if any. This is the last step, so a complete entry means that everything else is registered. It writes `HKLM\…\Uninstall\navpaky-app` with:
  - `DisplayVersion`;
  - `InstallLocation`;
  - `UninstallString` = `"<root>\current\Navpaky.App.exe" --uninstall-all-users`;
  - `NoModify` = 1, `NoRepair` = 1.

  It then deletes the HKCU entry, and only after that writes `InstallLocation`, the last step. The same key name keeps `UninstallEntry` lookups simple.
- **Shortcuts**: deletes Velopack's per-user `Programs\Navpaky.lnk` when it points into the root. It creates `%ProgramData%\Microsoft\Windows\Start Menu\Programs\Navpaky.lnk` → `<root>\Navpaky.exe` with the existing `DesktopShortcut.Create` (a shell link).
- **Active Setup**: when sign-in is on, writes `HKLM\SOFTWARE\Microsoft\Active Setup\Installed Components\Navpaky` with:
  - `(default)` = `Navpaky`;
  - `Version` = `1,0,0,0`;
  - `IsInstalled` = 1;
  - `StubPath` = `reg.exe add HKCU\Software\Microsoft\Windows\CurrentVersion\Run /v Navpaky /t REG_SZ /d "\"<root>\Navpaky.exe\"" /f`.

  This is the value `SignInLaunch` writes. When sign-in is off, it deletes the key. An all-users install that is already registered keeps this key as it is, whether it's there or not (D8).
- **Unregister(root)**: deletes the HKLM entry, the Active Setup key and the shared shortcut.

`reg.exe` keeps sign-in fast: Active Setup runs the stub synchronously before the desktop appears, and a cold Navpaky start extracts about 160 MB. `Version` never changes, so an update never runs it again for a user whose stub has run or was marked done, and a user who turned the sign-in entry off keeps it off.

The installing user's own choice comes from the install hook (D5). The hook also writes `HKCU\…\Active Setup\Installed Components\Navpaky\Version` = `1,0,0,0` (`MarkActiveSetupDone`), so the stub never overrides that choice at the next sign-in.

*Alternative:* HKLM Run. The live run showed a standard user can't turn it off (Context 3).

### D4. Machine mode in the app
`Program.Main` computes `machine = MachineInstall.IsMachineRoot(InstallRoot())`: the root equals `%ProgramFiles%\Navpaky` (`SpecialFolder.ProgramFiles`), case-insensitive. Only the wizard's all-users mode installs there.

Then:
- `VelopackApp.Build().SetAutoApplyOnStartup(!machine)`. Per-user installs keep today's behaviour.
- The app only checks for updates (D8). It has no update hooks.
- `OnBeforeUninstallFastCallback`: in machine mode, closes any Navpaky still running (D6; a fallback, see `--uninstall-all-users`) and calls `Unregister(root)`, then runs today's `Uninstaller`. The data question is for the elevated account.
- `--uninstall-all-users`, checked before `VelopackApp`:
  - unelevated: re-starts itself with `runas` and the same argument, and exits. A declined prompt exits with 1223 and changes nothing.
  - elevated: closes Navpaky in every session (D6). If every one exited, it starts `<root>\Update.exe --uninstall` and exits at once, so it doesn't hold a file Velopack deletes. If one is still running, or closing throws, it doesn't start `Update.exe`, removes nothing, shows a short message and exits with 1. When the close request can't be raised, it also stops no Navpaky (D6). Only the first case says that Navpaky is still running. A process whose path can't be read is left alone (it may not be ours), so it doesn't count as still running (how the path is read: D6).

  Velopack's uninstall force-stops the Navpaky processes it finds **before** it runs `--veloapp-uninstall` (`uninstall.rs`), so closing them in that hook alone is too late. In the 2026-11-29 VM run on 23ddb36, that lost what the uninstalling user's Navpaky had not saved yet.

  The uninstall hook can't cancel Velopack's uninstall, so it unregisters even when a Navpaky is still running. Keeping the entry there would leave one whose `UninstallString` points to files Velopack goes on to delete.

### D5. Per-user choices for all users
The hand-off file stays in the wizard user's `%LOCALAPPDATA%\Navpaky`, unchanged.

When the administrator is the same account, Velopack's install hook (elevated, same profile) finds it and applies it, as today. With an over-the-shoulder administrator, the hook runs in the administrator's profile, finds no hand-off and only writes the marker. The wizard then runs the hook again, unelevated, as the wizard user (the existing `RunHookAgain` path), and that run applies the choices.

`RunHookAgain` reads the version from the setup log. When the wizard can't read that log (D2), it reads `<root>\current\sq.version` instead (the `<version>` element Velopack writes). In machine mode, the hook also calls `MarkActiveSetupDone` and sets the user's sign-in entry per the choice (`SignInLaunch`, HKCU, as today).

### D6. Closing Navpaky in every session
The elevated install step (before `Setup.exe` starts, D2), the elevated `--uninstall-all-users` (before Velopack starts) and, as a fallback, the uninstall hook close the others. All run elevated. The shared steps are in `Navpaky.Win32` (`SessionCloser`, `OtherSessions`, `CloseSignal`), which the wizard and the app both use; the uninstall hook stays in the app. The steps:
1. Write the close request (`CloseSignal.Raise`): a QWORD deadline, in a value with a random name of its own, in the volatile key `HKLM\SOFTWARE\NavpakyCloseRequest`, always in the 64-bit view.
   - `Raise` creates the key, or opens one that is already there, and sets its owner and a protected access list before it writes the value: SYSTEM and Administrators get full control, Users get read access, and Administrators own it. It never deletes the key, which another elevated step may be using. A key that an administrator made by hand may not be volatile; its requests expire all the same.
   - It refuses when anyone but Administrators or SYSTEM can write to `HKLM\SOFTWARE` or to the key itself. Windows' default permissions on `HKLM\SOFTWARE` pass this check; their full-control entry for `CREATOR OWNER` grants nothing on that key itself: the SID is a placeholder that Windows replaces on inheritance (Microsoft Learn, "Well-known SIDs"), and no account has it.
   - The deadline is 15 s ahead in `Environment.TickCount64` time, a little more than the 13 s of waits below.
   - `Raise` succeeds only when reading its own value back, with the same code every Navpaky uses, accepts it. Otherwise it removes that value and throws.
   - Ending the request removes only its own value, so two elevated steps can't end each other's request, and no lock is needed. A standard user could create a named lock first and block the request. The empty key stays until a full shutdown. If the elevated process crashes, the request expires.
2. Wait up to 10 s (design decision) for every other `Navpaky.App` process whose image is under the install root to exit. The path is read with `QueryFullProcessImageName` and `PROCESS_QUERY_LIMITED_INFORMATION`, through the code `ProcessFacts` already had.
   - `Process.MainModule` needs more rights and the process's loaded modules, so it can't read a process that has loaded none yet.
   - Opening another user's process relies on the debug privilege. .NET turns it on for the whole process the first time it lists processes (the static constructor of `ProcessManager`), so the list comes before the paths.
3. Kill the ones left, wait up to 3 s for them to go, then end the request. `SessionCloser.Close` returns whether all of them exited.

When the request can't be raised, nobody was asked to close:
- `--uninstall-all-users` and the install step stop nothing, start nothing and change nothing, and say that the uninstall or install could not start (D2, D4).
- The uninstall hook can't cancel Velopack, so it still stops the others at once. That can lose unsaved data, but a standard user can no longer cause it through the request.

Only `--uninstall-all-users` and the install step act on the result; the uninstall hook goes on as before.

Every Navpaky started from a machine root checks the request every 2 s (design decision) on a timer thread, and shuts down on the UI thread. That is one registry read, and only in machine mode. A request counts only if:
- the key is owned by Administrators or SYSTEM, and no one else can write to it;
- at least one value is a QWORD deadline, still ahead, and at most 15 s ahead.

Anything else, also a key that can't be read, is no request, and Navpaky keeps running. A request that counts calls the normal `Shutdown()`, so `OnExit` saves settings, word lists and statistics. The reader doesn't look at the process that wrote the request: a standard user may not be allowed to open another account's elevated process.

**Clock and key across restart, Fast Startup and sleep:**
- Since .NET 11, `TickCount64` on Windows comes from `QueryUnbiasedInterruptTime`. It starts at zero with the system, leaves out sleep and hibernation, and doesn't follow changes of the clock (Microsoft Learn: "Environment.TickCount made consistent with Windows timeout behavior", `QueryUnbiasedInterruptTime`). .NET 10 and earlier include sleep, so the writer and the reader must both run on .NET 11 or later. All Navpaky builds and the wizard do, and there is no released all-users build.
- A volatile key in HKLM is lost only when its hive is unloaded at a full shutdown (`RegCreateKeyExW`). Restart is a full boot cycle. Fast Startup hibernates the kernel session instead of closing it (Microsoft Learn, "Fast startup causes hibernation or shutdown to fail"), so the key is expected to survive it.
- A request left by a crash therefore lasts at most its remaining seconds of awake time after sleep or Fast Startup. In that time it can close Navpaky, which saves its data.
- Not verified: whether the clock restarts at zero after Fast Startup. If it does, an old deadline counts only while it is at most 15 s ahead of the new clock, so for at most 15 s.

Velopack's own force-stop then normally finds nothing running, and renaming the install folder doesn't fail on a running Navpaky.

*Alternatives:*
- Kill only: loses up to 60 s of statistics, the save period, and the debounced word lists.
- A `Global\` event: any user can create its name first. An owner check keeps that user from closing anyone, but it also hides an administrator's request, so every Navpaky is stopped without saving.
- Checking the writer's process instead of a deadline: see above.
- A per-session `Local\` event: the elevated step would have to open other sessions' namespaces.

### D7. Wizard texts
New strings in `Strings.resx` and `Strings.uk.resx`:
- the two mode labels;
- the all-users warning: UAC now, a password for non-administrators, updates through the wizard with UAC each time, the prompt cancels itself after about 2 minutes, and it accepts the active keyboard layout;
- the two "existing install" reasons.

The Options page's sign-in label stays. In all-users mode the hint says it applies to every user's first sign-in. When the all-users install is already registered, it says instead that the choice applies to the user's own account only (D8).

### D8. Updates of an all-users install go through the wizard
Owner decision, 2026-11-30. Velopack's in-app update of a Program Files install starts its updater elevated, and its two update hooks have 15 s each. That isn't enough time to close every session and register the new version (see the A5 log below). With the wizard, our own elevated step closes every Navpaky first (D2), registers the result (D3) and isn't tied to those limits.

**In the app.** `AllUsersUpdates` replaces `VelopackUpdates` as the update service when the root is the machine root.
- It only checks, at today's times and from the same fixed HTTPS source. `NavpakyUpdateManager` still filters out the same and lower versions. It has no code that downloads a package or starts Velopack's updater, so hiding the menu action isn't what prevents an update.
- When there is a newer version, its status is `NewVersion`. The tray item then reads "Get the new version" and opens `InstallSource.ReleasesPage`, a fixed address and never a link from the feed. Navpaky keeps running, and no UAC prompt appears. If the browser can't be opened, the item stays. As with a downloaded update, no more checks run until Navpaky restarts, so a failed check can't hide the offer.
- Nothing is downloaded, so Navpaky checks no package. What protects the wizard download is HTTPS and the publisher that Windows shows in the administrator prompt. A person has to check that publisher; it isn't an automatic check.
- The machine-mode before-update and after-update hooks are gone. `SetAutoApplyOnStartup(!machine)` and the uninstall hook stay. Running Velopack's updater directly isn't a supported way to update an all-users install: nothing saves other users' data first, and the HKLM version stays old. Hiding the menu action isn't a security boundary: anyone who can get an administrator's approval can still run that updater.

**A5 log, the reason the hooks are gone** (`i2\a5-updated-hook-timeout.txt` in the lab evidence; Velopack 1.2.161, a build without our hooks). The obsolete hook took 6.9 s from launch to exit; 7 s + 10 s + 3 s is more than its 15 s. For the updated hook, "About to launch" is at 15:29:40, "Waiting 15000ms" at 15:29:56 and the kill at 15:30:12. Velopack writes the second line after `CreateProcessW` returns (`process_win.rs`), so about 16 s passed before its limit started, and the limit itself then ran out. The log doesn't show why process creation was slow or how far the hook got.

**Sign-in setup of other users.** The wizard presets its sign-in choice from the settings of the person who runs it, so an update must not apply it to everyone.
- Before it starts `Setup.exe`, the elevated step checks whether the all-users install is already registered: the HKLM entry's `InstallLocation` is its own `%ProgramFiles%\Navpaky`. It takes nothing new from the unelevated side. If it is registered, it doesn't touch the Active Setup key, whether it's there or not.
- Files alone don't count. `InstallLocation` is written last (D3), so if an earlier attempt left files but didn't finish registering, a retry sets up Active Setup as a fresh install does. `Update.exe` isn't checked: a stopped setup can leave it missing, and Retry must still keep the other users' setup.
- The Options hint uses the same check of the HKLM entry. The wizard user's choice still applies to their own account, through the install hook (D5). To change the setup for everyone, uninstall and install again.

**After the wizard finishes**, HKLM has one entry with the installed version, and the approving administrator has no HKCU entry.

**If registration fails** (the version can't be read, or `Register` throws anything), the elevated step exits with 5, its own code. The outcome is `NotRegistered`: the wizard says that the files were installed but the install didn't finish, doesn't say that nothing changed, and offers Retry. It doesn't run the install hook again, show Done or start Navpaky, even if the hook left its acknowledgement. Failures before `Setup.exe` exits with 0 keep their codes. If the elevated process itself is stopped between `Setup.exe` and the registration, its exit code says nothing, so the wizard shows the general failure.
- For a first install, the entry is missing or has no `InstallLocation`, and Retry sets up Active Setup with the wizard's choice. For an update, the old HKLM entry may still show the old version, next to Velopack's HKCU entry in the administrator's profile, until a Retry succeeds; Retry keeps Active Setup as it is. Either way, Retry closes every Navpaky again, installs the same version over the new files and registers again.
- **Start fresh:** the hook may already have moved the kept data aside and left its acknowledgement, when the administrator's account is the wizard user's. As after any failure, the wizard puts the data back. It deletes the acknowledgement first: if putting the data back fails, the next wizard start would otherwise take the install as complete and delete the backup. If putting it back fails, see D9.

*Alternatives:*
- Our own elevated updater, run from outside the install folder: a new elevated process that has to check packages again and restart Navpaky unelevated. Not wanted (owner decision).
- A helper started by a hook: Velopack moves on after 15 s whatever the helper does.

### D9. Kept data that can't be put back
This covers every install, "Just for me" included (orchestrator decision, 2026-11-30).
- **No Retry.** When putting the data back fails after a failed install, the outcome is `DataNotRestored`. Its message says that the files may be in place and the data isn't fully back. It doesn't say that a setup is running or that nothing changed. A setup that really may still run keeps `MayStillRun`. So does an install hook that the wizard ran again and couldn't stop, unless its acknowledgement is there, since the hook writes that last. All-users installs approved from another administrator's account always run the hook again (D5). If such a hook counted as a plain failure, it could write its acknowledgement after the wizard deleted it, and the next start would delete the backup. The data the user was asked about may have changed, so their choice may be out of date. The next wizard start puts the data back before it looks for kept data, and asks again. The message also says to quit Navpaky if it starts, because it can start by itself at sign-in after the restart.
- **Safe to repeat.** `FreshBackups.Restore` restores the local folder as it does the roaming one: it deletes the current folder, then renames the whole backup. Until the rename succeeds, the whole backup stays where it is. The hand-off file is removed after every restore, also at start-up, so an old one never counts again. Nothing needs it any more: the hook has read it, and each attempt writes its own. Only a file whose attempt is the one being restored is deleted, and nothing is touched when no backup is left, so a running attempt keeps its own. If the deletion fails, the data still counts as restored; the hook ignores a hand-off file older than 10 minutes.
- **Moved aside as a whole.** `InstallHook` moves each folder aside with one rename. If it renames the local folder, it then writes the hand-off file again from memory (`InstallChoices.WriteTo`). It never moves single entries: if it stopped partway, the ones left behind would be the only copies, and a restore would delete them. A folder whose backup of this attempt exists was already moved, so a rerun leaves it alone.
  - If the local rename fails, nothing in that folder has moved, and the hook fails without an acknowledgement. A rerun tries only the local folder again.
  - If the hook stops between the rename and the new hand-off file, a rerun finds no choices and writes no acknowledgement. The install fails, and the data is put back.
- **Never install over a leftover.** Right before each attempt, also a Retry, the wizard looks for a Start-fresh backup next to either data folder, with or without an acknowledgement. A check that fails counts as one. If there is one, the outcome is `BackupLeft`. The wizard starts no setup, writes no hand-off file, raises no prompt and leaves the backup as it is. Otherwise a later start could put the old backup over newer data. If Start fresh also moved the old acknowledgement aside, even the backup of a completed install could look unfinished. The message says that this attempt changed nothing, not that nothing was installed: an earlier attempt may have installed the files.

*Alternatives:*
- Retry that first puts the data back: the user's keep or Start fresh choice may be out of date by then.
- Keep a copy of the newer data too: another copy of the user's data, and neither the uninstall's data removal nor Start fresh is known to remove it.

## Risks / Trade-offs

- [The elevated wizard and the elevated hooks are single-file builds that extract native libraries into the elevated user's `%TEMP%\.net`.] With the same account, unelevated code of that account could plant files there. UAC is not a security boundary between one account's two tokens. With an over-the-shoulder administrator, that folder is in the administrator's profile, out of the standard user's reach. → Deferred to V2 (folder build), noted in the PR's security review.
- [The wizard runs elevated from the download folder, which the user can write to.] This is the usual exposure of downloaded installers: a DLL planted next to the executable. → The elevated path loads no WPF. Signed, non-extracting binaries come with V2 and V3. Recorded as a deferred finding.
- [A Navpaky that doesn't close within 10 s is stopped.] What it had not saved is lost. → Accepted: one that hangs must not block an approved uninstall or install.
- [The close request can't be raised when someone other than Administrators or SYSTEM can write to `HKLM\SOFTWARE`.] The uninstall or all-users install then doesn't start. → Accepted. Windows' default permissions don't allow it, and on such a PC that account could change far more than Navpaky's request.
- [A Navpaky whose path still can't be read is missed.] An install or uninstall can go on around it, and it can lose unsaved data. → Accepted: such a process may not be ours, so it's left alone. Counting it as running was rejected, because a standard user might be able to block installs and uninstalls with a process whose path administrators can't read (not tested). A test reads the path of a process created suspended, which has loaded no modules. A normally starting Navpaky wasn't reproduced.
- [Other users' Navpaky stays closed after an update.] → Accepted (Non-Goals). The update keeps their data and sign-in entries.
- [All-users installs update only when someone downloads and runs the wizard.] They can stay on an old version longer. → Accepted (owner decision). The tray offers the new version to every user.
- [An older wizard runs over a newer all-users install.] The wizard doesn't compare versions, and Velopack's setup in silent mode overwrites without asking (`dialogs.rs`, `show_overwrite_repair_dialog`), so it installs the older version. → Not changed here. From the source only.
- [Someone runs Velopack's own `navpaky-app-win-Setup.exe` from the releases page instead of `NavpakySetup.exe`.] It doesn't look for an all-users install (`install.rs`). It adds a second, per-user copy in `%LOCALAPPDATA%\navpaky-app` with its own Installed apps entry, which updates itself. `NavpakySetup.exe` then offers that user only their own copy. → Not changed here. From the source only.
- [A Navpaky that starts after the install step's check.] Velopack's setup force-stops the Navpaky processes it finds before any hook runs (`install.rs`), so that Navpaky can lose unsaved data. If Velopack misses it in another session, renaming the folder can fail. → Accepted: the gap is the moment between the check and Velopack's own stop, and someone has to start Navpaky in it. The install step closes every Navpaky that was already running.
- [After a refused install, the Navpaky copies that closed stay closed.] → Accepted: nothing else changed, and each user can start Navpaky again.
- [The over-the-shoulder flow shows no progress phases.] → Accepted. The page still shows Installing and the outcome.
- [Machine mode is decided by the root's path.] → Only the wizard's all-users mode installs there, and the folder can't be changed in that mode.

- [A program has a file open in the local data folder.] Windows can then refuse the rename, so Start fresh may fail more often than when the files were moved one by one. → Accepted: the data stays.
- [Navpaky is used after its kept data couldn't be put back, and before the next wizard start.] What it saves in that time is replaced by the restored data. → Accepted: the message says not to use Navpaky (D9).
- [The failed attempt's acknowledgement can't be deleted, and putting the data back fails too.] `TryDelete` hides the first failure, so the next wizard start may still delete the backup. The promise to keep the data after a failed install doesn't hold then. → Accepted: the user had confirmed deleting this data, and both steps have to fail. The spec names it as an exception.

## Migration Plan

Nothing to migrate: no all-users install exists yet. Per-user installs keep auto-apply on start and every current behaviour.
