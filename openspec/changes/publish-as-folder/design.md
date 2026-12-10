# Design

## Context

See proposal.md (Why). Today:

- `release.yml` publishes `src/Navpaky.App` with `PublishSingleFile`, `IncludeNativeLibrariesForSelfExtract` and ReadyToRun. `Navpaky.App.csproj` adds `IncludeAllContentForSelfExtract`, because WPF 11's mixed-mode assemblies can't load from inside a bundle (upgrade-to-dotnet-11, design D6). So every start runs from `%TEMP%\.net\Navpaky.App\<hash>`. `vpk pack --packDir publish --mainExe Navpaky.App.exe` packs that one file.
- `NavpakySetup.exe` is published the same way, with Velopack's `Setup.exe` as the embedded resource `Navpaky.Setup.Payload.exe`. `SetupRunner` (per-user) and `MachineSetup` (elevated) extract the resource with `SetupPayload.ExtractTo` into a new `%TEMP%` subfolder and run it there.
- `PackageSignature.Verify` requires every `.exe` and `.dll` in a downloaded package to be signed by the single pin in `NavpakyPublisher`. The pin is still `PublisherPin.None`, so every update is refused until V3 sets it.
- Velopack 1.2.161's `Setup.exe`, `Update.exe` and uninstall keep their scratch files in `<root>\packages\VelopackTemp` and run nothing from `%TEMP%`. The uninstall only deletes `%TEMP%\velopack_<id>`. (Velopack source, `locator.rs` and `apply_windows_impl.rs`.)
- `vpk pack --signParams` signs only the files that don't already carry a trusted signature (`CodeSign.ShouldSign`). In a folder publish, the .NET runtime files (Microsoft), `Microsoft.Diagnostics.Runtime` (Microsoft) and `CommunityToolkit.Mvvm` (.NET Foundation) keep their own signatures. `WPF-UI`, `H.NotifyIcon`, `Sentry`, `Velopack` and our own assemblies are unsigned, so `vpk` signs them with our certificate.

## Goals / Non-Goals

**Goals:** nothing from `%TEMP%` at the app's start, at update and uninstall, or in the zip wizard; updates keep their signature gate; existing behavior of the one-file wizard unchanged.

**Non-Goals:** a real certificate (V3); a policy-block message (V4); portable mode (V1); cleaning up old single-file extraction folders (D6); trimming or shrinking the publish.

## Decisions

### D1. The app publishes as a self-contained folder

`release.yml` and the CI smoke start drop `PublishSingleFile` and `IncludeNativeLibrariesForSelfExtract`, and keep `--self-contained`, `-r win-x64` and ReadyToRun. `Navpaky.App.csproj` loses its single-file block. `vpk pack` keeps `--packDir publish --mainExe Navpaky.App.exe` and the `--exclude '\.(pdb|xml)$'` rule. `vpk` already leaves out `createdump.exe`.

`Program.InstallRoot` keeps reading `Environment.ProcessPath`, which is `<root>\current\Navpaky.App.exe` in both forms. The comment about `%TEMP%` gets updated. Hooks, the Run entry, `SessionCloser`, shortcuts and the registry entries all use that path or the root, so none of them change.

*Alternatives:*
- Keep single-file and set `DOTNET_BUNDLE_EXTRACT_BASE_DIR`. It's an environment variable that the host reads before any of our code runs, and Velopack's stub can't set it.
- A partial bundle that leaves out only the mixed-mode assemblies. It's still several files, and it breaks whenever WPF adds another one.

### D2. A second wizard build: a folder in `NavpakySetup.zip`

`release.yml` publishes `src/Navpaky.Setup` twice:

1. As today, one file with the embedded setup: `NavpakySetup.exe`.
2. As a self-contained folder with no embedded setup. Velopack's `navpaky-app-win-Setup.exe` is copied into it as `payload\Setup.exe`, and the folder is zipped as `NavpakySetup.zip` with a top folder `NavpakySetup\`. The subfolder keeps a second `Setup.exe` out of sight next to the wizard, since running it directly would skip the wizard.

