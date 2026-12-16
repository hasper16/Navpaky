# Tasks

## 1. Identity and packaged-mode detection (design D1, D4)

- [x] 1.1 Keep every project on `$(DotNetTargetFramework)-windows`; in `Navpaky.App` switch to `$(DotNetTargetFramework)-windows10.0.19041.0` with `SupportedOSPlatformVersion` 10.0.19041.0 and define `STORE_BUILD` only under `-p:StoreBuild=true`, compiling `Store/WindowsStartupTask.cs` only then; build `Navpaky.App` with `-p:StoreBuild=true` in CI; add `packaging/store/identity.json` with empty values; verify `dotnet build Navpaky.slnx -c Release` and `dotnet build src/Navpaky.App -c Release -p:StoreBuild=true` succeed with 0 warnings, that the GitHub publish holds no `Microsoft.Windows.SDK.NET.dll` and the Store publish does, and record both publish sizes against `main` in the PR body
- [x] 1.2 Add `PackageIdentity.Current()` (`GetCurrentPackageFullName`, `GetCurrentPackageFamilyName` in `NativeMethods.txt`) returning `Packaged`, `NotPackaged` or `Failed(code)`; failing tests first in `tests/Navpaky.Win32.Tests/Store/PackageIdentityTests.cs` (unpackaged test host gives `NotPackaged`; result mapping for the three return codes through a seam); verify `dotnet test tests/Navpaky.Win32.Tests` passes
- [x] 1.3 Add `StorePackages` with no WinRT projection: the family name from the embedded `identity.json` through `PackageFamilyNameFromId`, current user through `FindPackagesByPackageFamily`, all users through `powershell.exe ... Get-AppxPackage -AllUsers -Name <name>` (name checked against `^[A-Za-z0-9.-]+$`, 60 s limit), returning `Found(familyName)`, `None` (also for empty identity values, with no call), or `Failed(code)`; failing tests first in `tests/Navpaky.Win32.Tests/Store/StorePackagesTests.cs` (empty identity calls nothing, invented identity gives its family name, a real current-user call returns `None` on the test host, all-users output parsing: family name found, other lines, non-zero exit, bad name refused before any process); verify `dotnet test tests/Navpaky.Win32.Tests` passes

## 2. Packaged mode in the app (design D1, D2)

- [x] 2.1 Add `DataFolders.ForPackage(familyName)` resolving RoamingState and LocalState; failing tests first in `tests/Navpaky.App.Tests/Updates/DataFoldersTests.cs` (paths for an invented family name; never `%APPDATA%\Navpaky`); verify `dotnet test tests/Navpaky.App.Tests` passes
- [x] 2.2 Wire packaged mode in `Program.Main` and `App.OnStartup`: skip `VelopackApp`, use `ForPackage`, supply the unavailable `IUpdateService`, skip `DuplicateInstalls`, `InstallEntryKeeper`, `SignInRepair` and the portable prompt, record `Failed` as an Incident with its code; Settings shows "Updates come from the Microsoft Store" (English and Ukrainian) and the tray menu has no Check for updates item; failing tests first in `tests/Navpaky.App.Tests/Updates/StartupModeTests.cs`, `ViewModels/SettingsViewModelTests.cs` and `Localization/TranslationCompletenessTests`; verify `dotnet test tests/Navpaky.App.Tests` passes

## 3. Launch at sign-in through the startup task (design D3)

