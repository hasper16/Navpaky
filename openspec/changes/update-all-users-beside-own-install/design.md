# Design

## Context

See proposal.md for why. The direction, the texts and the smallest safe behavior come from `resolve-duplicate-install` design D10 (archived 2026-12-07), approved by the owner on 2026-12-01. This design fixes the details D10 left to this change. Nothing was run for this proposal; the facts below come from the code at `5958460`.

**Wizard (`src/Navpaky.Setup`).**
- `InstallLookup.Existing` returns the per-user install when its folder holds Navpaky (I3a), else the all-users one. With both, it returns only the per-user one, so the all-users install and its version are never seen. `WizardViewModel` locks the mode whenever `Existing` is not null (`ModeLocked`), and the Folder page shows `FolderModeMine`.
- The pages are `Language, Licence, WelcomeBack, Folder, Options, Installing, Done`. The mode radios are on the Folder page. A page is skipped by leaving it out of `Pages`; Next on Options starts the install.
- `SetupRunner.RunAsync` writes the hand-off of choices (`install-choices.json` in `%LOCALAPPDATA%\Navpaky`) first, then for all users starts the wizard's own exe elevated with `--all-users-setup <attempt> on|off`.
- `MachineSetup.RunAsync` (elevated) sets up sign-in for all users only when no install is registered, closes Navpaky under `MachineRoot`, runs Velopack's `Setup.exe --silent --installto <MachineRoot>`, then `MachineInstall.Register` with the manifest version. It has no version check. Exit codes: 0 ok, 1 failed, 2–5 the existing special cases.
- After the install, `Finish` runs the install hook again (`RunHookAgain`) when there is no acknowledgement. The Done page's "Start Navpaky now" is on by default and starts `<folder>\Navpaky.exe`.
- `MachineInstall.Register` removes the user's `Programs\Navpaky.lnk` that points into `MachineRoot` (Velopack's setup has just written it, replacing the user's own) and creates the shared one.

**App (`src/Navpaky.App`).** `DuplicateInstalls.Find` returns both installs only when `allUsers.Version >= personal.Version`; otherwise nothing. `DuplicateOffer` handles the 30 s delay and the 7-day wait (`DuplicateOfferAfter`); `App.AskToRemoveDuplicate` shows `QuietMessage`. The releases page is `InstallSource.ReleasesPage` (`https://github.com/hasper16/Navpaky/releases/latest`).

## Goals / Non-Goals

**Goals:**
- Let the user with both installs update an older all-users copy from the wizard, changing nothing of their own.
- Make sure no wizard downgrades the all-users copy through this mode, even if things change while it runs.
- Tell a user whose all-users copy is older why no removal is offered, and how to fix it.

**Non-Goals:**
- Putting back the approver's per-user Installed apps entry from the wizard (D5).
- A version check for the ordinary all-users update without a per-user install. It stays as today.
- Updating the all-users copy from the app, or any elevation in the app.
- A per-user copy that is damaged or outside the profile, and other accounts' per-user copies.
- Velopack's own setup.

## Decisions

### D1. When the update mode applies

`InstallLookup.Existing` keeps its result. At start the wizard also reads the all-users version, only when `MachineInstall.IsUsable(MachineRoot)` holds (registered and the three files, as I3 D1), from `PackageManifest.Read(MachineRoot)`. `InstallLookup.CanUpdateAllUsers(existing, allUsersVersion, wizardVersion)` decides: the update mode applies when the existing install is the user's own and that version parses and is older than the wizard's own version. The result goes into `WizardFolders.UpdatesAllUsers`.

**The wizard's own version.** `release.yml` builds the wizard with `-p:Version=$VERSION`, the same value as `vpk pack --packVersion`. The wizard reads it from its `AssemblyInformationalVersion` (`SetupVersion.Own`); the `+<build metadata>` suffix the SDK may add is ignored by the comparer. A local build has the default `1.0.0`; the VM checks build the wizard and the package with matching versions.