The wizard chooses its form from what it was built with, never from the files around it:

- **An embedded resource is present:** extract it as today.
- **No embedded resource:** use `<wizard folder>\payload\Setup.exe` in place.

So a `Setup.exe` planted next to the one-file wizard, for example in Downloads, is never run. `SetupPayload` gets one entry point that returns the setup's path. The resource case still extracts into the scratch folder it's given. `SetupRunner` and `MachineSetup` delete the setup after the attempt only when it is a copy (`SetupFile.IsCopy`); their `%TEMP%` work folder stays, since the elevated step keeps its log there, but in the folder form it never holds an executable. `RequiredBytes` reads whichever stream applies. When the folder's `payload\Setup.exe` is missing, the attempt fails like any setup that can't start: the Installing page shows the failure, and nothing is installed.

`Navpaky.Setup.csproj` keeps its single-file block for publish 1. Its `RequireEmbeddedSetup` guard applies only when `PublishSingleFile` is true. For publish 2, `release.yml` checks that `payload\Setup.exe` exists before zipping.

*Alternatives:*
- **Replace the one-file wizard with the zip.** One build fewer. But every user has to unpack first, and running the wizard from Explorer's zip view fails, because Explorer extracts only the exe (already noted in `deferred-by-hand.md`).

*Decision (orchestrator, 2026-12-10):* keep both downloads. `NavpakySetup.exe` stays the default; `NavpakySetup.zip` is for managed PCs. The release notes and the README say in one line when to use the zip.
- **Extract the embedded setup next to the chosen install folder instead of into `%TEMP%`.** The wizard itself would still run from `%TEMP%\.net`.

### D3. Signing the folder wizard

On a tag, `release.yml` signs every `.exe` and `.dll` in the wizard folder that has no trusted signature yet. That's the same rule `vpk` applies to the package, run with `signtool` and the same `VPK_SIGN_PARAMS`. The existing check is then extended: the one-file wizard, the folder wizard's `NavpakySetup.exe` and `payload\Setup.exe` must all be valid and from the one publisher.

### D4. Update signature policy: Navpaky files strict, the others from a fixed list

`PackageSignature.Verify` takes the Navpaky pin and a list of third-party pins (`PublisherPin`: subject plus issuing CA thumbprints, as today).

- **The main exe and every entry whose file name starts with `Navpaky`** must match the Navpaky pin.
- **Every other `.exe` and `.dll`** must match the Navpaky pin or a third-party pin.
- Trust, revocation and the verdicts stay the same. A third-party match on a `Navpaky*` file is `WrongPublisher`.

`NavpakyPublisher` holds the list: Microsoft Corporation and the .NET Foundation, with the issuing CA thumbprints read from the published files in task 1.2. A package without the main exe stays `NotSigned`. The Navpaky pin remains `None` until V3, so updates stay refused. The by-hand test path in `App.StartUpdates` (DEBUG) passes the same third-party list.

APIs and threads: no new Win32 API. `Authenticode.Read` (WinVerifyTrust through CsWin32) still runs on the update check's background task, as today.

*Decision (orchestrator, 2026-12-10):* the fixed publisher list, on these conditions:

- A publisher is identified by its certificate chain, as the existing pin already is: the signer's subject together with the thumbprint of the CA that issued the signer's certificate. Subject text alone never matches.
- The main exe, Velopack's updater `Squirrel.exe` (unsigned upstream, so `vpk` signs it with ours) and every `Navpaky*` file match the Navpaky pin only. An unsigned file anywhere refuses the package, and so does a listed third-party signature on a `Navpaky*` file.
- A third-party file passes only when WinVerifyTrust trusts it (`TrustResult.Trusted`), so a tampered or revoked file fails like any other.
- The release check of D5 stays required on tag builds.
- Unit tests cover an unsigned DLL, a third-party-signed `Navpaky*` file, an unknown publisher, a valid listed runtime DLL and a tampered signed file.
- Residual risk: an older but validly signed Microsoft DLL in a package from a compromised feed. It is named in the security review and deferred to V3 as a follow-up in `tasks.md`.

