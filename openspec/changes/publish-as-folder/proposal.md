# Proposal

## Why

Navpaky and its wizard are published as single files. WPF on .NET 11 cannot load its mixed-mode assemblies from inside a bundle, so both extract everything to `%TEMP%\.net\…` at start and run from there. The wizard also writes Velopack's setup to `%TEMP%` and runs it. Application-control policies on managed PCs often refuse code that runs from `%TEMP%`, so Navpaky can be blocked there even when its install folder is allowed. This is roadmap item V2 of the initiative "Portable and use without admin rights", which the owner chose first (2026-12-10). The first start also gets faster: about 8 seconds of extraction goes away.

## What Changes

- **The app is published as a self-contained folder.** `vpk pack` packs that folder, so Velopack installs it into `current\` and Navpaky runs from there. Nothing is extracted at start.
- **Velopack's updater and uninstall keep running from the install root, and its setup from where the wizard puts it.** Velopack 1.2.161 keeps its own scratch files in `packages\VelopackTemp` and extracts no code to `%TEMP%`. The one-file wizard runs `Setup.exe` from a `%TEMP%` work folder, as today; the folder wizard runs `payload\Setup.exe` from the unpacked folder. A VM check is planned to confirm this (`docs/manual-tests/publish-as-folder.md`).
- **A second wizard download, `NavpakySetup.zip`.** It holds the wizard as a self-contained folder, with Velopack's setup as a file inside the folder. That wizard extracts nothing and writes nothing to `%TEMP%` that it then runs. It installs only for the current user: all-users installs stay with `NavpakySetup.exe` (owner decision, design D7). `NavpakySetup.exe` stays the main one-file download and works as today. The release notes point managed PCs to the zip.
- **Signing and the update check fit a folder package.** A folder package also holds the .NET runtime and libraries that its publisher signed: Microsoft. `vpk` leaves those signatures as they are. The update check accepts such a file when a fixed list of trusted third-party publishers signed it. The app's executable and every `Navpaky*` file must still carry the Navpaky publisher's signature. A tag release fails when a packed file is signed by a publisher outside the list.
- CI smoke start, `docs/release.md`, the by-hand notes and the project context in `openspec/config.yaml` use the folder publish.
- Roadmap: V2 names this change.

**Existing installs:** no release exists yet, so no user installs need to move. Velopack replaces `current\` as a whole on an update. A single-file install therefore updates to the folder build through the wizard like any other version, with the same root stub `Navpaky.exe`, the same `current\Navpaky.App.exe`, and the same hooks and registry entries. An all-users install updates through the one-file wizard as before. The only leftover from a single-file build is its old `%TEMP%\.net\Navpaky.App\…` extraction folder, which this change leaves alone (design D6). An in-app update from a single-file build refuses a folder package, since its check predates the third-party list; no release carries such a build. VM checks cover both paths.

No breaking changes for users. The release gets one more asset.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `app-lifecycle`: new requirement: Navpaky starts from its install folder and runs nothing from `%TEMP%`.
- `install-wizard`: "One signed download" becomes two downloads, the one-file wizard and the folder wizard in a zip. New requirement: the folder wizard runs nothing from `%TEMP%`.
- `auto-update`: "Only authentic updates are applied" names which files must carry the Navpaky signature and which may carry a fixed third-party publisher's signature.

## Impact

- `.github/workflows/release.yml` (publish, pack, the wizard's second publish, signing and the publisher check, upload), `.github/workflows/ci.yml` (smoke start).
- `src/Navpaky.App/Navpaky.App.csproj` (the single-file block goes), `src/Navpaky.Setup/Navpaky.Setup.csproj` (the Release guard allows the folder build), `src/Navpaky.Setup/Install/SetupPayload.cs` and its callers (the setup beside the wizard).
- `src/Navpaky.Win32/Updates/PackageSignature.cs`, `SignaturePolicy.cs`, `PublisherPin`, and `src/Navpaky.App/Updates/NavpakyPublisher.cs` (third-party publishers).
- Docs: `docs/release.md`, `docs/manual-tests/deferred-by-hand.md`, `docs/manual-tests/publish-as-folder.md` (new), `openspec/config.yaml`, `docs/roadmap.md`.
- Security-sensitive: auto-update and installer, CI. Gets a `security-audit` review.
- Depends on: none (roadmap V2). The installer changes I1–I4 are merged.
