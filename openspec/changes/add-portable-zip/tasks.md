# Tasks

## 1. Portable detection, data-location marker, and data folders (design D1, D2)

- [x] 1.1 Add `PortableDataChoice` (`Profile`, `Beside`), `PortableMode` (detecting `.portable` + `Update.exe` root and probing writability of `<root>` and `<root>\current` via `FileOptions.DeleteOnClose`), and `PortableStorage` (reading/writing `<root>\portable-data-location.txt`, resolving `DataFolders` for profile vs `<root>\data`, and tracking `%LOCALAPPDATA%\Navpaky\portable-readonly-notice.txt`); failing unit tests first in `tests/Navpaky.App.Tests/Updates/PortableStorageTests.cs` and `DataFoldersTests.cs`; verify `dotnet test tests/Navpaky.App.Tests` passes for portable storage tests
- [x] 1.2 Add `PortableLocationWindow` (themed `FluentWindow` with BrandFonts, offering **"In my profile"** and **"Next to Navpaky"**, returning the choice or `null` when closed) and English/Ukrainian strings (`Strings.resx`, `Strings.uk.resx`); failing tests first in `tests/Navpaky.App.Tests/Views/PortableLocationWindowTests.cs` and `TranslationCompletenessTests`; verify `dotnet test tests/Navpaky.App.Tests` passes
- [x] 1.3 Move `App` data/store field initializers into `App.OnStartup` after `SingleInstanceGuard`, wire portable data-location resolution (prompt on writable first start, exit cleanly if closed without choosing, fall back to profile with one-time notice on read-only first start), and pass `!machine && portableWritable` to `VelopackApp.SetAutoApplyOnStartup` in `Program.Main`; verify unit tests pass and portable startup logic tests cover read-only fallback and cancellation

## 2. Autostart, Welcome, and read-only portable updates (design D3, D4)

- [x] 2.1 Add `IsOnUnder(string root)` and `RemoveIfUnder(string root)` to `SignInLaunch` in `src/Navpaky.Win32/SignInLaunch.cs`; failing unit tests first in `tests/Navpaky.Win32.Tests/SignInLaunchTests.cs` covering an entry pointing inside `<root>`, an entry pointing to another install, and a Task Manager disabled entry; verify `dotnet test tests/Navpaky.Win32.Tests` passes
- [x] 2.2 Update `WelcomeViewModel.FirstStartDefaults` and `WelcomeViewModel` (`AsksUiLanguage` vs `AsksAutostartAndShortcut`) so portable mode never enables `LaunchAtSignIn` by default and omits autostart/desktop-shortcut rows from Welcome step 3 while keeping UI language on step 1; update `App.xaml.cs` to read/write portable autostart via `IsOnUnder` and `<root>\Navpaky.exe`; failing tests first in `tests/Navpaky.App.Tests/Onboarding/WelcomeViewModelTests.cs` and `WelcomeWindowTests.cs`; verify `dotnet test tests/Navpaky.App.Tests` passes
- [x] 2.3 Disable automatic and manual updates in `App.StartUpdates` when `isPortable && !portableWritable`, disable `AutoCheckForUpdates` with an explanatory hint in `SettingsViewModel` / `GeneralPage.xaml` (English and Ukrainian strings), and keep `NavpakyUpdateManager` + `VelopackUpdates` active when portable is writable; failing tests first in `tests/Navpaky.App.Tests/ViewModels/SettingsViewModelTests.cs`, `Updates/UpdateSchedulerTests.cs`, and `Views/SettingsAutomationTests.cs`; verify `dotnet test tests/Navpaky.App.Tests` passes

## 3. Remove data from this PC (design D5)

- [x] 3.1 Add `PortableDataRemoval` (removing this copy's startup entry via `SignInLaunch.RemoveIfUnder(root)`, deleting distinct `Settings` and `Local` folders with brief sharing-lock retries, and returning any undeleted folders); failing unit tests first in `tests/Navpaky.App.Tests/Updates/PortableDataRemovalTests.cs` covering profile storage, beside-app storage (`Settings == Local`), another install's startup entry preserved, and a locked file; verify `dotnet test tests/Navpaky.App.Tests` passes
- [x] 3.2 Add the **"Remove data from this PC"** card to `GeneralPage.xaml` (visible only in portable mode, English and Ukrainian strings, ScreenReader-accessible), confirmation dialog, and safe exit path in `App.xaml.cs` (`_removingData` stops timers/worker/writers before deletion and skips `OnExit`/`OnSessionEnding` saves); failing tests first in `tests/Navpaky.App.Tests/Views/SettingsAutomationTests.cs` and `Localization/XamlTextTests.cs`; verify `dotnet test tests/Navpaky.App.Tests` passes
- [x] 3.3 Review fix (CodeRabbit on PR #77): before deleting `Local`, removal closes `SentLog` (no telemetry request that completes later appends) and waits for `InputWorker.TryStop()`, which reports whether the analysis-log writer stopped; if a writer is still running, `Local` is kept and reported. Failing tests first in `tests/Navpaky.Core.Tests/Telemetry/SentLogTests.cs`, `tests/Navpaky.App.Tests/Telemetry/TelemetryPostTests.cs` (a send that completes after removal starts) and `tests/Navpaky.Win32.Tests/Diagnostics/AnalysisLogWriterTests.cs` (a write held past the stop wait); verify those tests pass
- [x] 3.4 Review fix (CodeRabbit on PR #77): a fresh "Next to Navpaky" choice with an unwritable `data` folder falls back to the profile before the marker or any store is written, and a data-folder-only fallback keeps updates; failing tests first in `tests/Navpaky.App.Tests/Updates/PortableStorageTests.cs`; verify those tests pass

## 4. Release workflow and documentation (design D6)

- [x] 4.1 Extend `tools/signing/Assert-PackageSigners.ps1` with `-PortableZip` mode checking `.portable`, `Navpaky.exe`, `Update.exe`, `current/Navpaky.App.exe`, and all `.exe`/`.dll` entries against the same signer policy, and update `.github/workflows/release.yml` to move `navpaky-app-win-Portable.zip` to `setup/Navpaky-Portable.zip`, remove the `Portable` asset from `releases/assets.win.json`, verify `Navpaky-Portable.zip` signers on tags, and include it in dry-run artifacts and `gh release upload`; verify `Assert-PackageSigners.ps1 -PortableZip` locally on synthetic signed/unsigned portable zips
- [x] 4.2 Update `docs/release.md`, `README.md`, `docs/roadmap.md` (V1 row + initiative text noting owner's 2026-12-10 decision and `add-portable-zip`), `docs/manual-tests/add-portable-zip.md` (VM/desktop verification steps), and `docs/manual-tests/deferred-by-hand.md` (under `## add-portable-zip`); verify every documented command and check list is accurate and complete

## 5. Verification

- [x] 5.1 Run `dotnet build Navpaky.slnx -c Release` (0 warnings, 0 errors) and `dotnet test Navpaky.slnx -c Release --no-build` at the final head SHA; record exact pass/fail counts (noting any `KeycapTests` local environment baseline vs CI) in the PR body
- [x] 5.2 Run `/ponytail-review branch` (or `code-review`) and `security-audit` in guidance mode over `git diff origin/main...HEAD`; address findings and record the `## Security review` block in the PR body naming the final head SHA

## Workflow follow-up

- Follow-up (out of scope for V1, design D-f): data migration between portable and installed Navpaky copies.
- Archive on `chore/archive-add-portable-zip` after the PR is merged.