**Comparing versions.** Setup doesn't reference Velopack (only App does), and adding it for one comparison isn't worth a dependency in the elevated process. A small SemVer 2.0 precedence comparer goes into `Navpaky.Core` (pure: numeric major.minor.patch, then pre-release identifiers, build metadata ignored; anything else doesn't parse). A test in `Navpaky.App.Tests` checks that it orders a fixed list of versions the same way as Velopack's `SemanticVersion`, so the wizard and the app agree on "older".

Otherwise the wizard works as today: an all-users install that isn't usable, has no readable version, or is the same or newer keeps "Just for me" locked with `FolderModeMine`.

*Rejected:* using HKLM `DisplayVersion`: it can be wrong after an unregistered update (I3 D1). Requiring only `IsRegistered`: a damaged all-users copy should be repaired from an account without a per-user install, as today.

### D2. Folder page and Start fresh

In the update mode `ModeLocked` is false, "Just for me" is the default, and the reason text is `FolderModeBoth` (D7). If the user confirmed Start fresh, "For all users" is disabled and the text is `FolderModeFresh`; switching back to "Use previous settings" enables it again. Selecting "For all users" shows `%ProgramFiles%\Navpaky`, fixed, with I2's folder rules (the folder holds Navpaky, so it isn't refused as not empty).

`Pages` is computed from the selected mode: in update mode with "For all users", Options is left out, so Next on Folder starts the install. Back from Installing isn't possible today, and Back from Folder goes to WelcomeBack as today.

### D3. No choices handed over

The wizard's `bool forAllUsers` becomes `InstallMode { JustForMe, AllUsers, AllUsersUpdate }`, so an update can't be combined with "Just for me". In `AllUsersUpdate`, `SetupRunner`:
- it deletes `install-choices.json` in the user's `%LOCALAPPDATA%\Navpaky` instead of writing it; if the file exists and can't be deleted, it returns "failed" before any process starts. A missing file is fine;
- it starts the elevated step with `--all-users-setup <attempt> update` (a third value in place of `on|off`);
- `Finish` doesn't run `RunHookAgain` and doesn't wait for an acknowledgement; `Settle` still deletes any acknowledgement files, as today.

The elevated Velopack install hook then finds no hand-off file in the approver's profile and only writes a new install marker there (I3 Context step 3). With the same person approving, that is the user's own marker; it isn't a setting (Risks).

*Rejected:* writing a hand-off with "no changes": the hook has no such state, and adding one touches the hook for no gain.

### D4. The elevated step's check

`MachineSetup.RunAsync` parses `update`. In that mode, right before `Setup.exe` starts (after closing the all-users copies), it requires `MachineInstall.IsRegistered()` and a manifest version under `MachineRoot` that is older than its own version (D1). Otherwise it returns a new exit code 6 (`NotOlder`) and has changed nothing except closing all-users copies, which restart as after any update attempt. `signInForAll` is null in this mode, so no Active Setup or Run value is written for others. Registration after a successful setup is unchanged; exit 0 still means registered.

The wizard maps 6 to the existing `InstallFailed` message ("The install failed. Everything is as it was before.") with Retry and Close. A Retry repeats the same check and fails the same way; Close and a new wizard run then sees the new state. This race needs another administrator acting during the wizard, so no new text is added.

The check repeats D1 elevated because the unelevated wizard's result can be stale and the argument comes from a process the user controls; the elevated side never trusts it for the version.

*Rejected:* adding the version check to every all-users update: changes I2's behavior (a same-version repair through the wizard works today) and isn't needed for this change.

### D5. The user's own install and its Installed apps entry

The wizard writes nothing of the per-user install. When the same person approves, Velopack and `Register` still replace and then delete their HKCU `navpaky-app` entry, as in any all-users setup they approve (I3 Context). The wizard does **not** put it back: I3's D9 puts it back at the next unelevated start of either copy, and the removal offer's check waits for D9 at that start (I3 D6), so the offer still sees both installs. Until then the per-user copy isn't listed in Installed apps. Putting it back from the wizard would move `InstallEntryKeeper` and its checks from App into Win32 for a gap that the next start already closes.

