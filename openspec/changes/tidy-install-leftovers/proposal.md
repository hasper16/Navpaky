# Proposal

## Why

`resolve-duplicate-install` (I3, archived 2026-12-07) left four gaps that its design named as limits or follow-ups. A power loss during the removal leaves a per-user Installed apps row with no app behind it. A per-user folder that holds only Velopack's updater makes the wizard lock itself to a "reinstall" of an install that isn't there. Uninstalling the all-users install turns off the sign-in entry and offers to delete the data that the same account's per-user install still uses. And a manifest that can't be read leaves no trace at all. The owner chose to close these before I4 and the first release.

## What Changes

- **Orphan per-user entry.** At each unelevated start that may put an entry back (the all-users folder or a usable per-user install), Navpaky removes the current user's per-user Installed apps entry and its saved copy when the folder they name is provably gone: inside the profile, reached without links, and holding neither the launcher nor the app folder. An entry of a working install, an install being updated, or a folder that can't be checked is never removed.
- **Updater-only folder.** The wizard counts the user's own entry as an install only when its folder holds the app, not just `Update.exe`. A folder that holds only Velopack's leftovers (the updater, the packages folder and its logs) is accepted as an empty target, so the wizard can install into it again.
- **All-users uninstall beside a per-user install.** When the account whose uninstall hook runs has a usable per-user install, the all-users uninstall passes its sign-in entry and desktop shortcut on to the per-user install and doesn't ask the data question. Without one, it behaves as today.
- **Sign-in repair at a per-user start.** When a usable per-user install starts unelevated and the user's sign-in entry names the all-users launcher, which no longer exists, the entry is pointed at the per-user launcher. A missing entry stays missing and Task Manager's choice stays. This covers an uninstall that another administrator approved.
- **Manifest read errors.** `PackageManifest.Read` writes a trace line with the exception type only when it can't read the manifest.
- Roadmap: a row for this change between I3 and I4.

No breaking changes. No released build exists.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `auto-update`: removing an orphan per-user entry and its saved copy at start; repairing launch at sign-in at a per-user start; the all-users uninstall keeps a per-user install's sign-in entry, shortcut and data ("Data after an all-users uninstall" changes).
- `install-wizard`: an updater-only folder with a stale entry isn't an install and is accepted as a target.

## Impact

- `src/Navpaky.App/Updates/InstallEntryKeeper.cs`, `InstallEntryStartup.cs`, `ThisPc.cs` (orphan removal at start).
- `src/Navpaky.App/Program.cs` and a small class in `src/Navpaky.App/Updates/` for the all-users uninstall hook; it reuses `PersonalInstall`, `SavedInstallEntry`, `SignInLaunch.PassTo` and `UserDesktopShortcut.PassTo`.
- `src/Navpaky.Setup/Install/InstallLookup.cs`, `InstallTarget.cs` (wizard).
- `src/Navpaky.Win32/PackageManifest.cs` (trace line).
- Sensitive areas: `src/Navpaky.Win32/**` and the installer/updater. A `security-audit` review in guidance mode goes into the PR body before `ready`.
- VM checks in `docs/manual-tests/tidy-install-leftovers.md`, run by the orchestrator.
