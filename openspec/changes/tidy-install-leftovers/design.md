# Design

## Context

See proposal.md for why. Terms follow `resolve-duplicate-install` (I3): "per-user install", "all-users install", `MachineRoot` (`%ProgramFiles%\Navpaky`), the HKCU entry `navpaky-app`, the saved copy `SavedInstallEntry` in `HKCU\Software\Navpaky`, and D1's usable-install checks (`PersonalInstall.At`).

What the code and the I3 VM run show:

- **Velopack's uninstall** deletes the root's contents, then the HKCU entry, then starts a delayed delete of the root. A power loss between the first two steps leaves the entry, usually `Update.exe` (it was running) and nothing else. The entry's Uninstall then runs an updater that has nothing to remove. I3's VM run (6.7) saw exactly this; a Velopack Repair recovered it by hand.
- **The fallback folder.** An all-users Navpaky that starts or checks for updates makes Velopack's locator copy `Update.exe` into `%LOCALAPPDATA%\navpaky-app` and write its log there. That is also Velopack's default per-user root. The VM run saw this folder come back with only the updater after a per-user uninstall.
- **The wizard** (`InstallLookup.Existing`) counts the user's entry as an install when its folder holds `Update.exe`. A stale entry plus the fallback folder therefore locks the wizard to "Just for me" in that folder, as a reinstall. `InstallTarget.Check` already needs `Update.exe` and `current\Navpaky.App.exe` before it treats a folder as holding Navpaky, so a folder with only the updater is refused as "not empty" when it is picked or remembered.
- **Velopack's own setup** shows "already installed" with Repair for a folder that holds only `Update.exe`, with or without an entry. That is Velopack's code; Repair installs normally. This change doesn't alter it.
- **The all-users uninstall hook** (`Program.Uninstall(machine: true)`) runs elevated as the approving administrator, after `MachineHooks.BeforeUninstall`. It calls `Uninstaller.Run`: delete the Run value and `StartupApproved`, remove the desktop shortcut into `MachineRoot`, then ask the data question for `%APPDATA%\Navpaky` and `%LOCALAPPDATA%\Navpaky`. A per-user install of the same account shares all three. Velopack runs the hook on the process's main thread, which is STA (`[STAThread] Main`).
- **`PackageManifest.Read`** returns `null` on `IOException`, `UnauthorizedAccessException` and `XmlException`, and writes nothing.

## Goals / Non-Goals

**Goals:**
- Remove an orphan per-user entry and its saved copy without ever removing the entry of an install that works, is being updated, or sits on a folder that can't be checked.
- Make the wizard ignore the updater-only folder as an install, and let it install there.
- Keep the same account's per-user install working (sign-in, shortcut, data) after the all-users install is uninstalled.
- Leave a type-only trace when a manifest can't be read.

**Non-Goals:**
- Changing Velopack's own setup dialog, or stopping the all-users copy from creating the fallback folder (it comes from Velopack's locator; see Risks).
- Changing another account's registry from the uninstall: when another administrator approves, the hook runs in the approver's account. The requester's sign-in entry is repaired at their next per-user start instead (D5).
- Deleting leftover files. Only registry values are removed.
- I4 (`update-all-users-beside-own-install`) and the removal of an older all-users copy.

## Decisions

### D1. Remove an orphan per-user entry at start

