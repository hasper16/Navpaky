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

`StartupTask` needs the Windows SDK projection, which added 53.3 MB to a publish when every project carried it (this change's first version). Only the Store build carries it (spec "GitHub build size", owner decision):

- Every project stays on `$(DotNetTargetFramework)-windows`, so the GitHub publish (wizard, update package, portable ZIP) keeps its size.
- `Navpaky.App` alone switches to `$(DotNetTargetFramework)-windows10.0.19041.0` with `SupportedOSPlatformVersion` 10.0.19041.0, and defines `STORE_BUILD`, when the build gets `-p:StoreBuild=true`. The package step passes it (D11). A higher-platform consumer may reference the plain-target projects, so nothing else changes target.
- The WinRT adapter `Navpaky.App/Store/WindowsStartupTask.cs` compiles only in the Store build. `StoreSignIn.ForThisPackage()` returns `PackagedSignInLaunch` over it there, and nothing in the GitHub build, which never runs packaged.
- `PackagedSignInLaunch`, its toggle rules and the state mapping stay in `Navpaky.Win32` on the plain target. The adapter passes the `StartupTaskState` value as a number, so the mapping is tested without the projection.
- CI builds `Navpaky.App` once with `-p:StoreBuild=true`, so the analyzers check the Store-only file.

`PackagedSignInSync` applies the toggle one request at a time and applies the user's last value when it finishes, so a quick on then off ends off. After a call fails it reads the task again and the switch shows that state and lock; when that read fails too, the switch goes back and a quiet message asks the user to try again. A lock found then reaches an open Settings window.

The Store build's floor is Windows 10 2004, the manifest's MinVersion, so its WinRT calls need no version guard. The GitHub copy's floor doesn't change.

*Alternative:* a second target framework in `Navpaky.App` (`TargetFrameworks`). It was rejected because every build and test run would compile the WPF app twice. *Alternative:* the adapter in its own Store-only project. It was rejected because `Navpaky.App`, which creates the adapter, would still need the 19041 target to reference it.

*Alternative:* an always-enabled startup task with the setting stored in our own settings, where Navpaky exits early at sign-in when the setting is off. It was rejected because it still starts a process at every sign-in, and Task Manager would show a state that disagrees with Settings.

### D4. Store package identity and lookup

`packaging/store/identity.json` holds `name`, `publisher` and `publisherDisplayName` from Partner Center's Product identity page. These are public values, not secrets. Until the owner fills them, the file holds empty strings and the package step fails (spec "Package identity"). `Navpaky.Win32` embeds the file as a resource, so every build made after the owner filled it knows the Store identity.

`Navpaky.Win32.StorePackages` derives the package family name from `name` and `publisher` with `PackageFamilyNameFromId` (appmodel.h) and looks it up with no WinRT projection (spec "Finding the Store copy", owner decision):

- **Current user:** `FindPackagesByPackageFamily(familyName, PACKAGE_FILTER_HEAD, ...)` (appmodel.h: it "finds the packages with the specified family name for the current user"). It needs no elevation. One or more package full names mean `Found(familyName)`, none mean `None`, and any other return code means `Failed(code)`.
- **All users, in the wizard's elevated step:** appmodel.h has no all-users lookup, and the WinRT `PackageManager.FindPackages` needs the projection. The documented route without it is the Appx PowerShell module, whose `Get-AppxPackage -AllUsers` lists packages for every user account and needs administrator rights. The wizard runs `%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe -NoProfile -NonInteractive -Command "(Get-AppxPackage -AllUsers -Name '<name>').PackageFamilyName"`. An output line equal to the family name means `Found`. A non-zero exit code, no exit within 60 s, or a start failure means `Failed(code)`. `<name>` comes only from the embedded `identity.json` and must match `^[A-Za-z0-9.-]+$` (the package name's character set), or the lookup is `Failed` before any process starts.
- **Empty identity values:** the lookup reports `None` and calls nothing. No Store copy can exist before the owner has the values.

Both run off the UI thread: on the wizard's worker thread and on the app's start-up task. `Failed` keeps its meaning from D5 and D9: logged by code, treated as "no Store copy".

A GitHub build made before the owner filled `identity.json` can't find the Store copy. This is accepted: such a build updates itself to a later release, which carries the values, and the Store copy's own first-start check (D6) finds the GitHub copy in either case.

*Alternative:* a marker file at the package root, found by enumerating every package through `Windows.Management.Deployment.PackageManager`, which needs no identity values. It was this change's first design. It was replaced because it needs the projection in the GitHub build, and Win32 has no call that lists packages without a family name.

### D5. Wizard refusal

