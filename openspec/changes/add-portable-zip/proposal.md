# Proposal

## Why

Users on managed or shared Windows PCs, or running from removable media, need to run Navpaky without installing it, without creating Installed apps or autostart entries, and without extracting code to `%TEMP%`. Building on the V2 self-contained folder layout (`publish-as-folder`), this change delivers roadmap item V1: a signed `Navpaky-Portable.zip` download with explicit data-location choice, verified in-place updates, and a way to remove Navpaky's data from the PC before leaving.

## What Changes

- **Portable zip release asset (`Navpaky-Portable.zip`):** `.github/workflows/release.yml` ships Velopack's portable zip built from the V2 self-contained folder layout (containing `.portable`, `Navpaky.exe`, `Update.exe`, and `current\`), named `Navpaky-Portable.zip` consistently with `NavpakySetup.exe` and `NavpakySetup.zip`. Tag releases verify signatures inside the portable zip alongside the update package and wizards. Nothing extracts or runs from `%TEMP%`.
- **First-start data-location choice:** On first start of a portable build when the portable folder is writable, Navpaky asks where to keep data: **"In my profile"** (`%APPDATA%\Navpaky` and `%LOCALAPPDATA%\Navpaky`, as an installed copy) or **"Next to Navpaky"** (`<portable root>\data`, traveling with the portable folder), and remembers that choice next to `Navpaky.exe` so later starts do not ask again. When the portable folder is not writable on first start, Navpaky does not ask, automatically uses the user profile, and informs the user once.
- **No install registration or autostart by default:** A portable run creates no Installed apps entry, no Start-menu or desktop shortcut, and no autostart entry by default. "Start Navpaky when I sign in to Windows" remains available in Settings and is off by default; Welcome does not enable it or offer a desktop shortcut.
- **In-place portable updates and read-only guard:** When the portable folder is writable, portable Navpaky checks for updates, enforces the same checksum and Authenticode signature policy (`NavpakyPublisher.Verify`), and applies updates in place via Velopack while preserving portable data and the remembered location choice. When the portable folder is not writable, updates are disabled (tray update item unavailable, no automatic checks or startup apply) and Settings explains why. The installer's usable per-user install check continues to treat portable copies as not an install.
- **Remove data from this PC:** In portable mode, Settings → General offers **"Remove data from this PC"**, which asks for confirmation, stops background writers, deletes this copy's data in the chosen location and its autostart entry (leaving any other copy's autostart entry and the portable folder itself intact), and exits without re-creating the deleted files.
- **Coexistence:** Running alongside an installed Navpaky uses the existing single-instance rule; data migration between portable and installed is out of scope and recorded as a follow-up.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `app-lifecycle`: Portable data-location prompt and read-only profile fallback, remembered choice next to `Navpaky.exe`, and `"Next to Navpaky"` storage inside `<portable root>\data`.
- `auto-update`: `Navpaky-Portable.zip` release asset, in-place portable updates with signature verification, disabled updates on read-only portable folders, and no Installed apps entry.
- `onboarding`: Portable first run keeps launch at sign-in off by default (without enabling autostart or offering desktop shortcut in Welcome), and an unpacked portable folder is not flagged as a temporary Downloads location.
- `tray-and-settings`: Settings in portable mode keeps Launch at sign-in off by default, explains disabled updates when the portable folder is read-only, and provides **"Remove data from this PC"**.

## Impact

- `.github/workflows/release.yml` (export/check `Navpaky-Portable.zip`, dry-run artifact and tag release upload), `docs/release.md`, `README.md`, `docs/roadmap.md`.
- `src/Navpaky.App/` (`Program.cs`, `App.xaml.cs`, `Updates/`, `Onboarding/`, `ViewModels/`, `Views/`, `Localization/`), `src/Navpaky.Win32/` (`SignInLaunch.cs`, folder writability probe).
- `tests/Navpaky.App.Tests/`, `tests/Navpaky.Win32.Tests/`.
- `docs/manual-tests/add-portable-zip.md` (new), `docs/manual-tests/deferred-by-hand.md` (new `add-portable-zip` section).
- Security-sensitive: auto-update, CI release workflow, file-write and deletion paths, and process execution; gets a `security-audit` review in guidance mode.
- Depends on: `add-install-wizard` (I1) and `publish-as-folder` (V2).
