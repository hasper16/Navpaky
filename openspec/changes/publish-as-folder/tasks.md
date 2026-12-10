# Tasks

## 1. Update signature policy (design D4)

- [x] 1.1 `PackageSignature.Verify` takes third-party pins: the main exe, `Squirrel.exe` and `Navpaky*` entries need the Navpaky pin, other `.exe`/`.dll` entries the Navpaky pin or a third-party pin; failing tests first in `tests/Navpaky.Win32.Tests/Updates/PackageSignatureTests.cs` for an unsigned DLL (NotSigned), a valid listed runtime DLL (Valid), a third-party-signed `Navpaky*` DLL (WrongPublisher), an unknown publisher (WrongPublisher), a tampered signed file (Untrusted) and the missing main exe (NotSigned); verify `dotnet test tests/Navpaky.Win32.Tests` passes
- [x] 1.2 `NavpakyPublisher.ThirdParty` lists the Microsoft signer subjects with their issuing CA thumbprints, read from a local folder publish of `src/Navpaky.App` (`Get-AuthenticodeSignature`; ReadyToRun strips the NuGet libraries' own signatures, so only runtime files keep Microsoft's); the DEBUG by-hand path in `App.StartUpdates` passes the same list; verify `NavpakyPublisherTests` (the installed runtime's CoreLib, coreclr, clrjit and WPF pass beside a signed main exe; every pin names an issuer) passes

## 2. App as a folder (design D1, D5)

- [x] 2.1 Drop `PublishSingleFile` and `IncludeNativeLibrariesForSelfExtract` from the publish in `release.yml` and the smoke start in `ci.yml`, remove the single-file block from `Navpaky.App.csproj`, update the `%TEMP%` comment in `Program.InstallRoot`; verify locally that the folder publish starts, `--check-fonts` exits 0, and no `%TEMP%\.net\Navpaky.App` folder is created by that start
- [x] 2.2 Add `tools/signing/Assert-PackageSigners.ps1` and the tag-only `release.yml` step that runs it on the full `.nupkg` and fails on an unsigned file or an unlisted signer (D5), and a test that asserts the script lists exactly the subject/issuer pairs of `NavpakyPublisher.ThirdParty`; verify the test passes (and fails with a line removed) and the script, run locally on synthetic packages, passes a package signed by one publisher plus Microsoft runtime files and fails an unsigned DLL, a Microsoft-signed `Navpaky*` file and an unlisted signer

## 3. Folder wizard (design D2, D3)

- [x] 3.1 `SetupPayload` returns the setup's path: the embedded resource extracted into a given scratch folder, or, when the build has no embedded setup, `<wizard folder>\payload\Setup.exe` in place; `RequiredBytes` reads the same source; failing tests first in `tests/Navpaky.Setup.Tests` for both forms and for a planted `payload\Setup.exe` that the resource form ignores; verify `dotnet test tests/Navpaky.Setup.Tests` passes
- [x] 3.2 `SetupRunner` and `MachineSetup` take the setup as a `SetupFile` and delete it only when it is a copy, so the folder wizard's own `payload\Setup.exe` runs in place and stays; a missing one throws `FileNotFoundException`, which ends the attempt as failed with nothing installed; tests with a fake payload and launcher for per-user and elevated runs; verify `dotnet test tests/Navpaky.Setup.Tests` passes
- [x] 3.3 `Navpaky.Setup.csproj`'s `RequireEmbeddedSetup` guard applies only to single-file publishes; `release.yml` publishes the folder wizard, copies the Velopack setup to `payload\Setup.exe`, checks it exists, signs unsigned binaries on a tag, extends the publisher check to the folder wizard and its setup, zips `NavpakySetup.zip` with top folder `NavpakySetup\`, keeps it in the dry-run artifact and uploads it on a tag; verify a `workflow_dispatch` dry run of `release.yml` on the branch produces `NavpakySetup.zip` with `NavpakySetup\NavpakySetup.exe` and `NavpakySetup\payload\Setup.exe`, and the unpacked wizard starts on the build machine without creating a `%TEMP%\.net\NavpakySetup` folder

## 4. Docs

- [x] 4.1 Update `docs/release.md` (folder publishes, the zip, the signer check, a one-line release note on when to use the zip), add the same line to `README.md`, the single-file publish note in `docs/manual-tests/deferred-by-hand.md`, the stack line in `openspec/config.yaml`, and V2 in `docs/roadmap.md`; verify every `dotnet publish` command in `docs/release.md` runs as written
- [x] 4.2 Write `docs/manual-tests/publish-as-folder.md`: VM checks for a per-user install from each wizard download, an all-users install from the zip, an update from a single-file lab build to a folder build, and an uninstall, each recording the modules loaded by Navpaky, the wizard and Velopack's setup (`Get-Process -Module`) and any `.exe`/`.dll` created under `%TEMP%` (a before/after listing); verify the document names the builds, commands and pass criteria for each check (the VM run itself is briefed separately)

## 6. Folder wizard for the current user only (design D7)

- [x] 6.1 `MachineSetup` refuses an in-place setup (`SetupFile.IsCopy` false) with exit code 1 before closing Navpaky or starting the setup; failing test first in `MachineSetupTests`; verify `dotnet test tests/Navpaky.Setup.Tests` passes
- [x] 6.2 `WizardFolders.AllUsersOffered` from `SetupPayload.Embeds()`: when false, `ForAllUsers` can't be set, no all-users update is offered, a mode locked to all users can't leave the Folder page, and the mode note says all-users installs use `NavpakySetup.exe` (English and Ukrainian strings); failing tests first in `WizardViewModelTests`; verify `dotnet test tests/Navpaky.Setup.Tests` passes
- [x] 6.3 The README line and the release-notes line in `docs/release.md` say the zip installs for the current user and all-users installs use `NavpakySetup.exe`; `docs/manual-tests/publish-as-folder.md` replaces the all-users check from the zip with the refusal checks; verify by reading both documents

## 5. Verification

- [x] 5.1 Full Release build `dotnet build Navpaky.slnx -c Release` and `dotnet test Navpaky.slnx -c Release --no-build` pass at the head commit, except tests that fail the same way on `main` in the same environment and pass in CI's required `build` job at that head; record the SHA and any such tests in the PR body. Result at bbb40f1: build clean; five `KeycapTests` fail locally as on `main` and pass in CI's `build` at bbb40f1
- [x] 5.2 `security-audit` review in guidance mode of `git diff origin/main...HEAD` (auto-update and installer, CI), recorded in the PR body with the reviewed head, naming the head after group 6

## Workflow follow-up

- Follow-up for V3: a package from a compromised feed may carry an older but validly signed Microsoft DLL that the third-party list accepts (security review of this change). V3 decides whether to pin runtime file versions or hashes once the real certificate exists.

- The VM run of `docs/manual-tests/publish-as-folder.md` is briefed by the orchestrator.
- Archive on `chore/archive-publish-as-folder` after merge.
