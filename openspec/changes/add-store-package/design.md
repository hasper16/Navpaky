# Design

## Context

See `proposal.md` (Why). Today:

- `release.yml` publishes `Navpaky.App` as a self-contained `win-x64` folder with ReadyToRun (V2), packs it with `vpk`, and wraps Velopack's `Setup.exe` in the install wizard (`Navpaky.Setup`).
- `Program.Main` runs `VelopackApp` first. `App.OnStartup` takes the `Local\Navpaky-<sid>` mutex (`SingleInstanceGuard`), resolves `DataFolders` (`%APPDATA%\Navpaky`, `%LOCALAPPDATA%\Navpaky`, or `<portable root>\data`) and starts `VelopackUpdates`.
- `SignInLaunch` writes `HKCU\...\Run\Navpaky` and reads `Explorer\StartupApproved\Run`.
- `DuplicateInstalls`, `PersonalInstall` and the all-users checks in `Navpaky.App/Updates/` find a usable per-user or all-users install from the Installed apps entries (`resolve-duplicate-install`).
- Every project targets `net11.0-windows` (no Windows SDK projection).

Spike findings (Microsoft Learn, 2026-12-15; no runtime run, because this PC can't install a test package without Developer Mode or a trusted test certificate):

- A full-trust packaged app (`runFullTrust`, `uap10:TrustLevel="mediumIL"`) runs at medium integrity. The keyboard hook, `SendInput`, Layout switching and the tray behave as unpackaged. UIPI still blocks injection into elevated windows.
- In a package, HKCU writes go to a private per-package hive, so a Run-key entry written there is invisible to Windows. New files under AppData go to `%LOCALAPPDATA%\Packages\<PFN>\LocalCache`, while existing files are read and changed in place.
- `windows.startupTask` registers after the first launch. `RequestEnableAsync` shows no consent dialog for desktop apps. A user or policy disable can't be undone by the app.
- An unsigned MSIX can't hold an `Executable` activation, so local runs need a signed package or Developer Mode. The Store signs on submission.
- Store policy: 10.6 asks for a written justification for `runFullTrust`, 10.5.1 requires a privacy policy URL for Win32 apps, and 10.2.8 governs changes to Windows settings.

## Goals / Non-Goals

**Goals:** build an unsigned `Navpaky.msix` in CI from the existing publish; run Navpaky packaged with Store updates, package-private data and a startup task; keep installed copies mutually exclusive on both sides; offer a small settings import; hand the owner complete submission material; cover the runtime facts the spike couldn't check with desktop checks on the first signed package.

**Non-Goals:**

- Uploading to the Store from CI.
- An MSIX or App Installer channel outside the Store.
- Moving statistics or logs between copies.
- Sharing data with a GitHub copy through `unvirtualizedResources`; certification is unlikely to approve it for this kind of app.
- ARM64 packages.
- Changing this PC's Developer Mode.

## Decisions

### D1. Packaged-mode detection

`Navpaky.Win32.PackageIdentity.Current()` calls `GetCurrentPackageFullName` and `GetCurrentPackageFamilyName` (CsWin32, `NativeMethods.txt`) on the main thread in `Program.Main`, before anything else. It returns the result `Packaged(familyName)`, `NotPackaged` (`APPMODEL_ERROR_NO_PACKAGE`), or `Failed(code)`. In packaged mode `Program.Main` skips `VelopackApp` entirely: there is no `Update.exe` and no Velopack hooks. `App` receives the mode and wires an unavailable `IUpdateService`, which already exists for read-only portable copies (portable D4). It also skips `DuplicateInstalls`, `InstallEntryKeeper`, `SignInRepair` and the portable prompt. `Failed` is treated as `NotPackaged` and written as an Incident with the error code.

*Alternative:* `Windows.ApplicationModel.Package.Current`. It throws when unpackaged, and it needs the Windows SDK projection on the start-up path.

### D2. Store copy data folders

`DataFolders.ForPackage(familyName)` resolves Settings to `%LOCALAPPDATA%\Packages\<PFN>\RoamingState` and Local to `%LOCALAPPDATA%\Packages\<PFN>\LocalState`. These are the folders that `ApplicationData.Current` exposes, and Windows deletes them when the package is removed. Writes there aren't redirected. File names and stores are unchanged, so every store works unmodified.

*Alternative:* keep `%APPDATA%\Navpaky` and let virtualization redirect writes. This was rejected because existing files of a GitHub copy would be changed in place while new ones went private: split data with no clear owner.

### D3. Launch at sign-in through the startup task

The manifest declares `desktop:StartupTask` `TaskId="NavpakyStartup"` with `Enabled="false"`. `Navpaky.Win32.PackagedSignInLaunch` wraps `Windows.ApplicationModel.StartupTask.GetAsync("NavpakyStartup")`. It reads the state: `Enabled` or `EnabledByPolicy` mean on, `Disabled` means off, `DisabledByUser` and `DisabledByPolicy` mean off and locked. It turns the task on with `RequestEnableAsync` and off with `Disable`. Calls run on the UI thread with `await`, the same thread as today's Settings toggle. `App` picks `SignInLaunch` or `PackagedSignInLaunch` by mode, behind the existing toggle interface. Welcome's "launch at sign-in" default then calls `RequestEnableAsync`. Desktop apps get no consent dialog for this, and 10.2.8 is met because the user chose it in Welcome.

This needs the Windows SDK projection. `Directory.Build.props` gains `WindowsTargetFramework` = `$(DotNetTargetFramework)-windows10.0.19041.0`, and every project that targets `-windows` today switches to it: `src`, `tests` and `tools`. Moving only some of them would break restore (NU1201) for a lower-platform consumer such as `Navpaky.Win32.Tests` or `Navpaky.ReleaseSigning`. `SupportedOSPlatformVersion` stays at `10.0.17763.0`, so the platform analyzer flags every WinRT call. Each WinRT call runs behind `OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19041)`, and in practice only in packaged mode, whose manifest requires 19041. Windows 10 2004 is the floor for the Store copy. The GitHub copy's floor doesn't change: the projection loads only when a WinRT call runs.

*Alternative:* an always-enabled startup task with the setting stored in our own settings, where Navpaky exits early at sign-in when the setting is off. It was rejected because it still starts a process at every sign-in, and Task Manager would show a state that disagrees with Settings.

### D4. Store package identity and lookup

`packaging/store/identity.json` holds `name`, `publisher` and `publisherDisplayName` from Partner Center's Product identity page. These are public values, not secrets. Until the owner fills them, the file holds empty strings and the package step fails (spec "Package identity"). Only the pack script reads the file; nothing is compiled into the GitHub build.

The lookups don't depend on identity values. A GitHub build made before the owner had them must still find a Store copy installed later. The package carries a marker file `navpaky-store.marker` at its root, and nothing else installs it. `Navpaky.Win32.StorePackages` enumerates `Windows.Management.Deployment.PackageManager.FindPackagesForUser(string.Empty)`, the current user's packages, which needs no elevation. It reports `Found(familyName)` for the first package whose install folder holds the marker, `None` otherwise, or `Failed(code)` when enumeration throws. A package whose path can't be read is skipped. The elevated all-users step of `Navpaky.Setup` uses `FindPackages()`, all users, which is allowed for an administrator, with the same marker test. Both run off the UI thread: on the wizard's worker thread and on the app's start-up task.

*Alternative:* `GetPackagesByPackageFamily` with a family name compiled from `identity.json`. It was rejected because a build without the values would report "no Store copy" forever (review finding).

A package that copies the marker can only make the wizard refuse to install. That is a denial, not an escalation, and it is accepted.

### D5. Wizard refusal

`WizardViewModel` runs the current-user lookup before the Licence page. When the result is `Found`, the wizard shows a `StoreCopyFound` page and no Next button. The page warns that removing the Store copy deletes its data, and it has a "Keep my settings and word lists" box (selected), "Open Installed apps" (`ms-settings:appsfeatures`) and "Close". With the box selected, "Open Installed apps" first copies `settings.json` and `words.json` unchanged from `%LOCALAPPDATA%\Packages\<found family>\RoamingState` into `%APPDATA%\Navpaky`. A file that already exists there is skipped and named on the page. The copy is byte for byte, without parsing; Welcome back already handles an unreadable settings file. The next wizard run then finds them as kept data. The elevated all-users step repeats the all-users lookup before it copies files, and ends with the same page text when it finds the Store copy. `Failed` logs the code and goes on (spec "Store copy check limits"). Updates applied by `Update.exe` don't start the wizard, so they never check.

### D6. Store copy finds a GitHub install

At start, unelevated and 30 s after start (the same timer as the duplicate-install offer), packaged mode reuses `PersonalInstall` and the all-users usability check from `DuplicateInstalls`. Both read only the Installed apps entries and folders. In a full-trust package, HKCU and HKLM reads see the real registry merged with the package's private view. The package never writes those keys, so the view is the real one. This is unverified at runtime; desktop check 7.4 covers it. The window reuses the duplicate-install window's style (no focus steal, not topmost, taskbar button). Its 7-day "Not now" marker lives in the package's LocalState.

When the Store copy can't take the mutex at start (D10), `SecondLaunch` gets a third case. If the GitHub install lookup above, or `StorePackages` in a GitHub installed copy, finds the other channel's copy, it shows "Two installed copies" before it exits (spec "Second launch from the other channel"). Both lookups only read, and they run before anything else starts.

### D7. Removal is handed to Windows

"Remove the GitHub copy" imports first (D8), then opens `ms-settings:appsfeatures` through `Process.Start` with `UseShellExecute`, and the window names the entry ("Navpaky", per-user or all-users). Windows then runs the GitHub copy's own uninstaller with its keep-data choice and, for all-users, its elevation prompt.

*Alternative:* run the GitHub copy's `Update.exe --uninstall` from the Store copy, as `PersonalRemoval` does today. It was rejected because a process started by a packaged app may inherit the package context. The uninstaller's HKCU deletions (Run key, Installed apps entry) could then land in the package's private hive and leave the real entries behind. Handing removal to Windows avoids that, and it can't remove anything the user didn't confirm in Windows.

### D8. One-time import

`StoreImport` reads `%APPDATA%\Navpaky\settings.json` and `words.json` from the real profile. The Store copy never writes there, so no private copy shadows the read. It parses each file with the existing settings and `WordListsStore` loaders, so invalid data is detected the same way as at start. The result is a per-file `Imported`, `Missing` or `Invalid`, and the window shows which parts weren't brought over. Logs carry only these result codes.

The running `SettingsHub` and the worker's word lists still hold the old state, and their next save would overwrite an import. So when anything was imported, `App` runs the same stop sequence as "Remove data from this PC". It sets `_removingData`, so nothing is flushed on exit, stops the timers, worker and writers, and then writes the valid files atomically into RoamingState. It opens `ms-settings:appsfeatures`, starts its own executable with the existing `--restarted-after-freeze <pid>` argument, and shuts down. The new process waits for the old one to exit, through the existing `OldProcess.WaitForExit`, before it takes the mutex, and a second launch with that argument stays silent, then loads the imported files as at any start. All of this runs on the UI thread. The files are small, and the user is waiting.

*Alternative:* push the imported state into the live `SettingsHub` and the worker. It was rejected because the worker owns the word lists and has no replace command, and a restart reuses tested paths.

### D9. GitHub copy finds the Store copy

At start, unelevated, an installed GitHub copy (not portable, not packaged) calls the current-user `StorePackages` lookup. On `Found` it shows a notice through `QuietMessage` with "Open Installed apps", and keeps a 7-day marker `store-copy-notice.txt` in `%LOCALAPPDATA%\Navpaky`. It removes nothing.

### D10. Single instance across channels

A full-trust packaged process doesn't get a private named-object namespace, so the existing `Local\Navpaky-<sid>` mutex is shared by every copy in the session. No code changes; desktop check 7.5 confirms it.

### D11. Package build

`tools/store/New-StorePackage.ps1 -PublishDir <dir> -Version <x.y.z> -Out <file>` does the following:

1. Copies the V2 publish folder into a staging layout.
2. Adds `AppxManifest.xml`, rendered from `packaging/store/AppxManifest.template.xml` with the identity values and version `x.y.z.0` (the Store requires the fourth part to be 0).
3. Adds the logo PNGs (44, 50, 150 px), rendered from the existing master icon by `docs/design/icons/tools/build_icons.py`.
4. Runs `makeappx pack /o /h SHA256`, which is in the Windows SDK on `windows-latest`.
5. Runs `makeappx unpack` on the result and checks that the manifest's capabilities are exactly `runFullTrust`.

`release.yml` runs it after the publish step and uploads `Navpaky.msix` as a workflow artifact for tag and dry-run builds. It is not added to the GitHub release: an unsigned MSIX can't be installed from there.

Manifest essentials: `TargetDeviceFamily Windows.Desktop MinVersion=10.0.19041.0`; `Application Executable="Navpaky.App.exe" EntryPoint="Windows.FullTrustApplication" uap10:RuntimeBehavior="packagedClassicApp" uap10:TrustLevel="mediumIL"`; `rescap:Capability runFullTrust`; and the startup task (D3).

### D12. Owner material

`docs/store-submission.md` lists the owner's steps:

1. Create the developer account.
2. Reserve the name "Navpaky".
3. Copy the three identity values into `identity.json`.
4. Give the privacy policy URL; the repository's `docs/privacy.md`, published on GitHub, is the candidate.
5. Use the listing text, which states that the Store copy's data is removed with it.
6. Upload the artifact.
7. Paste the certification note.

The certification note: "Navpaky is a desktop keyboard-layout corrector. It needs full trust for a low-level keyboard hook and SendInput, so that it can retype a word typed in the wrong layout in the user's foreground app and switch the layout. Typed text never leaves the PC. Words are written to disk only if the user turns on the word-analysis log, which stays in the app's local data folder. Optional telemetry carries counters only."

## Risks / Trade-offs

- **Installs outside our control.** The Store installs with no hook for our code, so a user can install the Store copy beside a GitHub copy. Mitigation: the first-start window (D6), the GitHub-side notice (D9), and the shared mutex (D10), which keeps one engine running. This limit is accepted.
- **Runtime facts from docs only.** The hook, `SendInput`, the tray, the startup task, merged registry reads and the shared mutex in a package come from docs only. Mitigation: the desktop-check group 7 runs on the first signed package before `ready`. A failure there reopens this design through `/opsx:update`.
- **Standalone Velopack setup.** If the release still uploads Velopack's own `Setup.exe` beside the wizard, it skips the wizard's check. Mitigation: task 5.3 checks the release assets, and D9 still warns after such an install.
- **Data loss on Store uninstall.** Uninstalling the Store copy deletes its data. Mitigation: the listing and Welcome text say so, and the GitHub copy remains the channel that keeps data.
- **TFM change.** Moving to the 19041 TFM grows the publish by the WinRT projection. Mitigation: task 1.1 records the size delta in the PR. The GitHub copy keeps its floor, because WinRT calls are guarded and run only in packaged mode or in the Store lookups. The lookups treat `Failed` as "no Store copy".
- **Restart after import.** The import restarts the Store copy. Mitigation: the restart reuses the removal stop sequence and the takeover wait, and desktop check 7.4 covers it.
- **Certification refusal of `runFullTrust`.** Mitigation: the certification note (D12) and a privacy policy. Desktop Bridge apps with this capability are routinely accepted.

## Migration Plan

GitHub users see no change unless they install the Store copy; the GitHub-side notice applies only then. A user who moves from GitHub to the Store uses the D6 window: import, then remove the GitHub copy in Windows Settings. Rollback: remove the Store listing. GitHub releases continue unaffected.

## Open Questions

- Whether Partner Center lets the owner download the Store-signed package for the desktop checks, or whether the checks run from a private-audience Store listing. Either works for group 7. The owner picks one during the submission.