### D6. Start-menu shortcut

Before starting the elevated step in update mode, the unelevated wizard records, through `IOwnShortcut` (`StartMenuShortcut` in the app, a fake in tests), whether the user's `Programs\Navpaky.lnk` exists and targets `<per-user root>\Navpaky.exe`, using `DesktopShortcut.TargetOf`. After the elevated step has stopped, whatever its result, if it was recorded and the shortcut no longer targets that file (missing, or now pointing into `MachineRoot`), the wizard recreates it in its own account with `DesktopShortcut.Create`. With another approver it still points there, so nothing is written. A failure is shown as `DoneShortcutNotBack` on a successful update; after a failed update the failure message stays and the shortcut failure is only traced (type only).

The shared shortcut in `CommonPrograms` stays, so the Start menu shows two "Navpaky" entries for this user until the per-user copy is removed. This matches the state with both installs before I4.

Threading: the wizard's install flow already runs on the UI thread with awaits; the shortcut uses COM (`IShellLink`) on that STA thread, as `DesktopShortcut` does today.

### D7. Done page

In update mode, `StartNow` defaults to false and the Done text is `DoneAllUsersUpdated`. Finish starts `MachineRoot\Navpaky.exe` when checked (the folder of this mode). If a Navpaky already runs in the session, the second start exits (I3).

### D8. The window in Navpaky

`DuplicateInstalls.Find` returns both installs whatever their versions, under the same D1 conditions from I3 (unelevated, running from one of the two roots, both usable, both versions readable), and `InstallPair.MayTakeOver` holds the version rule. `InstallEntryStartup.FindAsync`, which the takeover and the removal use, still returns only a pair that may take over; the offer uses the new `FindBothAsync`. `DuplicateOffer` timing and the 7-day wait apply to both. For a pair that may not take over, `DuplicateOffer` calls `explain` instead of `ask`, and `App.ExplainOlderAllUsers` shows `QuietMessage` (no focus, not topmost, taskbar button, non-modal, as I3 D6) with `DuplicateTitle`, `DuplicateOlder` and the buttons `DuplicateGetNew` and `LocationNotNow`:
- "Get the new version" opens `InstallSource.ReleasesPage` with the shell, as the existing callers at `App.xaml.cs` do. On success the window closes and no wait is set; on failure it is shown again, so it stays until an answer counts.
- "Not now" or closing sets `DuplicateOfferAfter = now + 7 days`.
- Exit or restart while it is open doesn't count as "Not now" (I3 D6).

Main thread: the check runs on the thread pool, the window on the UI thread, as I3's offer.

### D9. Texts

From I3 D10, unchanged. No placeholders. Setup keys go into `Navpaky.Setup/Strings.resx` and `Strings.uk.resx`; App keys into `Navpaky.App/Strings.resx` and `Strings.uk.resx`.

