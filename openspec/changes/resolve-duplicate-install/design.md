# Design

## Context

See proposal.md for why. "Per-user install" and "all-users install" are the two install types. A "copy" is one of them, as the user sees it.

This is what the code and the Velopack 1.2.161 source (tag `1.2.161`) show. Nothing was run for this proposal.

**One Navpaky per session.** The claim is `Local\Navpaky-<user SID>` (`SingleInstanceGuard.NameForCurrentUser`). In each session, one Navpaky runs per user, whichever install it comes from. Another session of the same user can run its own. A second start without arguments exits without a message.

**One sign-in entry.**
- Both installs use the HKCU Run value `Navpaky`. Task Manager's choice is stored separately, in `StartupApproved\Run`.
- The install hook and the Active Setup stub write `<root>\Navpaky.exe`. The switch in Navpaky writes the running `current\Navpaky.App.exe` (`App.OnSettingsChanged`).
- The stub overwrites only the Run value, so it can turn on sign-in that Navpaky had turned off by deleting that value. It doesn't change `StartupApproved`.
- `SignInLaunch.Set(false, …)` deletes both values without checking the path. `Program.Uninstall` calls it, so a per-user uninstall also turns off launch at sign-in for the all-users install. `Set(true, …)` clears Task Manager's choice, so it can't be used to pass the choice on.
- `settings.json` doesn't reliably hold the earlier choice. The install hook doesn't write `LaunchAtSignIn` there, and at each start `App` replaces the loaded value with the Windows state.

**Shared data.** Both installs use `%APPDATA%\Navpaky`, whose `settings.json` holds the remembered `InstallFolder`, and `%LOCALAPPDATA%\Navpaky`, which holds the install marker `install-id.txt`. The uninstall's data question covers both folders.

**Update packages and the fallback folder.** A per-user install keeps packages in `<root>\packages`. When the all-users install can't write to its root, Velopack's locator uses `%LOCALAPPDATA%\navpaky-app\packages` and copies `Update.exe` into `%LOCALAPPDATA%\navpaky-app` if none is there (`WindowsVelopackLocator.cs`). Velopack's own setup installs into that same folder by default (`install.rs`). So:
- `Update.exe` there doesn't prove that there is a per-user install;
- removing a per-user install there also removes the all-users install's packages folder. An all-users install downloads no packages, and the locator catches errors from reading that folder. Update checks after a removal still need the VM check.

**Velopack's uninstall** (`uninstall.rs`, `util.rs`, `self_delete.rs`, `registry.rs`, `shortcuts.rs`) uses the folder that holds `Update.exe` as its root. In order, it:
1. stops every process it can open under that root, without saving;
2. runs `--veloapp-uninstall` for at most 60 s, then stops whatever is left under the root. The hook gets a copy of the updater's environment, and Velopack ignores its result;
3. removes shortcuts into that root from the user's desktop, Start menu, startup folder and pins;
4. deletes the folder's contents, ignoring errors, then the temp folder `velopack_navpaky-app`;
5. deletes the user's HKCU entry without comparing its path, and leaves HKLM alone;
6. starts a `cmd.exe` that deletes the root after 3 s, then exits.

With `--silent`, its message dialogs and progress window don't appear (`dialogs.rs`, `progress.rs`). The exit code can be 0 even though files are left, and the HKCU entry can be gone while files remain.

**Versions.** `Settings.Version` is always 1. An older version can drop settings it doesn't know. If it can't parse the file, it keeps a backup and uses the defaults. The same schema number therefore doesn't make an older version safe.

**No earlier releases.** There are no public builds, so every released per-user install will have this hook. An older lab build doesn't, so the checks can't use one as the per-user install.

**The wizard** checks the current user's entry, then HKLM (`InstallLookup.Existing`). With both installs it allows only "Just for me", so it can't update the all-users install from that account. This change doesn't alter that. The next change does (D10).

**The approving administrator's own install.** Any administrator can approve an all-users install, but the wizard checked only the account that ran it. This is what happens when another account approves and has a per-user install:
1. The elevated wizard runs as the approver, so its HKCU and profile are the approver's. It closes only Navpaky processes under `MachineRoot`.
2. Velopack's setup creates its Start-menu shortcut. Our package uses `StartMenuRoot` (`release.yml`), so it can overwrite the approver's `Programs\Navpaky.lnk`.
3. The elevated install hook normally finds no hand-off file in the approver's profile. It then writes only a new install marker (`InstallHook.Run`). It doesn't change settings, the desktop shortcut, the Run value or the Active Setup mark, and it applies no keep or Start fresh choice. If an attempt by the approver left a file less than 10 minutes old, the hook could apply it. This already happens today, and this change doesn't alter it.
4. Velopack then overwrites the approver's `navpaky-app` entry with `MachineRoot` (`install.rs`, `registry.rs`).
5. `MachineInstall.Register` deletes the `Programs\Navpaky.lnk` that now points into `MachineRoot`, creates the shared one, and sets up Active Setup on a first registration. `WriteEntry` then deletes the approver's `navpaky-app` entry and writes HKLM `InstallLocation` last.

The per-user files, data and Run value stay, but without its entry the per-user install isn't listed, and D1 can't find it. **This gap is real.** Every update through the wizard that this administrator approves repeats steps 2–5, but leaves Active Setup as it is. If the setup or registration fails before the deletion, the entry can still name `MachineRoot`. The per-user install's next in-app update writes its entry again (`update_uninstall_entry` in `apply_windows_impl.rs`). Until then D1 can't find it, and if it doesn't run, it can't update. Velopack doesn't recreate the Start-menu shortcut then.

After a first install with sign-in on, the stub changes an on entry to the all-users install at the approver's next sign-in. Task Manager's "off" stays off. A missing entry stays missing only with the mark (D4); otherwise the stub turns sign-in on. An update doesn't set up Active Setup again, but a stub that hasn't run for the approver can still run. The wizard user's own choice is applied later, unelevated, in their account (`RunHookAgain`), so it doesn't change the approver's.

**The HKLM display values.** Before it deletes the HKCU entry, `WriteEntry` copies `DisplayName`, `DisplayIcon` and `Publisher` from it to HKLM (`MachineInstall.cs`). D9 explains why that can't stay once an unelevated Navpaky can put an entry back, and the fix.

## Goals / Non-Goals