*Alternative (not chosen):* re-sign every file with our certificate before `vpk pack`. That needs no app change and no list. But it replaces Microsoft's signatures on runtime files: Microsoft-named binaries under an unknown publisher are what EDR masquerade rules flag on managed PCs, and they lose the reputation Microsoft's signature carries. It also signs about 250 files per release.

### D5. The release fails on an unlisted signer

After `vpk pack` on a tag, a `release.yml` step opens the new full `.nupkg` and reads each `.exe` and `.dll` under `lib/app/` with `Get-AuthenticodeSignature`. It fails when a file is not `Valid`, or when its signer subject is neither the signer of the packed `Navpaky.App.exe` (the release certificate) nor one of the listed subjects; a `Navpaky*` file must have the release certificate's signer. A unit test reads `release.yml` and asserts that it names every third-party subject in `NavpakyPublisher`, so the two lists can't drift (the same pattern as `MachineInstallTests.TheDisplayValuesMatchThePackage`). Dry runs aren't signed, so they skip the step.

### D7. The folder wizard installs only for the current user

Owner decision of 2026-12-10, from the security review of this change. For an all-users install from the zip, the elevated wizard would load its DLLs and run `payload\Setup.exe` from the folder the standard user unpacked. When a different administrator approves the prompt, code in the user's session could swap one of those files first, and the prompt would still show the signed `NavpakySetup.exe`. The one-file wizard's elevated step runs from the approving administrator's own `%TEMP%`, so it stays the all-users download.

- `WizardFolders` gets `AllUsersOffered`, true only when the wizard embeds the setup (`SetupPayload.Embeds`), the same build fact that picks the setup's form (D2). When it is false, "For all users" is disabled, the all-users update beside the user's own install isn't offered, and a mode locked to all users (the user's install is the all-users one) leaves the Folder page unable to go on. The Folder page's mode note then says that all-users installs use `NavpakySetup.exe`.
- `MachineSetup` refuses a setup that isn't a copy (`SetupFile.IsCopy` false, the folder form) before it closes anything or starts the setup, returning 1 like any elevated step that can't install. It is the backstop for a direct `--all-users-setup` start; the DLLs of such a start still load from the folder, so the wizard never asks for that elevation.

### D6. Old extraction folders are left alone

No release exists, so only lab machines have `%TEMP%\.net\Navpaky.App\…` folders. Code that deletes inside `%TEMP%` by name would cost a task and a test, and would never run for a real user. A lab machine's folder can be deleted by hand. Windows Storage Sense also removes unused temporary files.

## Risks / Trade-offs

- **The zip is run from Explorer's zip view.** The wizard can't start (missing files). → The release notes say to extract all first. `NavpakySetup.exe` stays the default download.
- **The folder wizard would run elevated from a folder the user can write.** → D7: it installs only for the current user, and its elevated entry refuses. Managed PCs that need an all-users install use `NavpakySetup.exe`, whose `%TEMP%` use is then the administrator's.
- **Third-party publisher pins widen the update gate.** Someone who controls the feed could ship an old Microsoft-signed runtime DLL next to our signed exe. The feed is HTTPS on our GitHub Releases, with checksums from that feed. Navpaky files must still be ours. → Accepted. The list is fixed in the app and in the release check.
- **More files in the package.** The package size is about the same, since the zip compresses each file. Velopack replaces `current\` as a whole either way.
- **A new dependency signed by someone else breaks the tag release.** → That's intended (D5): it's caught before users see it.

## Migration Plan

No released installs exist. A lab install of a single-file build updates to a folder build through Velopack's normal replacement of `current\`; the VM check covers it. To roll back, publish single-file again; Velopack replaces `current\` the same way.

## Open Questions

None. Both questions of the proposal were answered on 2026-12-10 (D2, D4).
