# Design

## Context

See `proposal.md` (Why) and `openspec/changes/archive/2026-12-10-publish-as-folder/design.md`. Today:

- `Navpaky.App` publishes as a self-contained `win-x64` folder with ReadyToRun, so nothing extracts to `%TEMP%` at start.
- `vpk pack` in `.github/workflows/release.yml` already produces `releases/navpaky-app-win-Portable.zip` (containing `.portable`, `Navpaky.exe`, `Update.exe`, and `current\`) alongside the `.nupkg` and `navpaky-app-win-Setup.exe`, and `vpk upload github` uploads everything listed in `releases/assets.win.json`.
- `DataFolders` resolves `(%APPDATA%\Navpaky, %LOCALAPPDATA%\Navpaky)` in static field initializers of `App` and throws `InvalidOperationException` if either folder lies inside `VelopackLocator.RootAppDir`.
- `PersonalInstall.At` and `SignInChoice` already exclude roots containing `.portable`, so portable runs are never treated as a usable per-user install.
- `WelcomeViewModel.FirstStartDefaults` unconditionally turns `LaunchAtSignIn` on when `InstallQuestionsAnswered` is false.
- `WindowsVelopackLocator` (Velopack 1.2.161) detects portable mode from `<root>\.portable`, but silently falls back to `%LOCALAPPDATA%\navpaky-app\packages` when `<root>` is not writable, so `UpdateManager.IsInstalled` stays `true` even on read-only media.

## Goals / Non-Goals

**Goals:** ship `Navpaky-Portable.zip` from the V2 folder layout; ask once on writable portable first start where to store data (and fall back to the profile with a one-time notice on read-only media); keep autostart off by default without touching Installed apps; run verified in-place portable updates when writable and disable updates with an explanation when read-only; delete this copy's data and autostart entry cleanly on **"Remove data from this PC"**.

**Non-Goals:** data migration between portable and installed copies (follow-up); code-signing certificate provisioning (V3); policy-blocked UX (V4); changing single-instance rules between portable and installed copies.

## Decisions

### D1. Portable detection and writability check

`PortableMode` inspects `Program.InstallRoot()` (and `VelopackLocator.Current.IsPortable` once `VelopackApp.Run()` completes). Before `VelopackApp.Run()` in `Program.Main`, `File.Exists(Path.Join(root, ".portable")) && File.Exists(Path.Join(root, "Update.exe"))` identifies a portable folder so `SetAutoApplyOnStartup` is disabled when the folder is not writable.

Writability is probed explicitly by creating and deleting a temporary file (`FileOptions.DeleteOnClose`, matching `DiskFolders.CanWrite` in `Navpaky.Setup`) in `<root>` and, if present, `<root>\current` (since `Update.exe` replaces `current\` in place). We do not rely on `VelopackLocator.PackagesDir`, because Velopack falls back to `%LOCALAPPDATA%` when `<root>` is read-only.

*Alternative:* test `PackagesDir` path prefix against `RootAppDir`. That misses a writable `<root>` with a read-only `current\`, and depends on Velopack's internal fallback heuristic.

### D2. Portable data-location choice and storage layout

When the user chooses **"Next to Navpaky"**, both `DataFolders.Settings` and `DataFolders.Local` resolve to `<root>\data`. None of the file names written to `Settings` (`settings.json`, `words.json`) collide with `Local` (`stats.json`, `incidents.jsonl`, `sent.jsonl`, `analysis\`, `restart-state.json`, `word-counts.txt`). Storing all portable data under one `data` folder keeps portable state self-contained and outside `current\`, which Velopack replaces on every update. `DataFolders.Resolve` permits paths inside `RootAppDir` only when portable beside-app storage is explicitly selected; non-portable runs keep the containment guard.

The remembered choice is stored in `<root>\portable-data-location.txt` (`profile` or `beside`) in the portable root (never inside `current\`, so updates preserve it). On first start with no valid marker:

- **Writable `<root>`:** `App.OnStartup` initializes `DataFolders`, stores, and `SettingsHub` only after `SingleInstanceGuard` succeeds and `PortableLocationWindow` returns the user's choice. Closing the dialog without choosing exits cleanly via `Shutdown()` without creating data folders or a marker.
- **Read-only `<root>`:** skips the prompt, uses `(%APPDATA%\Navpaky, %LOCALAPPDATA%\Navpaky)`, and shows a one-time notice (`QuietMessage`), tracked by `%LOCALAPPDATA%\Navpaky\portable-readonly-notice.txt` (containing no paths or typed text).
- **Unwritable `<root>\data` in a writable `<root>`:** a fresh or remembered "Next to Navpaky" choice falls back to the profile with a one-time notice that names the unwritable data folder and leaves out the read-only notice's sentence about disabled updates (decided before any store opens, shown with the other start-up notices, and tracked by its own `portable-data-notice.txt` marker so the read-only root notice does not hide it); a file at `<root>\data` counts as unwritable; a fresh choice is not saved, and updates stay enabled because they depend on `<root>`, not on `data`.

*Alternative:* store `"Next to Navpaky"` settings in `<root>\data\roaming` and `<root>\data\local`. Two nested folders add complexity for users inspecting `<root>\data` with no roaming benefit on portable media.

### D3. Autostart off by default, Welcome, and coexistence

- `WelcomeViewModel.FirstStartDefaults(Settings, bool isPortable)` leaves `LaunchAtSignIn` false when `isPortable` is true.
- `WelcomeViewModel` separates `AsksUiLanguage` (`!InstallQuestionsAnswered`) from `AsksAutostartAndShortcut` (`!InstallQuestionsAnswered && !isPortable`), so portable first start asks UI language on step 1 and omits autostart and desktop shortcut on step 3.
- `SignInLaunch` adds `IsOnUnder(string root)` and `RemoveIfUnder(string root)` to compare the normalized target path of `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\Navpaky` against `root`. In portable mode, Settings reads `IsOnUnder(root)` so an installed copy's autostart entry does not appear as portable's own and is never deleted by portable cleanup. Toggling autostart on in portable Settings writes `<root>\Navpaky.exe` (when present, else `Environment.ProcessPath`).
- Coexistence continues to use `SingleInstanceGuard.NameForCurrentUser()`.

### D4. In-place portable updates and read-only guard

When `isPortable && portableWritable`, `App.StartUpdates` wires `VelopackUpdates` with `NavpakyUpdateManager` (using `NavpakyPublisher.Verify`), staging packages in `<root>\packages` and applying updates in place on restart. When `isPortable && !portableWritable`, `Program.Main` sets `SetAutoApplyOnStartup(false)`, `App.StartUpdates` supplies an unavailable `IUpdateService` (`IsAvailable => false`), `UpdateScheduler` sets `UpdateStatus.Unavailable`, and `SettingsViewModel.CanConfigureUpdates` is `false` so `GeneralPage` disables the automatic-updates switch and displays an explanation hint.

### D5. "Remove data from this PC"

In portable mode, `GeneralPage` shows a card with **"Remove data from this PC"**. Confirmation uses `Wpf.Ui.Controls.MessageBox` listing what is deleted (settings, word lists, excluded apps, statistics, logs, and this copy's autostart entry) and stating that the portable folder stays intact and Navpaky will exit.

Upon confirmation, `App` sets `_removingData = true`, stops timers (`_trayTimer`, `_statsTimer`), `_updates`, `_executableWatch`, `_freezeGuard`, and `_worker`, and disposes `_incidents`, `_wordsSaver`, and `_telemetry` before deleting so no handle remains open and `OnExit`/`OnSessionEnding` skip flushing settings, statistics, word lists, or telemetry. `PortableDataRemoval` removes the startup entry if under `<root>`, deletes distinct `Settings` and `Local` folders (with brief retries for transient locks, matching `DataQuestion` semantics), reports any still-locked folder to the user before exiting (`Local` is also kept and reported when the analysis-log or Incident writer did not stop within its wait; a worker thread slow to end does not keep it, since it writes no file itself and its writer drops later work; `SentLog` is closed first so a telemetry request that completes later writes nothing), and calls `Shutdown()`. The portable root folder (`Navpaky.exe`, `Update.exe`, `.portable`, `current\`, and any location marker) is kept.

### D6. Release workflow and portable zip signature check

`release.yml` moves `releases/navpaky-app-win-Portable.zip` to `setup/Navpaky-Portable.zip`, strips the `Portable` entry from `releases/assets.win.json` so `vpk upload github` does not fail or upload under the old name, and includes `setup/Navpaky-Portable.zip` in both the dry-run artifact and `gh release upload` on tags.

On tag builds, `Assert-PackageSigners.ps1` (extended with `-PortableZip`) extracts `Navpaky-Portable.zip` to a temporary directory, verifies `.portable`, `Navpaky.exe`, `Update.exe`, and `current\Navpaky.App.exe` exist, and checks every `.exe` and `.dll` in it against the exact same signer rule (`Navpaky.exe`, `Update.exe`, `Squirrel.exe`, and `Navpaky*` signed by the release certificate; all other binaries signed by the release certificate or `ThirdParty`).

### D7. Win32/UIA APIs and threading

No new Win32 P/Invoke or UIA APIs are introduced. Registry operations (`Microsoft.Win32.Registry` in `SignInLaunch`), the writability probe (`FileStream` with `DeleteOnClose`), WPF dialogs (`PortableLocationWindow` and removal confirmation), and `PortableDataRemoval` run on the UI (STA) thread. `WH_KEYBOARD_LL` capture and `InputWorker` are unchanged.

## Risks / Trade-offs

- **User deletes data then immediately restarts portable copy:** When `<root>\portable-data-location.txt` stays as `beside`, restarting re-creates an empty `<root>\data` without re-asking; when `profile`, it uses the profile cleanly without leaving files on the PC. → Matches "Remove data from this PC" and keeps the portable folder intact.
- **Installed Navpaky and portable Navpaky sharing the same profile:** When the user chooses "In my profile" on a PC that also has an installed copy, both share `%APPDATA%\Navpaky` and `%LOCALAPPDATA%\Navpaky`; running "Remove data from this PC" deletes those profile folders as requested (while leaving the installed copy's autostart entry intact). → Documented in the confirmation text; migration/separation is deferred to a follow-up.
- **Windows Explorer ZIP preview without extraction:** Double-clicking `Navpaky.exe` inside Explorer's ZIP view extracts only `Navpaky.exe` without `current\` or `.portable`, so Windows/Velopack cannot launch it; users must extract all first. → Documented in `README.md` and `docs/release.md` release notes.

## Migration Plan

No breaking changes to existing installed builds (`NavpakySetup.exe` / `NavpakySetup.zip`). Releases gain `Navpaky-Portable.zip` as a third download asset. Rollback removes the portable zip upload and reverts the portable startup/settings code paths.