`WizardViewModel` runs the current-user lookup before the Licence page. When the result is `Found`, the wizard shows a `StoreCopyFound` page and no Next button. The page warns that removing the Store copy deletes its data, and it has a "Keep my settings and word lists" box (selected), "Open Installed apps" (`ms-settings:appsfeatures`) and "Close". With the box selected, "Open Installed apps" first copies `settings.json` and `words.json` unchanged from `%LOCALAPPDATA%\Packages\<found family>\RoamingState` into `%APPDATA%\Navpaky`. A file that already exists there is skipped and named on the page. The copy is byte for byte, without parsing; Welcome back already handles an unreadable settings file. The next wizard run then finds them as kept data. Before the copy, it puts back a Start-fresh backup that a crashed run left, as the wizard does at start; when one stays, it copies nothing and says the settings weren't kept, so a later restore can't replace the kept files. The elevated all-users step repeats the all-users lookup before it copies files, and ends with the same page text when it finds the Store copy. `Failed` goes on, and the code is added to the attempt's log after Velopack's setup ends: the wizard's own log for a per-user install, and the elevated step's `setup.log` for all users (spec "Store copy check limits"). Updates applied by `Update.exe` don't start the wizard, so they never check.

### D6. Store copy finds a GitHub install

At start, unelevated and 30 s after start (the same timer as the duplicate-install offer), packaged mode reuses `PersonalInstall` and the all-users usability check from `DuplicateInstalls`. Both read only the Installed apps entries and folders. In a full-trust package, HKCU and HKLM reads see the real registry merged with the package's private view. The package never writes those keys, so the view is the real one. This is unverified at runtime; desktop check 7.4 covers it. The window reuses the duplicate-install window's style (no focus steal, not topmost, taskbar button). Its 7-day "Not now" marker lives in the package's LocalState.

When the Store copy can't take the mutex at start (D10), `SecondLaunch` gets a third case. If the GitHub install lookup above, or `StorePackages` in a GitHub installed copy, finds the other channel's copy, it shows "Two installed copies" before it exits (spec "Second launch from the other channel"). Both lookups only read, and they run before anything else starts.

### D7. Removal is handed to Windows

"Remove the GitHub copy" imports first (D8), then opens `ms-settings:appsfeatures` through `Process.Start` with `UseShellExecute`, and the window names the entry ("Navpaky", per-user or all-users). Windows then runs the GitHub copy's own uninstaller with its keep-data choice and, for all-users, its elevation prompt.

*Alternative:* run the GitHub copy's `Update.exe --uninstall` from the Store copy, as `PersonalRemoval` does today. It was rejected because a process started by a packaged app may inherit the package context. The uninstaller's HKCU deletions (Run key, Installed apps entry) could then land in the package's private hive and leave the real entries behind. Handing removal to Windows avoids that, and it can't remove anything the user didn't confirm in Windows.

### D8. One-time import

`StoreImport` reads `%APPDATA%\Navpaky\settings.json` and `words.json` from the real profile. The Store copy never writes there, so no private copy shadows the read. It parses each file with the existing settings and `WordListsStore` loaders, so invalid data is detected the same way as at start. The result is a per-file `Imported`, `Missing` or `Invalid`, and the window shows which parts weren't brought over. Logs carry only these result codes.

The running `SettingsHub` and the worker's word lists still hold the old state, and their next save would overwrite an import. So when anything was imported, `App` runs the same stop sequence as "Remove data from this PC". First, while everything still runs, it saves what the import doesn't replace: the settings when they aren't imported, the statistics, and the word lists when they aren't imported. When one of these saves fails, nothing stops: the import doesn't start, unsaved changes stay pending, and a message names the part that wasn't saved and says the offer comes again at the next start. Otherwise it sets `_removingData`, so nothing is flushed on exit, and stops the timers, worker and writers. When the word lists aren't imported, they are saved once more after the worker stops, before their writer is disposed, so the worker's last change is kept; that save reports its result. Then it writes each valid file atomically into RoamingState, on its own, so one failure keeps the other. When the last word-list save or a write fails, it names that part, writes nothing more, leaves the GitHub copy installed and doesn't open the Windows page; the restart below brings the offer back, which is the retry, and at most the word-list changes since the first save are lost. Otherwise it opens `ms-settings:appsfeatures`. It then starts its own executable with the existing `--restarted-after-freeze <pid>` argument and shuts down. When Windows refuses that start, a message asks the user to start Navpaky from the Start menu before it shuts down, since nothing would run otherwise. The new process waits for the old one to exit, through the existing `OldProcess.WaitForExit`, before it takes the mutex, and a second launch with that argument stays silent, then loads the imported files as at any start. All of this runs on the UI thread. The files are small, and the user is waiting.