`InstallEntryKeeper` gets one more step, `Tidy`, run first in `InstallEntryStartup` (order: tidy, put back, save, then I3's D1). It runs under the same gate as put-back: unelevated, and started from `MachineRoot` or from a usable per-user install. After a power loss in the removal, only the all-users copy can start, so that is the copy that tidies in practice; the per-user gate costs nothing and keeps one rule.

**Provably gone.** A root R is gone when all hold:
1. R is a full path inside the user profile, not the profile itself and not `MachineRoot`;
2. every folder from R (or its nearest existing ancestor) up to the profile exists as a normal folder, not a link or junction;
3. R holds neither `Navpaky.exe` nor a `current` folder (R itself may be missing).

Any error while checking means "not gone". Why each part:
- Inside the profile: the profile is mounted whenever the user is signed in. A folder on another drive can look missing only because the drive isn't attached.
- No links: a link's target can be offline or belong to someone else.
- Launcher *and* `current` missing: during a Velopack update `current` is briefly swapped, but the launcher stays; during a fresh install or Repair the old root may be renamed away, and the old entry is replaced at the end anyway. Neither is a working install that loses its entry.
- `Update.exe` and `packages` don't count: Velopack's uninstall can't delete a running updater, and the fallback folder holds one.

**Entry.** `Tidy` reads the HKCU entry. It goes on only if the entry has I3's expected form (`InstallEntryValues.HasExpectedForm`: one root in `InstallLocation`, both uninstall commands and the icon) and its root is gone. Right before deleting, it reads the entry again and checks again; the key is deleted only if the values are unchanged (`UserInstallEntry.Delete`). A lost or mixed entry is left to I3's put-back.

**Saved copy.** Independently, a saved copy whose root is gone by the same rule is deleted. Such a copy can never be put back (I3's put-back needs a usable root), so removing it loses nothing; a reinstall into that folder saves a new one at its first start.

The order matters: tidy runs before put-back, so a copy for a gone root can't be written back as a fresh orphan. All of it runs on the thread pool, inside the start's existing task; errors are logged by type only (`InstallEntryStartup.Try`).

*Rejected:*
- Doing it in the all-users copy only: same result in practice, but a second gate to test.
- Requiring a missing root folder: the updater usually stays, so the orphan would rarely be removed.
- Deleting the leftover `Update.exe` or folder: the folder may be the all-users copy's fallback (I3 D3).
- Removing an orphan only right after a D3 removal: a power loss means that Navpaky isn't running any more to do it.

### D2. The wizard ignores the updater-only folder as an install

- `InstallLookup.Existing` counts the user's own entry only when its folder holds Navpaky as `InstallTarget` already defines it: `Update.exe` **and** `current\Navpaky.App.exe`. The check moves to one shared helper, used by both. The all-users entry keeps today's rule (`Update.exe` under `MachineRoot`): a damaged all-users install still locks the wizard to "For all users", which repairs it; only administrators can write there.
- `InstallTarget` accepts a folder that holds only Velopack's leftovers as empty: `Update.exe` and `packages`, with no `current` and no `Navpaky.exe`. Its verdict is then as for an empty folder (writable, space), and there are no extras to warn about. `Update.exe` must be a file and `packages`, if present, a folder: a file named `packages` is the user's. Anything else in the folder keeps today's "not empty".
- **The names, from Velopack 1.2.161's source (tag `1.2.161`):** `WindowsVelopackLocator.cs` creates `<LocalAppData>\<AppId>\packages` and copies `Update.exe` there when the root isn't writable. Its log goes to `<LocalAppData>\velopack\velopack_<AppId>.log` (same file, and `logging.rs` for the updater), not into the fallback folder. Velopack's setup (`commands/install.rs`) treats any non-empty root as "already installed"; in silent mode it renames the old folder away and installs into an empty one, so the leftovers don't stay.
- Velopack's setup runs with `--silent --installto`, so its "already installed" dialog doesn't appear; the VM check confirms that the install into such a folder succeeds and the fallback updater is replaced.

The wizard runs these checks on the UI thread through `IFolderProbe`, as today.

*Rejected:* treating any folder with a stale entry as empty: a folder with user files must stay refused.

### D3. All-users uninstall beside a per-user install

A new small class, `AllUsersLeaving` (Navpaky.App), decides what the all-users uninstall hook does with the shared sign-in entry, desktop shortcut and data, in the account the hook runs in. Tests pass its steps.

**Own per-user install.** The folders the HKCU entry and the saved copy name. The install is *found* when `PersonalInstall.At` finds either one usable (the saved copy matters because the setup this approver ran may have deleted their entry, and only an unelevated start puts it back). There is *none* only when each of them names nothing or a folder that is provably gone (`PersonalInstall.IsGone`, D1). Anything else is *can't tell*: an entry or copy for a damaged install, a saved copy that is there but damaged (it may still name an install), an unreadable manifest, a folder outside the profile or behind a link, or the entry still naming `MachineRoot` after a failed registration. Such an install may still share the data, and `At` hides its errors as "not usable", so only a positive "gone" allows the cleanup.

| Own per-user install | Sign-in entry and desktop shortcut | Data question |
|---|---|---|
| Found | `SignInLaunch.PassTo(<root>\Navpaky.exe)`; `UserDesktopShortcut.PassTo(MachineRoot, <root>)` | No |
| None | Today's cleanup (`Uninstaller.CleanUp`) | Yes, as today |
| Can't tell (an error, or a folder neither usable nor gone) | Left as they are | No |

`PassTo` keeps the user's choice: a missing Run value stays missing, Task Manager's `StartupApproved` isn't touched, and a shortcut changes only if it points into `MachineRoot` and the per-user launcher exists. The Active Setup mark isn't touched: the HKLM component goes with the uninstall, and I3's per-user uninstall hook clears the mark later when no all-users install is left. "Can't tell" mirrors I3's D5: keeping data is the safe side.

**Elevation.** The hook already writes this account's HKCU (the Run value) and may delete its data. The new code only reads the same account's entry and saved copy, checks files in its profile, and points that account's Run value at a launcher in its own profile. Windows starts the Run value unelevated as that user, so this grants nothing. A bad entry can at most make the hook keep data and pass the sign-in entry on to a folder that passed D1's checks. It runs on the hook's STA thread; the shortcut needs it.

*Rejected:*
- Deciding in the unelevated step before UAC and passing a flag: when another administrator approves, the flag would describe the requester while the hook acts on the approver's data.
- Repairing the Run value only at the next per-user start: the value would name a missing launcher until the user starts Navpaky by hand, so sign-in launch would stop for the account that uninstalled. D5 adds that repair as a complement for the accounts the hook can't reach, not as a replacement.

### D5. Repair the sign-in entry at a per-user start

At each start, an unelevated Navpaky running from a usable per-user install (I3's put-back gate, without the all-users folder) checks the current user's Run value. If it is a string that names a program of the all-users install, `MachineRoot\Navpaky.exe` or `MachineRoot\current\Navpaky.App.exe` (quoted or not, letter case ignored), and that file is missing, it points the value at `<own root>\Navpaky.exe`. The second form is what Navpaky's own settings switch writes: it records the running app's path, not the launcher's (found in the VM check 5.4). A missing value stays missing, and `StartupApproved` isn't touched, so "off in Task Manager" stays off. While the all-users launcher exists, nothing changes: the entry still works, and I3's D4 may have passed it there on purpose.

This covers the account that asked for the uninstall when another administrator approved it, and any all-users install removed without our hook (files deleted by hand). It runs in the start's thread-pool task as its own step (order: tidy, put back, save, repair sign-in, then I3's D1); an error is traced by type and doesn't stop the other steps. Until that account starts its per-user Navpaky by hand once, launch at sign-in starts nothing.

A new `SignInLaunch.PassFrom(fromExe, toExe)` in Navpaky.Win32 holds the comparison and the write, so the rule is tested with test hives.

*Rejected:* checking HKLM for a left all-users install instead of the launcher file: a registered install with a missing launcher starts nothing either, and the file check is one call.

### D4. Trace on a manifest read error

`PackageManifest.Read` keeps returning `null` and adds `Trace.WriteLine($"Navpaky could not read an install manifest: {e.GetType().Name}")`, the same form as the other type-only lines. Paths can name the user profile, so the message and path stay out (AGENTS.md privacy rules).

## Risks / Trade-offs

- [A tidy and a Velopack install or uninstall run at the same moment.] → The entry is deleted only if unchanged since the last check, and only when the launcher and `current` are both missing. A later Velopack install or update writes the entry again. The checks and the delete aren't atomic, as in I3.
- [An install inside the profile is moved or renamed by hand.] → Its old entry names a folder without the app and is removed. The moved copy was already not listed correctly.
- [The fallback folder keeps coming back.] → The all-users copy recreates `Update.exe` there through Velopack's locator, and Velopack's own setup still shows "already installed" with Repair. The wizard no longer trips over it, and Repair works. Avoiding the folder would need a change to how the all-users copy uses Velopack's update manager; not in this change.
- [Another administrator approves the all-users uninstall.] → The hook acts on the approver's account, as the spec already says. The requester's per-user install keeps its files and data; its Run value is repaired at its next start (D5), but until the user starts it by hand once, sign-in launch starts nothing.
- [A per-user copy starts while an all-users setup has renamed `%ProgramFiles%\Navpaky` away (Velopack's setup does this before installing over a folder).] → D5 sees no all-users launcher and moves a sign-in entry that names it to the per-user launcher. The entry then starts a working copy of the user's own; I3's removal passes it back to the all-users install later. Accepted: no choice is lost and nothing stops working.
- [The approver's per-user install is unlisted and was never saved.] → The hook can't find it and asks the data question as today. "No" keeps the data.
- [Windows or Velopack behaves differently than the source suggests.] → The VM checks cover the power-loss orphan, the updater-only folder in the wizard, and the all-users uninstall with and without a per-user install.

## Migration Plan

Nothing to migrate. Merge before I4 and before the first release. A revert is enough before the release.