**Goals:**
- Start the removal only from a running all-users Navpaky.
- Use one removal path for both start orders, with no elevation and no helper program.
- Save a per-user entry and put it back unelevated. After a setup removes it, a later start can list and find the install again. Add no elevated HKCU access.
- Keep the data and the sign-in choice. In the offer's removal, the sign-in choice is passed on before the uninstall starts, so it doesn't depend on the hook.

**Non-Goals:**
- Preventing the second install. The wizard doesn't look in other users' profiles, and Velopack's setup stays published.
- Letting the wizard update the all-users install from an account with both, and the window for an older all-users install. Both are in the next change (D10).
- Removing a damaged install, or one outside the user's profile.
- Watching for a second install while Navpaky runs. It checks only after a start.
- Uninstalling the all-users install while the same account keeps a per-user one.
- Keeping the approver's entry listed the whole time, or recreating their own Start-menu shortcut (D9).
- The older "Just for me" wording, the over-long requirements, portable mode, code signing, the Core hook failure and Dependabot PRs.

## Decisions

**Approved by the owner on 2026-12-01:**
1. The offer also appears when the all-users copy starts first.
2. If the all-users copy is older, removal isn't offered. I4 (D10), with the window that explains this, is approved as a direction and also merges before the first release. It still needs its own proposal, and the owner must approve that before its code.
3. While an all-users install is *left* (D5), even if it's damaged, a per-user uninstall keeps the data and doesn't ask about it.
4. The offer appears 30 s after a start, also at sign-in, without taking focus. If the Welcome window is due or open, it waits for a later start. After "Not now", it stays away for 7 days.
5. D9 uses option B: save and put back without elevation, with the waits and limits listed there.

### D1. Detection
`DuplicateInstalls` (Navpaky.App) returns both installs with their versions, or nothing. It runs on the thread pool. Tests pass their own registry keys and folders.

