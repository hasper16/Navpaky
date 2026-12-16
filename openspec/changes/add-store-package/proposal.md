# Proposal

## Why

Navpaky's GitHub downloads ship without code signing (`release-without-code-signing`), so SmartScreen warns on the first run. The Microsoft Store signs the packages it distributes. This change delivers roadmap item V6: an MSIX package for the Microsoft Store, offered beside GitHub Releases, so Store users install with no SmartScreen warning and get updates from the Store. It builds on the V2 self-contained folder publish (`publish-as-folder`) and the duplicate-install rules of `resolve-duplicate-install`.

A Step 0 spike (docs only; this PC could not install a test package without changing system settings) found no blocker. These limits shape the change: in a package, HKCU registry writes and new AppData files are redirected to a private per-package store, so today's Run-key autostart and shared AppData folders don't carry over; and code can't run before the Store installs a package.

## What Changes

- **Store package (`Navpaky.msix`):** CI builds an unsigned MSIX from the existing self-contained folder publish, with a handwritten `AppxManifest.xml` (full trust, `runFullTrust`, medium integrity, a `StartupTask`). The owner uploads it to Partner Center, and the Store signs it. GitHub Releases and the Velopack update channel stay as they are.
- **Packaged mode:** Navpaky detects that it runs from a package. In packaged mode it runs no Velopack update checks, Settings says updates come from the Microsoft Store, and the install-only parts of the GitHub copy (Installed apps entry repair, the per-user vs all-users offer, Start-fresh flows) are off.
- **Installed copies are mutually exclusive:** at most one installed copy per user: a Store copy, or a Velopack copy (per-user or all-users). The portable ZIP may run beside either.
  - The GitHub install wizard checks for a Store copy before it installs. If it finds one, it doesn't install, says why, warns that removing the Store copy deletes its data, offers to keep its settings and word lists for the next install, and points to removing the Store copy first.
  - A second launch from the other channel says that two installed copies are present before it exits.
  - Both sides find the Store copy by its package family name, from the identity values built into the release, with plain Win32 calls (all users: Windows PowerShell's `Get-AppxPackage`), so the GitHub build needs no WinRT projection.
  - The Store installs with no hook for our code, so the earliest check on that side is the Store copy's first start. If it finds a Velopack install, it explains the conflict and offers to remove that copy, the way the existing duplicate-install offer works, with an optional one-time import of settings and word lists. Navpaky doesn't run two installed copies side by side, and the design states this limit.
- **Store copy data:** the Store copy keeps settings, word lists, statistics and logs in its package data folder, never in `%APPDATA%\Navpaky` or `%LOCALAPPDATA%\Navpaky`. Uninstalling the Store copy deletes that data. This is the Store's rule, so the "keep data" uninstall choice doesn't apply to it.
- **Launch at sign-in in the Store copy:** backed by the package's startup task instead of the HKCU Run key. The setting shows it as off, with a reason, when the user or a policy turned it off where only Windows Settings can turn it back on.
- **GitHub build size unchanged:** only the Store build carries the Windows SDK projection; the wizard, update package and portable ZIP keep their size.
- **Release downloads:** releases stop uploading Velopack's standalone `navpaky-app-win-Setup.exe`, which would install without the wizard's checks. The downloads are the wizard (exe and zip), the portable ZIP and the Store.
- **Owner tasks:** the Partner Center account, the name reservation, the three identity values, the privacy policy URL, the submission with the `runFullTrust` justification, and the first-package desktop checks.

## Capabilities

### New Capabilities

- `store-package`: the Microsoft Store channel: package build and identity, packaged-mode detection, Store updates, the Store copy's data location, the first-start check against a Velopack copy, and its removal offer.

### Modified Capabilities

- `install-wizard`: refuse to install while the current user has a Store copy, and offer to keep its settings and word lists.
- `app-lifecycle`: per-user settings storage names the Store copy's package data folder.
- `auto-update`: release downloads no longer include Velopack's standalone setup, and the release notes stop listing its hash.
- `tray-and-settings`: launch at sign-in in the Store copy uses the startup task and explains a state that only Windows can change; the tray menu has no Check for updates item in the Store copy.

## Impact

- `src/Navpaky.Win32/` (packaged-mode probe and Store-package lookup through `NativeMethods.txt`, startup-task adapter), `src/Navpaky.App/` (`App.xaml.cs`, `Program.cs`, `Updates/`, `ViewModels/`, `Views/`, `Localization/`), `src/Navpaky.Setup/` (pre-install check, wizard page, strings).
- New `packaging/store/` (manifest template, logo assets), `tools/store/` (pack script), `.github/workflows/release.yml` (Store publish, MSIX build and artifact, no Store upload; no standalone Velopack setup asset), `.github/workflows/ci.yml` (Store-build compile), `tools/signing/New-ReleaseNotes.ps1`.
- `docs/release.md`, `docs/store-submission.md` (new, owner steps and the `runFullTrust` justification), `README.md`, `docs/roadmap.md`, `docs/manual-tests/add-store-package.md`, `docs/manual-tests/deferred-by-hand.md`.
- Tests in `tests/Navpaky.App.Tests/`, `tests/Navpaky.Win32.Tests/`, `tests/Navpaky.Setup.Tests/`.
- Security-sensitive: CI release workflow, file-write paths, process execution and install detection. It gets a `security-audit` review in guidance mode.
- Depends on: `publish-as-folder` (V2), `resolve-duplicate-install` (I3), `add-portable-zip` (V1), `release-without-code-signing` (V5).