- [x] 3.1 Add `PackagedSignInLaunch` over a startup-task handle behind the existing sign-in toggle interface, mapping the `StartupTaskState` values `Enabled`/`EnabledByPolicy` to on, `Disabled` to off, `DisabledByUser`/`DisabledByPolicy` to off and locked; the WinRT adapter lives in `Navpaky.App/Store/WindowsStartupTask.cs` (Store build only) and passes the state as its number; failing tests first in `tests/Navpaky.Win32.Tests/Store/PackagedSignInLaunchTests.cs` with a fake task (state mapping by value, enable, disable, locked states don't call enable); verify `dotnet test tests/Navpaky.Win32.Tests` passes and the Store build compiles
- [x] 3.2 Pick the sign-in implementation by mode in `App`; Settings shows a locked state as off and disabled with the user or policy hint (English and Ukrainian); Welcome's default uses the same toggle, and the Store copy's Welcome offers no desktop shortcut (it would point into the versioned package folder); failing tests first in `tests/Navpaky.App.Tests/ViewModels/SettingsViewModelTests.cs`, `Onboarding/WelcomeViewModelTests.cs` and `Views/SettingsAutomationTests.cs`; verify `dotnet test tests/Navpaky.App.Tests` passes

## 4. Exclusive installed copies (design D5–D9)

- [x] 4.1 Wizard: run the current-user lookup at start, before the wizard window, and when it finds the Store copy show the `StoreCopyWindow` instead (data-loss warning, "Keep my settings and word lists" selected, "Open Installed apps", "Close", no install page) in English and Ukrainian; with the box selected, copy `settings.json` and `words.json` byte for byte from the Store copy's RoamingState into `%APPDATA%\Navpaky` without overwriting and name skipped files; `Failed` logs the code and continues; failing tests first in `tests/Navpaky.Setup.Tests/StoreCopyStartTests.cs` (found, none, failed) and `StoreSettingsKeepTests.cs` (copy, existing file kept, missing source); verify `dotnet test tests/Navpaky.Setup.Tests` passes
- [x] 4.2 Wizard elevated all-users step: the all-users `StorePackages` lookup before files are copied (not for an update of the existing all-users install), ending with the same explanation when any user has the Store copy; failing tests first in `tests/Navpaky.Setup.Tests/Install/MachineSetupTests.cs` through a lookup seam (found stops before copying; failed continues and logs the code; an update doesn't look) and `SetupRunnerTests.cs` (exit code to outcome); verify `dotnet test tests/Navpaky.Setup.Tests` passes
- [x] 4.3 Add `StoreImport` (read `settings.json` and `words.json` from `%APPDATA%\Navpaky`, parse with the existing loaders, write atomically through the package stores, per-file `Imported`/`Missing`/`Invalid`); failing tests first in `tests/Navpaky.App.Tests/Updates/StoreImportTests.cs` with invented words (both valid; corrupt settings keeps own settings and imports words; missing files; source files unchanged); verify `dotnet test tests/Navpaky.App.Tests` passes
- [x] 4.4 Packaged mode: reuse `PersonalInstall` and the all-users usability check 30 s after an unelevated start, skip when Welcome is due or open, show the conflict window (no focus steal, not topmost, taskbar button; names the copy; "Remove the GitHub copy" with the import box selected; "Not now"), keep the 7-day marker in LocalState, and on removal run the import, then, when anything was imported, stop like "Remove data from this PC", write the files, open `ms-settings:appsfeatures`, relaunch with the existing `--restarted-after-freeze <pid>` (the new process waits for the old one) and shut down; without an import just open the page; English and Ukrainian strings; failing tests first in `tests/Navpaky.App.Tests/Updates/StoreConflictTests.cs` (per-user found, all-users found with admin note, portable only, Not now within and after 7 days, import result shown), `PostponeMarkerTests.cs` and `Views/StoreConflictWindowTests.cs`; verify `dotnet test tests/Navpaky.App.Tests` passes
- [x] 4.5 GitHub installed copy: on an unelevated start (not portable, not packaged) call the current-user `StorePackages` lookup and show the `QuietMessage` notice with "Open Installed apps", once per 7 days via `store-copy-notice.txt`; English and Ukrainian strings; failing tests first in `tests/Navpaky.App.Tests/Updates/StoreCopyNoticeTests.cs` (found, none, portable skips, marker within and after 7 days); verify `dotnet test tests/Navpaky.App.Tests` passes

- [x] 4.6 Second launch across channels: when the mutex is taken, a Store copy that finds a GitHub install, or a GitHub installed copy that finds the Store copy, shows "Two installed copies" (English and Ukrainian) before it exits; a plain second launch stays silent; failing tests first in `tests/Navpaky.App.Tests/SecondLaunchTests.cs` (both directions, plain, with arguments); verify `dotnet test tests/Navpaky.App.Tests` passes
- [x] 4.7 Review fixes: the import writes each file on its own, names a failed part and keeps the GitHub copy installed, and flushes what it doesn't replace before the stop (D8); launch-at-sign-in changes run one at a time, re-read the task after an error and pass a lock to an open Settings window (D3); the wizard puts a crashed run's backup back before it keeps the Store copy's settings, and adds a failed lookup's code to the attempt's log (D5); failing tests first in `StoreImportTests.cs`, `PackagedSignInSyncTests.cs`, `SettingsViewModelTests.cs`, `StoreCopyWindowTests.cs`, `MachineSetupTests.cs` and `WizardViewModelTests.cs`; verify `dotnet test tests/Navpaky.App.Tests` and `dotnet test tests/Navpaky.Setup.Tests` pass
- [x] 4.8 Review fixes: before the import stops anything it saves the settings, statistics and word lists it doesn't replace and stops when one fails; the last word-list save reports its result before its writer is disposed; a refused restart asks the user to start Navpaky (D8); failing test first in `WordListsSaverTests.cs`; the App wiring has no harness; verify `dotnet test tests/Navpaky.Core.Tests` and the Release build pass

## 5. Package build and release workflow (design D11)

- [x] 5.1 Add `packaging/store/AppxManifest.template.xml`, and render the 44/50/150 px logos from the master icon with `docs/design/icons/tools/build_icons.py`; verify the rendered manifest, from an invented identity, passes `makeappx pack` locally
- [x] 5.2 Add `tools/store/New-StorePackage.ps1` (stage the publish folder, render the manifest with version `x.y.z.0`, `makeappx pack /o /h SHA256`, unpack and assert the only restricted capability is `runFullTrust`, fail naming any empty identity value); verify by running it on a local Release publish with an invented identity, and with an empty identity (fails naming the value)
- [x] 5.3 Add the Store publish (`-p:StoreBuild=true`, own folder), the package step and the `Navpaky.msix` workflow artifact to `.github/workflows/release.yml` for tag and dry-run builds (not a release asset); drop the `Installer` entry (Velopack's standalone `navpaky-app-win-Setup.exe`) from `assets.win.json` before `vpk upload github`, after the wizard took it as payload, and drop it from `tools/signing/New-ReleaseNotes.ps1`; update `docs/release.md`, `README.md` and `docs/user-guide.md` so the install routes are the wizard (exe, zip), the Store and the portable ZIP; verify by a YAML parse, a local `vpk pack` whose filtered `assets.win.json` lists no `Installer`, and a release dry run on the branch (no Setup asset in the kept `releases/` list besides the payload source; the Store step fails alone while `identity.json` is empty)

## 6. Documentation

- [x] 6.1 Add `docs/store-submission.md` (owner steps 1–7 from design D12, the certification note, where the identity values go, the privacy policy URL candidate `docs/privacy.md`, listing text that says data is removed with the Store copy); update `docs/privacy.md` with the Store copy's data location, `docs/release.md`, `README.md` (Store as a second channel; one installed copy at a time) and `docs/roadmap.md` (V6 row); verify every command and path in these docs exists
- [x] 6.2 Add `docs/manual-tests/add-store-package.md` with the group 7 steps and a `## add-store-package` section in `docs/manual-tests/deferred-by-hand.md`; verify the steps match group 7

## 7. Desktop checks on the first signed package

Deferred: these run in the final acceptance pass from `docs/manual-tests/deferred-by-hand.md` (`## add-store-package`), once tasks 8.1–8.3 give a Store-signed package. This PR merges with them open.

Run on the Store-signed package (owner's private listing or downloaded signed package), or in NavpakyLab with a lab-only test certificate or Developer Mode. Never change Developer Mode on the owner's PC. Results carry counters and codes only.

- [ ] 7.1 Install the package; verify Navpaky starts, shows its tray icon, Task Manager's Package name column shows it, and its settings file is in the package's RoamingState with no `%APPDATA%\Navpaky` created
- [ ] 7.2 Verify a Correction with Layout Switch in Notepad, a manual Correction, and no Correction in an elevated window (Incident count unchanged)
- [ ] 7.3 Verify launch at sign-in: on from Welcome starts Navpaky at the next sign-in; off in Task Manager shows the locked state in Settings
- [ ] 7.4 With a per-user GitHub install present, verify the conflict window appears after 30 s, the import restarts the Store copy with the GitHub copy's settings and words (invented words), a later setting change keeps them, and "Open Installed apps" lets Windows uninstall the GitHub copy with its own keep-data choice
- [ ] 7.5 With both copies installed, start one then the other in both orders; verify the second shows "Two installed copies", exits, and one tray icon remains (shared mutex), and the GitHub-side lookup finds the Store copy
- [ ] 7.6 With the Store copy installed, run the wizard per-user and for all users; verify it refuses with the Store-copy page and installs nothing
- [ ] 7.7 Uninstall the Store copy; verify its package data folder is gone and no Run key or Installed apps entry was left

## 8. Owner tasks

After this change merges; this PR merges with them open (`docs/store-submission.md`).

- [ ] 8.1 Owner: create the Partner Center developer account and reserve the name "Navpaky"; verify by the reservation shown in Partner Center
- [ ] 8.2 Owner: copy `Identity/Name`, `Identity/Publisher` and `PublisherDisplayName` into `packaging/store/identity.json`; verify a dry-run release builds `Navpaky.msix`
- [ ] 8.3 Owner: submit `Navpaky.msix` with the privacy policy URL, the listing text and the `runFullTrust` certification note from `docs/store-submission.md`; verify by the certification result

## 9. Verification

- [x] 9.1 Run `dotnet build Navpaky.slnx -c Release` (0 warnings, 0 errors) and `dotnet test Navpaky.slnx -c Release --no-build` at the final head SHA; record pass/fail counts in the PR body
- [x] 9.2 Run `/ponytail-review branch` and `security-audit` in guidance mode over `git diff origin/main...HEAD`; address findings and record the `## Security review` block in the PR body with the final head SHA

## Workflow follow-up

- Follow-up: move statistics between a GitHub copy and the Store copy (out of scope).
- Archive on `chore/archive-add-store-package` after the PR is merged.