*Alternative:* push the imported state into the live `SettingsHub` and the worker. It was rejected because the worker owns the word lists and has no replace command, and a restart reuses tested paths.

### D9. GitHub copy finds the Store copy

At start, unelevated, an installed GitHub copy (not portable, not packaged) calls the current-user `StorePackages` lookup. On `Found` it shows a notice through `QuietMessage` with "Open Installed apps", and keeps a 7-day marker `store-copy-notice.txt` in `%LOCALAPPDATA%\Navpaky`. It removes nothing.

### D10. Single instance across channels

A full-trust packaged process doesn't get a private named-object namespace, so the existing `Local\Navpaky-<sid>` mutex is shared by every copy in the session. No code changes; desktop check 7.5 confirms it.

### D11. Package build

`tools/store/New-StorePackage.ps1 -PublishDir <dir> -Version <x.y.z> -Out <file>` does the following:

1. Copies the Store publish folder into a staging layout: the V2 folder publish of `Navpaky.App` made with `-p:StoreBuild=true` (D3).
2. Adds `AppxManifest.xml`, rendered from `packaging/store/AppxManifest.template.xml` with the identity values and version `x.y.z.0` (the Store requires the fourth part to be 0).
3. Adds the logo PNGs (44, 50, 150 px), rendered from the existing master icon by `docs/design/icons/tools/build_icons.py`.
4. Runs `makeappx pack /o /h SHA256`, which is in the Windows SDK on `windows-latest`.
5. Runs `makeappx unpack` on the result and checks that the manifest's capabilities are exactly `runFullTrust`.

`release.yml` makes the Store publish into its own folder after the GitHub release is packed, runs the script, and uploads `Navpaky.msix` as a workflow artifact for tag and dry-run builds. It is not added to the GitHub release: an unsigned MSIX can't be installed from there.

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

The certification note: "Navpaky is a desktop keyboard-layout corrector. It needs full trust for a low-level keyboard hook and SendInput, so that it can retype a word typed in the wrong layout in the user's foreground app and switch the layout. Typed text never leaves the PC. The app keeps the user's word lists (Protected Words they chose, for example by undoing a Correction, and Learned Words) in its own data folder; other Words are written to disk only if the user turns on the word-analysis log, which stays there too. Optional telemetry carries counters only."

## Risks / Trade-offs

- **Installs outside our control.** The Store installs with no hook for our code, so a user can install the Store copy beside a GitHub copy. Mitigation: the first-start window (D6), the GitHub-side notice (D9), and the shared mutex (D10), which keeps one engine running. This limit is accepted.
- **Runtime facts from docs only.** The hook, `SendInput`, the tray, the startup task, merged registry reads and the shared mutex in a package come from docs only. Mitigation: the desktop-check group 7 runs on the first signed package before `ready`. A failure there reopens this design through `/opsx:update`.
- **Standalone Velopack setup.** Velopack's own `navpaky-app-win-Setup.exe` would install without the wizard's Store check. Releases no longer upload it (spec auto-update "Release downloads", owner decision). Updates don't use it: the update source reads `releases.win.json` and downloads the full package and its signature only. The wizard keeps the file inside as its payload.
- **Data loss on Store uninstall.** Uninstalling the Store copy deletes its data. Mitigation: the listing and Welcome text say so, and the GitHub copy remains the channel that keeps data.
- **Store-only target.** The Store build compiles `Navpaky.App` on another target than the tests use. Mitigation: CI builds it with `-p:StoreBuild=true`, the only Store-only code is the startup-task adapter, and desktop check 7.3 covers it.
- **All-users lookup through PowerShell.** A policy that blocks Windows PowerShell makes the all-users lookup `Failed`, and the all-users install then continues. Mitigation: the current-user check (D5) still runs, and D9 warns after such an install.
- **Restart after import.** The import restarts the Store copy. Mitigation: the restart reuses the removal stop sequence and the takeover wait, and desktop check 7.4 covers it.
- **Certification refusal of `runFullTrust`.** Mitigation: the certification note (D12) and a privacy policy. Desktop Bridge apps with this capability are routinely accepted.

## Migration Plan

GitHub users see no change unless they install the Store copy; the GitHub-side notice applies only then. A user who moves from GitHub to the Store uses the D6 window: import, then remove the GitHub copy in Windows Settings. Rollback: remove the Store listing. GitHub releases continue unaffected.

## Open Questions

- Whether Partner Center lets the owner download the Store-signed package for the desktop checks, or whether the checks run from a private-audience Store listing. Either works for group 7. The owner picks one during the submission.