**All-users install.** The only possible root is the fixed `MachineRoot`. `MachineInstall.IsUsable()` needs `IsRegistered` (the HKLM entry's `InstallLocation`, which is written last) and these files:
- `Navpaky.exe`;
- `Update.exe`;
- `current\Navpaky.App.exe`.

**Per-user install.** Its root is `InstallLocation` in the HKCU `navpaky-app` entry. Commands in that entry are never used. The root must:
- already be a full path, and not be `MachineRoot`;
- be strictly inside the current user's profile folder, as Windows reports it (`AppLocation.IsInside`). Neither the root nor any folder between it and the profile may be a reparse point;
- hold the same three files and no `.portable`.

For both, `current\sq.version` must parse and have the id `navpaky-app` and a version. The existing reader in `Navpaky.Setup` moves to `Navpaky.Win32`, beside the other install code. It returns the id and the version, and App and Setup share it. It only reads XML, with no Windows or Velopack dependency. Either value can be missing. D1 needs both, while Setup still uses only the version, as it does today. A file or parse error, or a version that Velopack's `SemanticVersion` (used in App) can't parse, means "not usable". Setup's handling of errors doesn't change. The versions come from these files because `DisplayVersion` can be wrong, for example after an update that wasn't registered.

`Program.InstallRoot()` must be one of the two roots, so a per-user Navpaky counts only when it runs from the registered one. The all-users version must be equal or newer.

The process must be unelevated (`Environment.IsPrivilegedProcess` is false). Otherwise Navpaky would run a program elevated from a folder that the user can write to. With UAC off, or on the built-in Administrator account, nothing is offered.

*Rejected:*
- Checking only for `Update.exe`: the fallback folder has it without an install.
- Checking who owns the files of an install outside the profile: two users can install into one folder in turn, and the owner only shows who wrote last.
- Searching other profiles: unreliable, and it gives Navpaky more access to other people's data.

### D2. Takeover in both start orders
Whichever Navpaky holds the claim makes the offer. A second start exits as it does today.

**Per-user install first:**
1. After "Remove my copy", Navpaky repeats D1. If that fails, it shows `DuplicateChanged` and keeps running.
2. It starts `MachineRoot\current\Navpaky.App.exe --remove-personal-copy <own process id>`, with `UseShellExecute = false` and that `current` folder as the working directory. An inherited working directory could keep the per-user folder in use. If the start fails, it shows `DuplicateNotStarted` and keeps running.
3. It calls `Shutdown()`, so `OnExit` saves the data and releases the claim.
4. The all-users Navpaky waits up to 10 s for that process to exit, as after a freeze (`WaitForFrozenInstance`), then takes the claim. If it can't, it shows `DuplicateNotSwitched` and exits without changing anything. `SecondLaunch` shows no message of its own for this argument.
5. Once `OnStartup` has finished and the keyboard hooks are installed, it goes on to D3. If the hooks can't be installed, it shows `DuplicateChanged` and removes nothing.

**All-users install first:** it makes the same offer. If its keyboard hooks are installed, it goes on to D3 after the user agrees, and keeps running throughout. If a per-user Navpaky is already running in the session, that one holds the claim and stays the running copy. An offer then has to wait for a later start.

The argument counts only when Navpaky runs from `MachineRoot`, and only with one positive process id. It never carries a root. Another program of the same user could pass it without asking the user. That gives it no new rights, because it can already run the user's uninstaller.

If the all-users Navpaky fails after step 3, the user may have no Navpaky running for now. Until it reaches D3, both installs and the sign-in entry are unchanged.

*Rejected:*
- The per-user Navpaky uninstalls itself: Velopack stops it, so it can't check the result or show that the all-users install starts.
- A helper in `%TEMP%` or a script: an extra program in a folder the user can write to. The installed all-users app can do the job.
- Offering only when the per-user install starts first: Active Setup can point the only sign-in entry at the all-users install, so many users would never see the offer. The removal is the same in both orders.

### D3. Removal and result
`PersonalRemoval` (Navpaky.App) does the removal. Tests replace its processes, time and registry. Checks and waits run on the thread pool. Passing on the choices and showing the result run on the UI thread, because Shell Link needs an STA thread.

1. After a takeover, wait for D9 to finish. Then repeat D1. If it fails, show `DuplicateChanged`.
2. Wait up to 10 s for `Navpaky.App` processes under the per-user root, in any session of this user, listing them again after each one exits until none is found or the time is up. A copy started after the last check isn't found. A small public method in Navpaky.Win32 makes `OtherSessions.WaitForExit` available, and the comment that only elevated code uses that class is corrected. Nothing is stopped. If one is still running, show `DuplicateStillRunning`. If the check throws, show `DuplicateChanged`.
3. Repeat D1 and compare the roots and versions with step 1. If they differ or D1 fails, show `DuplicateChanged`. Nothing has been changed yet.
4. Run `PassOn` (D4). If it fails, don't start the uninstall. The entry may already point to the all-users install, which is running. The result is `DuplicateNotRemoved`, or `DuplicateUnconfirmed` if the per-user install is no longer usable.
5. Start exactly `<per-user root>\Update.exe --uninstall --silent`, with `UseShellExecute = false`, System32 as the working directory and `NAVPAKY_KEEP_DATA=1` in its environment.
6. Wait up to 2 minutes: 60 s for the hook, plus time to delete the files. Don't stop the updater after that.
7. Show the result:

| State | Result |
|---|---|
| The updater has exited, HKCU no longer names this root, and the app and launcher are gone | `DuplicateRemoved` |
| The updater couldn't be started or has exited, and the per-user install is still usable | `DuplicateNotRemoved` |
| Anything else: still running after 2 minutes, partly deleted, or an error while waiting or checking | `DuplicateUnconfirmed` |

The folder itself doesn't have to be gone. `Update.exe` can stay until Velopack's delayed cleanup, and the all-users install may use that folder as its fallback.

**Exit during a removal.** Right before step 5, the all-users Navpaky checks whether it has begun to exit (`OnExit` cancels the removal). If so, it doesn't start the updater and shows no result: it may be closing because the all-users install is being uninstalled. Choices that were already passed on stay passed on. A later start can offer the removal again if the conditions are met. The check and the start aren't one step, so an exit that begins between them can't stop the updater.

The all-users Navpaky keeps running after every result. If it is closed or restarts while it waits for the updater, the updater goes on and no result is shown. A later start checks D1 again, and offers the removal only if the per-user install is still usable.

No lock covers the time between the last check and the end of the uninstall. An administrator can remove the all-users install in that time, which leaves the user with their data but no installed Navpaky. So "the user never ends up with no working copy" **can't be guaranteed if an administrator removes the all-users install at that moment**. A per-user Navpaky that starts in that gap can be stopped without saving, and a reinstall into the same folder can be caught by Velopack's delayed deletion. Velopack's uninstall takes no shared lock, and an unelevated Navpaky must not be able to block an administrator.

*Rejected:*
- Trusting the exit code or only the missing entry: either can look like success while files are left.
- Deleting leftovers ourselves: the folder may hold the user's files or the all-users install's fallback files.
- Stopping the updater at the time limit: this could leave a half-removed install.

### D4. Sign-in choice and shortcuts
`PassOn` is used by D3 and by the per-user uninstall hook (D5). It can safely run twice:
1. It calls `MarkActiveSetupDone()` first, so a stub that hasn't run yet can't change the choice later.
2. A new `SignInLaunch.PassTo(<MachineRoot>\Navpaky.exe)` replaces the Run value only if one exists and is a string. A value of another type stays as it is, because Windows doesn't start it. It never creates one, and it never touches `StartupApproved`. It doesn't matter which program the old value started.
3. If the desktop's `Navpaky.lnk` starts something under the per-user root, and the all-users launcher exists, `DesktopShortcut.Create` replaces it with a link to the all-users launcher. Otherwise nothing changes. Velopack then finds no desktop shortcut into the per-user root.

The shared Start-menu shortcut stays. Velopack removes the per-user one and any pins into that root, and Navpaky doesn't recreate pins.

**When the stub runs before the removal.** It can turn sign-in on when the Run value was missing, and the settings file can't show whether the user had turned it off (see Context). So a per-user install records "off" while it is known. It writes the HKCU Active Setup version that `MarkActiveSetupDone()` already writes, and the stub then skips that user. This works in any folder, also outside the profile, because it only keeps the user's own choice. The install's own root must hold `Update.exe` and no `.portable`, and not be `MachineRoot`. It does this:
- in the install hook, when the wizard's choice is off;
- at each start, after the first-start defaults, if sign-in is off. This includes off in Task Manager;
- when the user turns sign-in off in Navpaky.

Turning sign-in on again doesn't clear the mark: the Run value is already there, so the stub isn't needed. The per-user uninstall hook clears the mark only if no all-users install is left (D5), so the HKLM Active Setup component must be gone too. This includes a mark left by an earlier all-users install. A later all-users install then treats this user as new. Otherwise the stub could run again after an install is repaired or installed over, and turn sign-in back on. If Navpaky can't tell, the mark stays too. If a mark stays and that all-users install is later removed completely, a new one won't turn sign-in on for this user. The user can turn it on in Navpaky. If the files are deleted by hand, the hook doesn't run and the mark stays, so that later install may leave sign-in off.

| Before | After |
|---|---|
| On, for either install | On, for the all-users install |
| No entry, with the mark | No entry, and a later stub doesn't run |
| Off in Task Manager, before or after the stub | The entry names the all-users install and is still off |
| Another program deleted the entry, the per-user Navpaky didn't start after that, and the stub turned sign-in on | The earlier choice can't be known. It stays on, as Windows shows it |

Keeping what Windows shows is the safe default. Turning sign-in off could undo a choice to have it on, and the user can see and change the current state.

*Rejected:*
- `Set(IsOn(), …)`: "off" deletes the entry and Task Manager's choice. `Set(true, …)` clears a choice made in Task Manager.
- Taking the old choice from the settings file: it can be out of date, and the default looks the same as "off".
- Asking about sign-in in the offer: this can't recover the earlier choice.

### D5. Per-user uninstall hook
The offer needs a *usable* all-users install, but the hook only checks whether one is *left*. `MachineInstall.IsLeft()` is true when the HKLM entry names `MachineRoot` or has no or an empty `InstallLocation`, **or** the HKLM Active Setup component for Navpaky exists. Neither check needs any files. It tries the second check even if the first throws. It throws only when no check finds an install and at least one fails.

| All-users install | Sign-in, desktop shortcut and mark | Data question |
|---|---|---|
| Left, even if damaged | `PassOn`. If it fails, the hook doesn't turn sign-in off or clear the mark | No |
| Not left | Today's cleanup, and clear the mark | Yes, unless `NAVPAKY_KEEP_DATA` is set |
| Can't tell | Leave them as they are | No |

This covers the states that are easy to mix up:
- **Registered but damaged:** the sign-in entry points to the fixed all-users launcher. If it was on, it works again after a repair. Until then, it may start nothing or show an error.
- **Active Setup component only:** a first install may have stopped during registration and can be finished with Retry. The mark stays, because a stub may still run.
- **Registered, with no component:** sign-in was off in the first all-users install. `PassOn` doesn't create an entry, and updates don't set up Active Setup.
- **Entry with no `InstallLocation`:** registration stopped after creating the entry, before writing `InstallLocation` last. With sign-in off there is no component either, so the entry alone counts as left. Erring this way keeps data.
- **Files only:** nothing is registered, so nothing is left. Today's cleanup and data question apply.

`NAVPAKY_KEEP_DATA` covers an all-users install that disappears during D3. Any value keeps the data, but doesn't show that an install is left. Velopack goes on with the uninstall in every case.

Not asking while a damaged install is registered is safer: a repair doesn't bring deleted data back. **Costs:** the user may have no working Navpaky until it's repaired. The sign-in entry may point to a missing or broken launcher, and the uninstall doesn't offer to delete the data. If all-users setup stopped partway and is never finished, the same applies. A later all-users uninstall asks only its approver. Decision 3 covers these costs.

In every row, the hook also deletes the saved entry copy if D9's conditions allow it. An error there doesn't stop the rest.

The hook for uninstalling the all-users install doesn't change. If the same account also has a per-user install, it still turns off the shared sign-in entry and offers to delete the shared data (see Follow-ups).

After an uninstall from Installed apps, nothing starts the all-users Navpaky at once. If it works, the user can start it, or it starts at the next sign-in if that is on. As today, Velopack stops a running per-user Navpaky without saving.

*Rejected:*
- Treating only a usable install as left: the hook could delete data that a repair needs, or clear the mark while the stub can still run.
- Checking only the component before clearing the mark: the mark would be safe, but the data and sign-in entry of a damaged install wouldn't.
- Checking only for files: they can be left with nothing registered, and a registered install can have files missing.
- Asking the data question in an ordinary uninstall: "Yes" would delete data that the remaining install uses, possibly while it runs.

### D6. Offer window
30 s after a normal start, also at sign-in, a one-shot timer posts the D1 check to the UI thread, as `UpdateScheduler` does. The check waits for D9 to finish. By then the splash has gone. After a takeover, D3 runs instead. Only one offer or removal can be active, and exit stops the timer.

If the Welcome window is due or open, there is no offer until a later start. This and whether Navpaky is exiting are checked again on the UI thread after D1. The offer doesn't wait for Settings, Statistics, the quick panel or updates, because it doesn't block them. If Navpaky exits or restarts to update with the offer open, that doesn't count as "Not now". WPF closes its windows before `OnExit` (`Application.DoShutdown`), so the answer is handled in a later dispatcher operation, which no longer runs after a shutdown.

The window is the existing `Wpf.Ui.Controls.MessageBox` (WPF-UI 4.3.0), with:
- `ShowActivated = false` and `ShowInTaskbar = true`;
- `Topmost = false`, set after construction because the constructor sets it to `true`;
- `ShowDialogAsync(showAsDialog: false)`, which calls `Show()` and so doesn't block other windows.

In the WPF-UI source, `OnLoaded` only sizes and places the window. **That the window really takes no focus hasn't been checked**; task 6.4 checks it. Failure messages use the same window with only Close. `DuplicateRemoved` uses `TrayIconView.Notify`. If the offer can't be shown, nothing is removed.

"Not now" or closing the window saves `DuplicateOfferAfter = now + 7 days` in the shared settings, so it applies to both installs. It's an optional `DateTimeOffset?`, null by default, and the schema version stays 1. Changing the PC's clock changes the wait. An older version can drop the value, so the offer can come back sooner. A failed removal doesn't set it.

*Rejected:*
- A tray notification for the offer: Do not disturb can hide it, and the existing notification has no buttons.
- An offer at every start (too frequent), or only once (easy to miss).
- No offer at sign-in: many users start Navpaky only that way.
- Pausing Corrections or waiting until the user stops typing: not needed for a window that takes no focus, and it would add state to the engine.

### D7. Texts
There is no Russian UI. The texts have no placeholders, so they can't contain names or paths. The title of every failure message and of the notification is `Navpaky`.

**Offer**

| Key | English | Ukrainian |
|---|---|---|
| `DuplicateTitle` | Navpaky is installed twice | Navpaky встановлено двічі |
| `DuplicateOffer` | This PC has one copy of Navpaky for all users and another just for you. You need only one. Remove the copy installed just for you? Navpaky will then run from the copy for all users. Your settings, word lists, statistics and launch at sign-in choice will stay the same. To update the copy for all users, you'll need to run the install wizard and get an administrator's approval. | На цьому ПК одна копія Navpaky встановлена для всіх користувачів, а інша — лише для вас. Потрібна тільки одна. Видалити копію, встановлену лише для вас? Тоді Navpaky працюватиме з копії для всіх користувачів. Ваші налаштування, списки слів, статистика та вибір щодо запуску під час входу не зміняться. Щоб оновити копію для всіх користувачів, потрібно буде запустити майстер встановлення й отримати дозвіл адміністратора. |
| `DuplicateRemove` | Remove my copy | Видалити мою копію |
| `LocationNotNow` (existing) | Not now | Не зараз |

**Results**

| Key | English | Ukrainian |
|---|---|---|
| `DuplicateRemoved` | The copy installed just for you was removed. Your settings and data were kept. | Копію, встановлену лише для вас, видалено. Ваші налаштування та дані збережено. |
| `DuplicateChanged` | Navpaky couldn't start the removal. The installed copies may have changed. Nothing was removed. | Не вдалося почати видалення. Можливо, встановлені копії змінилися. Нічого не видалено. |
| `DuplicateNotStarted` | Navpaky couldn't start the copy for all users. Nothing was removed, and Navpaky is still running. | Не вдалося запустити копію для всіх користувачів. Нічого не видалено, і Navpaky працює далі. |
| `DuplicateNotSwitched` | Navpaky couldn't switch to the copy for all users. Nothing was removed. If Navpaky isn't running, start it from the Start menu. | Не вдалося перейти на копію для всіх користувачів. Нічого не видалено. Якщо Navpaky не працює, запустіть його з меню «Пуск». |
| `DuplicateStillRunning` | The copy installed just for you is still running, so nothing was removed. Close that copy. Navpaky can offer to remove it again after its next start. | Копія, встановлена лише для вас, досі працює, тому нічого не видалено. Закрийте її. Navpaky зможе знову запропонувати її видалити після наступного запуску. |
| `DuplicateNotRemoved` | The copy installed just for you couldn't be removed and is still installed. Navpaky can offer to remove it again after its next start. | Копію, встановлену лише для вас, не вдалося видалити, і вона досі встановлена. Navpaky зможе знову запропонувати її видалити після наступного запуску. |
| `DuplicateUnconfirmed` | Navpaky couldn't confirm that the copy installed just for you was removed. Some of its files may be left, or the removal may still be running. Keep using the copy for all users. The removal doesn't delete your settings or data. | Не вдалося підтвердити, що копію, встановлену лише для вас, видалено. Можливо, залишилися деякі її файли або видалення ще триває. Користуйтеся копією для всіх користувачів. Це видалення не стирає ваших налаштувань і даних. |
| `MovedClose` (existing) | Close | Закрити |

`DuplicateChanged` also covers a failed check and keyboard hooks that couldn't be installed, so it says only that the copies may have changed. "Not now" shows no message.

### D8. Windows APIs, threads and security
- **Registry:** .NET `RegistryKey`. D1 reads, and D9 reads and writes, on the thread pool. `PassOn` writes on the UI thread. The per-user uninstall hook deletes D9's copy on its main STA thread. The install and uninstall hooks do both on their main STA thread. The existing sign-in reads and writes stay on the UI thread, and so do the mark's writes while Navpaky runs, with the two file checks for its own root.
- **Files:** `File.Exists`, `File.GetAttributes` and the shared XML manifest reader, on the thread pool, or on the hook's main thread.
- **Processes:** .NET `Process.Start` (`CreateProcessW`) and process waits, and `QueryFullProcessImageName` through the existing process check. The per-user Navpaky starts the takeover on its UI thread. As after a freeze, the all-users Navpaky waits for it on its UI thread, before it has windows or hooks. The other checks, the updater's start and the waits run on the thread pool.
- **Shortcuts:** the existing Shell Link COM code (`IShellLinkW`, `IPersistFile`), on an STA thread.
- **Window:** WPF and WPF-UI, on the UI thread. There are no UIA calls and no new P/Invoke.

Nothing here uses typed text, the engine or the keyboard hook callback. Only the UI thread changes the state of the offer and the removal. The thread pool hands it immutable results.

The change touches these areas of the security-sensitive table: `src/Navpaky.Win32/**`, auto-update and installer, and process execution. The PR therefore needs a `security-audit` review in guidance mode.
- With Windows' default permissions, only administrators can change the HKLM entry and `%ProgramFiles%\Navpaky`. The all-users app's path is fixed.
- HKCU and the profile belong to the user. Another program of that user can change them, or swap a file or folder after the last check. `Update.exe` runs unelevated with fixed arguments, so such a swap gains no new rights. A signature check wouldn't stop a swap made after it.
- Both processes check that they are unelevated before they start anything. The design uses no `runas` and **adds no elevated process**.
- The saved copy is data from the user's own HKCU. Before it's used, it must be valid and its install must pass D1's checks. Its commands must match a fixed form and are never run. `Register` no longer reads display values from HKCU. The saving, putting back and copy deletion in D9 never run elevated.
- `NAVPAKY_KEEP_DATA` can only keep data.
- Navpaky logs only exception types and fixed result codes, never exception messages. There are no new Incidents, diagnostics or telemetry. Velopack's own local log can contain paths. Navpaky's export doesn't include it, and this change doesn't alter that.

### D9. Save the per-user entry and put it back, unelevated
Owner decision, 2026-12-01: option B. The elevated setup step and `Register` get no new reads or writes of the approver's HKCU. Only an unelevated Navpaky saves the current user's entry or puts it back. `SavedInstallEntry` (Navpaky.Win32) holds the copy, and `InstallEntryKeeper` (Navpaky.App) makes the checks. Tests pass their own keys and folders.

**When.** This runs once at each start, on the thread pool, after Navpaky gets the claim. The process must be unelevated and run from `MachineRoot` or from a root that passes D1's per-user checks. Development, portable and damaged copies do nothing. Velopack's hooks don't save or put back. The order is: put back, save (per-user copy only), then D1. D6's check, and D3 after a takeover, wait for this to finish. An error is logged by type only, and D1 still runs. A takeover doesn't repeat this after D3 starts, so this Navpaky can't put back an entry that its own removal deleted.

**What a valid entry looks like.** These values must match its `InstallLocation` root exactly, apart from letter case. This is how Velopack writes them:
- `UninstallString` is `"<root>\Update.exe" --uninstall`;
- `QuietUninstallString` is the same plus ` --silent`;
- `DisplayIcon` is `<root>\current\Navpaky.App.exe`.

This check rejects mixed entries and changed commands. Navpaky never runs a saved command. It only writes it back for Windows, and only in this form. If Velopack changes the form, nothing is saved or put back until this check is updated, and the VM check must show it.

**Save.** The per-user Navpaky saves only if D1's checks pass for the entry's root, that root is its own, and the entry is valid.
- All values with their names and types are turned into JSON. It supports the registry types REG_SZ, REG_EXPAND_SZ (not expanded), REG_MULTI_SZ, REG_DWORD, REG_QWORD and REG_BINARY. With any other type or an error, nothing is written.
- The JSON is one REG_SZ value, `SavedInstallEntry` in `HKCU\Software\Navpaky`, written with one `SetValue`. If it already has the same text, nothing is written. Other readers therefore see the old copy or the new one, never half of each. If the save stops before that write or the write fails, the old value stays. This relies on Windows replacing a single value as a whole.
- With two sessions, the later write wins as a whole. There are no temporary keys for one session to delete from the other. After a power loss, Windows may have the older complete value, and the next start saves again.
- A copy that can't be parsed, or has a duplicate name, a wrong type or no `InstallLocation`, counts as no copy. The next valid save replaces it.

**Put back.** This runs at a start of either copy:
1. Read the copy and check that it's valid. Its root must pass all of D1's per-user checks: inside the profile, no links, not portable, the files and the manifest.
2. Read the HKCU entry. Go on only if it is:
   - **missing:** there is no key, or it has no `InstallLocation`, as after a write that stopped partway;
   - or it **names `MachineRoot`:** in `InstallLocation`, `DisplayIcon`, `UninstallString` or `QuietUninstallString`. A path must be that folder or inside it. This also repairs an entry that mixes both installs.

   Any other entry, including one for another folder, counts as newer and wins. If a read fails, nothing is written.
3. Right before the first write, repeat steps 1 and 2. If the copy has changed or either step fails, nothing is written.
4. Delete `InstallLocation` first, then every value that isn't in the copy. Write the saved values with their types, `InstallLocation` last. If the first delete fails, the entry is unchanged. If the process stops later and nothing else writes the entry, it has no `InstallLocation`. The next start counts it as missing in step 2 and can finish. This also covers an entry whose folder was right but whose commands named `MachineRoot`.
5. Afterwards, read the entry again and repeat D1's checks. If the install is no longer there and the entry is still exactly what was written, delete the entry. This covers an uninstall that finished in between. If they differ, or a check or the delete fails, leave the entry. D1 still rejects it.

The copy stays after it's used. Two Navpaky putting back the same copy write the same values. Repeating the check doesn't make the whole put-back atomic: another program or Velopack can still write in between. If a concurrent setup mixes in values that name `MachineRoot`, a later start repairs the entry. If two per-user installs' values are mixed, the form check stops it from being saved. A later Velopack install or in-app update may be needed to repair it.

**The HKLM display values: the race is real, and the fix is fixed values.** `WriteEntry` reads `DisplayName`, `DisplayIcon` and `Publisher` from the HKCU entry and writes them to HKLM. Only then does it delete the HKCU entry. If a put-back happens after Velopack wrote its entry and before that read, HKLM can get the per-user `DisplayIcon`, a path in the profile. Repeating a check in the unelevated Navpaky can't close this gap.

`Register` will no longer read those values. It always writes:
- `DisplayName` = `Navpaky`;
- `DisplayIcon` = `<MachineRoot>\current\Navpaky.App.exe`, from its own root argument;
- `Publisher` = `Pavlo Yeremenko`.

These are the same values Velopack writes for our package (`release.yml`, `registry.rs`), so a normal install looks the same. They replace older values when installing over an existing install. A test compares the constants with the package settings in `release.yml`. The rest of registration doesn't change: the HKCU entry is still deleted before HKLM `InstallLocation` is written. This removes an elevated read and adds no elevated HKCU access. It's the only change to the elevated step.

| Case | What happens |
|---|---|
| **First all-users install, or an update** | Setup replaces and deletes the entry as it does today. At the approver's next unelevated start, the copy is put back if the checks pass, and then D1 runs |
| **Failed or interrupted setup** | If the entry is missing or names `MachineRoot`, the next start can put it back, even if the all-users install isn't registered. D1 then offers nothing. Setup's results, exit codes and messages don't change |
| **A start during a setup** | Setup can overwrite or delete the entry again. The copy stays, so a later start after setup can put it back. Setup's HKLM display values don't come from it |
| **Per-user starts first** | It puts the entry back and saves it, then D1 runs. If the entry is still missing, nothing is saved or offered |
| **All-users starts first** | It puts the entry back, and D1 can then find both. It never saves |
| **Two sessions of one user** | Each does this itself, without a shared lock. Each save is one value, and both put back only a checked copy. The limits above cover writes at the same time |
| **D2 takeover** | The all-users Navpaky puts the entry back, if needed, before D3's first check. If that can't make D1 pass, it shows `DuplicateChanged` and removes nothing |
| **D3 removal** | The uninstall hook deletes a copy that names its own root. Velopack then deletes the files and the entry. This Navpaky doesn't put the entry back during the removal, and "removed" still needs the checks in D3 |
| **Ordinary per-user uninstall** | The hook does the same if it runs unelevated. After a successful uninstall, the files are gone, so D1's checks stop a copy that couldn't be deleted. If an uninstall leaves a complete install, it wasn't successful, and a remaining copy can be put back |
| **Reinstall into the same folder** | Velopack's new entry wins. The next per-user start replaces the copy. Until then, an old copy can put back an older `DisplayVersion` if the new entry is lost. D1 uses the version from the files |
| **Reinstall into another folder** | The new entry wins, and the first start from the new folder replaces the copy. If the new entry is lost before that, the old copy works only if the old folder still holds a complete install. D1 then finds that one, not the new one. Otherwise, nothing is put back |

The hook deletes a copy only if it names the hook's own root and the process is unelevated. Two starts could still race with this: a per-user start that saves while the copy is being deleted, or a put-back while files are being deleted. Velopack stops the per-user Navpaky processes it can open before the hook runs. Step 5 and D1's checks cover what is left. If a put-back is stopped between step 4 and step 5, the entry may name missing files, but D1 doesn't use it. After a successful uninstall, no later start can write an entry for it, even if its copy is still there.

**How long the entry can be missing.** After each all-users setup that this administrator approves, the per-user install may not be listed until their next unelevated start, and no removal can be offered. A start during setup can delay this to the start after it. If the entry is mixed, or a write stopped partway, Installed apps may show wrong or incomplete details until it's repaired. **The entry isn't put back if:**
- this code never saved it, because the registered per-user copy never ran unelevated, or the entry was already lost;
- Navpaky always runs elevated, for example with UAC off or on the built-in Administrator account;
- the install is outside the profile, or is portable, linked, damaged or deleted, or the copy or its values aren't valid.

An in-app update of the per-user copy, or a reinstall, can write a new entry. If neither happens and no later start can put it back, the install stays unlisted and gets no offer.

This isn't limited to approvers. It works for any user whose entry is lost, also if a cleanup program or the user deleted it. While the install is still complete, a later start can put it back.

**The Start-menu shortcut isn't put back.** Setup can replace the approver's own shortcut with the shared one, as it does today. The shared shortcut works, and the per-user install keeps its other ways to start.

*Rejected:*
- **Handling the approver's entry in the elevated step (option A, and the earlier D9).** Elevated code shouldn't handle data from the approver's HKCU. The unelevated app can do it instead.
- **Refusing when the approver has their own install.** Some administrators couldn't approve any all-users install or update. It would also block I4 when one person runs the wizard and approves.
- **Reading the display values again or checking them before use.** This doesn't close the gap between check and read. Fixed values don't depend on the entry.
- **Copying into a key with several values.** A save that stops partway needs slots, a pointer and cleanup, and cleanup from two sessions can clash.
- **Deleting the copy after it's put back.** Setup could delete the entry again, and the copy would be gone.
- **Leaving it as a limit.** D1 might never find the per-user install.

This stays in **this change**, because detection depends on it. It doesn't depend on I4.

### D10. Older all-users installs and the wizard
**How often this blocks the offer.** There is no usage data, so there is no reliable percentage. It depends on which copy runs:
- **The per-user copy runs.** It updates itself from the tray, or applies a downloaded update at its next start. The all-users copy changes only through the wizard. After a release or two, the all-users copy will usually be older. The offer can then appear only between an all-users update and the per-user copy's next one. After "Not now", the 7 days can easily cover that whole time, so for these users the offer could rarely or never appear.
- **The all-users copy runs.** A per-user copy that doesn't run doesn't update itself. Once the all-users copy is the same version or newer, the offer keeps working, unless the per-user copy is started later and updates. The stub can switch an on sign-in entry to the all-users copy.
- **Someone installed for all users recently with the latest wizard.** The offer is usually possible at first.
- **Velopack's setup ran after the all-users install.** If there has been a release in between, the all-users copy is usually older.

| Option | What it means | Cost |
|---|---|---|
| (a) No offer, wizard later | The current removal, with no wizard change scheduled | Smallest. The offer may rarely appear, and this account can't update the all-users copy with the wizard |
| **(b) A separate wizard change, also before the first release** | This change, then the wizard fix | Small to medium, with its own tests and VM checks. This change stays easier to review |
| (c) The wizard fix in this change | Both in one PR | The same work, in a larger change that mixes removal with the wizard's modes, data and choices |
| (d) Only a window with steps | Without a wizard fix, the only complete steps from this account are to uninstall the per-user copy and then update the all-users one | Smaller, but for a time only the older copy is installed. It could start and open newer data, so no text can promise that this is safe |
| **(b) + (d)** | The wizard can update the all-users copy from this account, and a window tells the user about it | The window adds about 2 tasks to the next change. Users are told how to unblock the offer, but updating still needs an administrator |

**Recommended: (b), with the (d) window in that change.** Without the window, a user whose per-user copy runs wouldn't know that the all-users copy needs an update. The window's steps work only with the wizard fix, so the two must ship together. Both changes are merged before the first release, so every released wizard has this mode. An older wizard still can't do it. (b) without (d) is smaller, but the user has to find out on their own. (c) has the same result, but makes the riskier removal harder to review.

**Next change: `update-all-users-beside-own-install`.** The owner approved this direction on 2026-12-01. It gets its own proposal after this change is merged and archived, and its code needs a separate approval. This is the smallest safe behavior for it:
1. **When:** the wizard finds the user's own install as it does today. An all-users install is registered at `MachineRoot`, its version can be read, and this wizard's version is newer. Otherwise, the wizard works as it does today. An install that can't be read or is damaged keeps today's rule.
2. **Modes:** "Just for me" stays selected, and "For all users" is also available. If the user chose "Start fresh", "For all users" is unavailable, because both copies use the same data. The user must go back and choose "Use previous settings".
3. **"For all users" only updates the all-users files.** The folder is fixed. The wizard skips Options and goes from Folder to Installing. Its kept settings, language, sign-in, desktop shortcut and data choices aren't applied. Its interface language affects only the wizard.
4. **No choices are handed over.** The wizard writes no new hand-off file and deletes an old one in its own account first. If it can't, it starts nothing. It doesn't expect an acknowledgement or run the install hook again. The elevated step exits with 0 only after the install is registered, so only then is the update successful. The existing messages for a failed or unregistered install apply. The step also refuses this mode if the install is no longer registered or isn't older. It repeats that check right before `Setup.exe` starts and sets up no sign-in. So an older wizard can't downgrade it in this mode.
5. **The user's own install:** its root, settings, data, Run value, `StartupApproved` and Active Setup mark aren't written. Setup can still replace or delete its HKCU entry if the same person approves. The unelevated wizard may then put it back right after setup, under D9's rules. I4's proposal works out the details. Otherwise, D9 puts it back at a later start if its conditions allow it. The elevated hook finds no new choices. With another approver, a leftover hand-off file in that approver's profile is handled as Context describes. Velopack's hook may write a new install marker in the approver's data folder. It isn't a user setting. A data question still open from an earlier uninstall then keeps the data.
6. **Start-menu shortcut:** when the same person approves, Velopack can replace their own shortcut. Before the update, the unelevated wizard remembers whether it points into their per-user root. After the elevated step has stopped, also after a failure, it puts that shortcut back in its own account. This isn't done elevated. If that fails, the Done page says so; after a failed update, the failure stays the main message. With another approver, D9's limit applies.
7. **After the update:** every all-users Navpaky is closed first, as in today's update. The Done page says that the all-users copy was updated. "Start Navpaky now" starts the all-users launcher and is off by default, so it doesn't switch the user's copy without asking. If one Navpaky is already running, the second start exits. The removal can be offered after the next normal start of either copy, if the versions allow it.

**The wizard's texts** (the first replaces the current reason only in this new state; the last is shown only if putting the shortcut back fails):

| Where | English | Ukrainian |
|---|---|---|
| Both installs | Navpaky is installed for all users and also just for you. "Just for me" reinstalls your copy. "For all users" updates only the copy for all users; an administrator's approval is needed. Your copy, data and sign-in choice will stay the same. | Navpaky встановлено і для всіх користувачів, і лише для вас. «Лише для мене» перевстановлює вашу копію. «Для всіх користувачів» оновлює тільки копію для всіх користувачів; для цього потрібен дозвіл адміністратора. Ваша копія, дані та вибір щодо запуску під час входу не зміняться. |
| Start fresh | You chose "Start fresh", so only your copy can be reinstalled. To update the copy for all users, go back and choose "Use previous settings". | Ви вибрали «Почати з початку», тому можна перевстановити лише вашу копію. Щоб оновити копію для всіх користувачів, поверніться й виберіть «Використати попередні налаштування». |
| Done | The copy for all users was updated. Your copy, data and sign-in choice stayed the same. | Копію для всіх користувачів оновлено. Ваша копія, дані та вибір щодо запуску під час входу не змінилися. |
| Shortcut not put back | The copy for all users was updated, but your Start-menu shortcut couldn't be put back. Your copy, data and sign-in choice stayed the same. | Копію для всіх користувачів оновлено, але ваш ярлик у меню «Пуск» не вдалося повернути. Ваша копія, дані та вибір щодо запуску під час входу не змінилися. |

"Your copy … will stay the same" in the first text applies to "For all users". The next proposal shows it only under that mode. "Just for me" keeps its existing behavior, including its choices.

**The window's text**, only when both versions can be read and the all-users one is older. D1's other conditions and D6's timing apply:

| Part | English | Ukrainian |
|---|---|---|
| Title | Navpaky is installed twice | Navpaky встановлено двічі |
| Text | This PC has one copy of Navpaky for all users and another just for you. The copy for all users is older, so Navpaky can't offer to remove yours yet. To update it, get the new version, run the install wizard and choose "For all users". If it offers "Use previous settings", choose that. You'll need an administrator's approval. After the update and the next start, Navpaky can offer to remove your copy. | На цьому ПК одна копія Navpaky встановлена для всіх користувачів, а інша — лише для вас. Копія для всіх користувачів старіша, тому Navpaky поки не може запропонувати видалити вашу. Щоб оновити її, завантажте нову версію, запустіть майстер встановлення й виберіть «Для всіх користувачів». Якщо він запропонує «Використати попередні налаштування», виберіть це. Знадобиться дозвіл адміністратора. Після оновлення й наступного запуску Navpaky зможе запропонувати видалити вашу копію. |
| Buttons | Get the new version; Not now | Отримати нову версію; Не зараз |

"Get the new version" only opens the fixed releases page. It doesn't start an update or set the 7 days. If the page can't be opened, the window stays open. "Not now" or closing it uses the same `DuplicateOfferAfter`, so the removal offer can appear up to 7 days later, even after an update. A wizard with the per-user copy's version or a newer one must be on that page. A test build outside the releases page can't promise that. If the downloaded wizard is older than the per-user copy, the removal still isn't offered.

**Size:** about 12 tasks:
- 6 code tasks for the wizard;
- 2 code tasks for the window;
- 2 VM checks: one for the wizard, with the same and another approver, its failures and what must stay unchanged, and one for the window through to the removal offer;
- 2 for the full checks, docs and review.

**Order:** this change is I3, and it adds D9. The wizard change is I4. Both are merged before the first release (owner decision). I4 depends on I3 because the same person can be both the wizard user and the approver.

### D11. The all-users entry's own key name

The all-users Installed apps entry is written under its own key name, `Navpaky`, in `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall`. Velopack's per-user entry keeps its name, `navpaky-app` in HKCU, because Velopack names it after the pack id. This replaces the part of add-machine-wide-install D3 that gave both entries the same key name.

**Why:** Installed apps merges entries that have the same key name. In the VM, an account with both installs saw one row in Settings. Programs and Features showed two rows, but both opened the all-users entry and asked for an administrator. So the per-user install couldn't be uninstalled from Installed apps, which the spec allows.

- `MachineInstall` writes, checks and removes the HKLM entry under `Navpaky`. It still deletes the current user's Velopack entry under `navpaky-app` before it writes `InstallLocation`.
- Setup reads the user's entry under `navpaky-app` in HKCU and the all-users entry under `Navpaky` in HKLM. The wizard's check for a per-user install still reads only HKCU.
- An HKLM entry under `navpaky-app` isn't removed or moved. No build has been released, so no PC has one. A lab VM that has one uninstalls that build first.

## Risks / Trade-offs

- [The all-users install is older, and its user can't update it with the wizard while they also have a per-user install.] → D10 says how often this blocks the offer. I4 is approved as a direction and merges before the first release, once its own proposal is approved. Until then, it can be updated from an account without a per-user install. Uninstalling the per-user install first keeps the data, but the older version may not read all of it.
- [The approver's entry is missing or wrong after an all-users setup or failure.] → Their next unelevated start can put it back. A start during setup can delay that to the start after it. Until then, the install may not be listed correctly, and nothing is offered. D9 lists the cases where it isn't put back.
- [Velopack, setup or another session writes the entry at the same time.] → The checks are repeated before and after writing, but they aren't atomic. The copy is one value, so it never mixes two saves. An entry that still names `MachineRoot` can be repaired later. One that mixes two per-user installs isn't saved, but may stay wrong until an update or a reinstall.
- [A cleanup program or the user deleted the entry on purpose, but the install is still complete.] → D9 can put it back. This isn't limited to approvers.
- [The package name, publisher, main program or Velopack's entry format changes.] → The fixed HKLM values and D9's format check must change with it. A test compares the HKLM values with `release.yml`. A format that no longer matches stops saving and putting back.
- [The approver's own Start-menu shortcut is replaced by the shared one.] → It isn't recreated. The shared shortcut works.
- [With both installs, an older all-users Navpaky can open newer data.] → Already possible today. This change only avoids starting a removal in that state.
- [Per-user installs that are damaged, outside the profile or reached through a link aren't offered for removal.] → This avoids removing another user's install. Installed apps can still be used where the uninstaller works.
- [Files are left after the HKCU entry is gone.] → Navpaky doesn't report success, but no later start can offer a cleanup.
- [A power loss during the removal leaves the HKCU entry and the saved copy after the files are gone.] → Installed apps keeps a per-user row with no app, and its Uninstall does nothing. No data is lost and no offer appears. Recovery: run Velopack's own setup, choose Repair, then uninstall from Installed apps.
- [The installs change between the last check and the end of the uninstall.] → There is no shared lock, so D3's limits apply. The flag still keeps the data.
- [The process check misses a process whose path it can't read.] → This limit already exists. If such a process keeps the app or launcher in place, the result isn't success.
- [Another program deletes the sign-in entry, and the per-user Navpaky doesn't start before the stub runs.] → The earlier choice can't be known, so D4's default applies.
- [Windows, Velopack or WPF-UI behaves differently than their source or documentation suggests.] → The VM checks must pass before `ready`. They cover the inherited environment variable, the Active Setup mark, focus, saving and putting back the entry, its format, setup during a start, the silent uninstall, the fallback folder and the delayed deletion.

**Follow-ups, not in this change:**
- Keep the per-user install's data and sign-in choice when the same account uninstalls the all-users one.
- Don't let the wizard accept a stale entry and the fallback folder's `Update.exe` as an install.

## Migration Plan

There is no data to migrate. Merge this before the first release, so that every released build can save its entry and has the new uninstall hook. Before the first release, a revert is enough. After it, reverting would bring back the hook that turns sign-in off and offers to delete the shared data, so don't release that while users can have both installs.

Merge I4 after this change and also before the first release, once its own proposal is approved. No released build may have only this change.

Don't split this change. D9 stays in it because detection needs the entry. Its fixed HKLM values must ship together with putting back, or the race in D9 could write per-user values to HKLM. The removal is safe only with the new uninstall hook, and the sign-in choice survives only if the per-user install recorded it earlier.