| Key | English | Ukrainian |
|---|---|---|
| `FolderModeBoth` (Setup) | Navpaky is installed for all users and also just for you. "Just for me" reinstalls your copy. "For all users" updates only the copy for all users; an administrator's approval is needed. Your copy, data and sign-in choice will stay the same. | Navpaky встановлено і для всіх користувачів, і лише для вас. «Лише для мене» перевстановлює вашу копію. «Для всіх користувачів» оновлює тільки копію для всіх користувачів; для цього потрібен дозвіл адміністратора. Ваша копія, дані та вибір щодо запуску під час входу не зміняться. |
| `FolderModeFresh` (Setup) | You chose "Start fresh", so only your copy can be reinstalled. To update the copy for all users, go back and choose "Use previous settings". | Ви вибрали «Почати з початку», тому можна перевстановити лише вашу копію. Щоб оновити копію для всіх користувачів, поверніться й виберіть «Використати попередні налаштування». |
| `DoneAllUsersUpdated` (Setup) | The copy for all users was updated. Your copy, data and sign-in choice stayed the same. | Копію для всіх користувачів оновлено. Ваша копія, дані та вибір щодо запуску під час входу не змінилися. |
| `DoneShortcutNotBack` (Setup) | The copy for all users was updated, but your Start-menu shortcut couldn't be put back. Your copy, data and sign-in choice stayed the same. | Копію для всіх користувачів оновлено, але ваш ярлик у меню «Пуск» не вдалося повернути. Ваша копія, дані та вибір щодо запуску під час входу не змінилися. |
| `DuplicateOlder` (App) | This PC has one copy of Navpaky for all users and another just for you. The copy for all users is older, so Navpaky can't offer to remove yours yet. To update it, get the new version, run the install wizard and choose "For all users". If it offers "Use previous settings", choose that. You'll need an administrator's approval. After the update and the next start, Navpaky can offer to remove your copy. | На цьому ПК одна копія Navpaky встановлена для всіх користувачів, а інша — лише для вас. Копія для всіх користувачів старіша, тому Navpaky поки не може запропонувати видалити вашу. Щоб оновити її, завантажте нову версію, запустіть майстер встановлення й виберіть «Для всіх користувачів». Якщо він запропонує «Використати попередні налаштування», виберіть це. Знадобиться дозвіл адміністратора. Після оновлення й наступного запуску Navpaky зможе запропонувати видалити вашу копію. |
| `DuplicateGetNew` (App) | Get the new version | Отримати нову версію |

`DuplicateTitle` and `LocationNotNow` exist. The wizard's "Start fresh" and "Use previous settings" labels must match the quoted names; task 1.1 checks the existing keys and adjusts the quotes, not the labels, if they differ.

### D10. Windows APIs, threads and security

- No new Win32 imports. Reads: HKLM entry (`MachineInstall`), files under `MachineRoot`, the user's shortcut. Writes: unelevated, only `install-choices.json` deletion and the user's own `Programs\Navpaky.lnk`; elevated, nothing new besides the refusal path.
- The elevated step takes no path from the unelevated side; the new argument is one fixed word. The shortcut target the wizard writes is `<per-user root>\Navpaky.exe` from `InstallLookup` (the same root the wizard would reinstall into), written in the user's own account with the user's rights, so it grants nothing.
- Opening the releases page uses a fixed URL constant.

## Risks / Trade-offs

- [The same person approves, and Velopack's hook writes a new install marker in their data folder.] → It is the install id, not a setting; the user's settings and data stay. Accepted in I3 D10.
- [The per-user copy isn't listed in Installed apps between the update and the next start.] → D9 puts it back at the next unelevated start of either copy (D5). It still runs and updates.
- [Two "Navpaky" entries in the user's Start menu.] → Same as with both installs before I4; the removal ends it.
- [The wizard on the releases page is older than the per-user copy (a test build).] → The update still works, the removal stays withheld and the window comes back after 7 days. Releases are in version order, so a released wizard is never older than a released per-user copy.
- [The window comes back at every start after "Get the new version" until the user updates or says "Not now".] → D10's choice: after the update, the removal offer should come at the next start without a wait.
- [A standard user without an administrator's password sees the update mode.] → The UAC prompt fails; the existing "declined" message applies and nothing changes.
- [Windows or Velopack behaves differently than the source suggests.] → VM checks 5.3 and 5.4 cover the same and another approver, the shortcut, the refusal and the window through to the removal offer.

## Migration Plan

Nothing to migrate. Merge after I3a and before the first release, so every released wizard has the update mode (I3 Migration Plan). Before the release a revert is enough.

## Owner decisions

Approved by the owner on 2026-12-09, as recommended:
1. The wizard doesn't put back the approver's per-user Installed apps entry after the update (D5). The next unelevated start does it (I3 D9).
2. "Get the new version" sets no wait (D8). A user who updates at once gets the removal offer at the next start.
