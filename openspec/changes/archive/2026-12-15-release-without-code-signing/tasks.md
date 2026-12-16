# Tasks

## 1. Release signature format and verifier (Navpaky.Win32)

- [x] 1.1 Add `SignatureVerdict` values `NoReleaseSignature`, `BadReleaseSignature`, `NoReleaseKey` and verify the Incident detail tests still pass (`dotnet test tests/Navpaky.Win32.Tests`)
- [x] 1.2 Test first, then add `ReleaseSignature.Message(packageId, version, sha256)` building the D2 text; verify a test pins the exact bytes for an invented package id, version and hash
- [x] 1.3 Test first, then add `ReleaseSignature.Verify(package, sigFile, packageId, version, publicKeys)`: valid signature, any of several lines, wrong key, wrong version (relabelled), changed package byte, missing or empty or non-Base64 `.sig`, non-P-256 key, no keys; verify each returns the expected verdict in `ReleaseSignatureTests`, using keys generated in the test
- [x] 1.4 Test first, then add `ReleaseSignature.Sign(package, packageId, version, privateKey)` returning one signature line; verify a sign → verify round trip passes and the signature is 64 bytes in P1363 form

## 2. Update manager uses the release signature (Navpaky.App)

- [x] 2.1 Add `src/Navpaky.App/Updates/update-key.pub` as an optional embedded resource and `NavpakyPublisher.ReleaseKeys` reading it; verify a test that the resource, when present, imports as a P-256 public key, and that an absent resource yields no keys
- [x] 2.2 Test first, then make `NavpakyUpdateManager.VerifyPackageChecksumAsync` check the release signature after the checksum and run the Authenticode check only when the pin is not `None`; verify tests with a fake source: valid `.sig` + `Pin.None` applies, missing or invalid `.sig` with `Pin.None` is refused with `UpdateSignatureFailed`, a valid `.sig` for version X is refused when the asset claims version Y, no built-in key is refused with `NoReleaseKey`, a set pin still requires Authenticode, and both files are deleted on failure
- [x] 2.3 Test first, then add `NavpakyGithubSource` and `NavpakyFileSource` that also fetch `<FileName>.sig` beside the package; verify the file source test copies the `.sig` and a missing `.sig` leads to `NoReleaseSignature`, and `NavpakyUpdateManager.FromReleases` uses `NavpakyGithubSource`
- [x] 2.4 Add the Debug-only `--update-key <file>` argument in `App.xaml.cs` beside `--update-feed`; verify a Debug build compiles and a Release build ignores it (`dotnet build -c Debug` and `-c Release`)

## 3. Release tool

- [x] 3.1 Create `tools/Navpaky.ReleaseSigning` (`sign`, `sign-ephemeral`, `verify`) on top of `ReleaseSignature`, reading the private key only from `NAVPAKY_UPDATE_KEY`; verify tests that `sign` with an empty variable exits non-zero without echoing input, and that ephemeral sign → verify passes on a sample package
- [x] 3.2 Add the project to `Navpaky.slnx`; verify `dotnet build Navpaky.slnx -c Release` passes with analyzers

## 4. Release workflow

- [x] 4.1 Make `VPK_SIGN_PARAMS` optional in `release.yml`: pack unsigned without it, and gate the signer checks and wizard signing on an env flag; verify with a YAML parse (`actionlint` is not installed locally) and a dry run (workflow_dispatch) whose log shows the steps skipped
- [x] 4.2 Add "Sign the update package": tag uses `NAVPAKY_UPDATE_KEY` and fails when it or `update-key.pub` is missing, then verifies against the committed key; dry run uses `--ephemeral`; verify the dry run produces `navpaky-app-<v>-full.nupkg.sig` in its artifact and a YAML parse (`actionlint` is not installed locally) passes
- [x] 4.3 Add "Hashes and notes": SHA-256 of every uploaded asset plus the download guide and SmartScreen text in `release-notes.md`; verify the dry-run artifact includes `release-notes.md` whose hashes match `Get-FileHash` of the artifact files
- [x] 4.4 Upload as a draft (`vpk upload github` without `--publish`), add the wizards, portable zip and `.sig` with `gh release upload`, then `gh release edit --notes-file --draft=false`; verify by review and a YAML parse (`actionlint` is not installed locally), and add the first pre-release tag run to `docs/manual-tests/deferred-by-hand.md`

## 5. Documentation

- [x] 5.1 Rewrite `docs/release.md`: one-time release-key setup (D7 commands, backup, loss and leak), certificate setup moved to "Optional: Authenticode", publishing steps for draft → publish, dry run, and the local test build with a test key and `--update-key`; verify every command in it matches `release.yml` and the tool's options
- [x] 5.2 Add the SmartScreen and `Get-FileHash` paragraph to `README.md` and `docs/user-guide.md#installing`; verify the links resolve and the text matches the release notes
- [x] 5.3 Update `docs/roadmap.md`: V3 deferred until after the first release (SignPath reapply), add this change and `add-store-package` (MSIX for the Microsoft Store, later), V4 waits for V3; verify the tables render
- [x] 5.4 Add a `release-without-code-signing` section to `docs/manual-tests/deferred-by-hand.md` (SmartScreen wording on a clean PC, update from a signed local feed, refused update with a wrong key, first pre-release tag), with a note that earlier local-feed checks (`add-portable-zip.md`, `publish-as-folder.md`, left unchanged as records of those runs) now also need a signed `.sig` and `--update-key`; verify the steps match `docs/release.md`

## 6. Verification

- [x] 6.1 Full Release build and every test at head (`dotnet build Navpaky.slnx -c Release`, `dotnet test Navpaky.slnx -c Release --no-build`); verify both pass and record the SHA in the PR body
- [x] 6.2 `/ponytail-review branch` and the `security-audit` guidance review (auto-update, CI); verify every finding is fixed or deferred with a reason in the PR body

## 7. Owner

- [x] 7.1 Owner, after this change merges: run the D7 key setup and set the `NAVPAKY_UPDATE_KEY` environment secret, then hand over only `update-key.pub`; a small follow-up PR commits it to `src/Navpaky.App/Updates/` before the first tag. This PR merges without it, so builds refuse updates with `NoReleaseKey`. Verify a pre-release tag run passes "Sign the update package" (Closed on 2026-12-16: the owner set `NAVPAKY_UPDATE_KEY` and handed over only `update-key.pub`; `chore/commit-update-key` commits it, and `BuildCarriesTheReleaseKey` checks that the build embeds it.)

## Workflow follow-up

- Archive the change on `chore/archive-release-without-code-signing` after the PR merges.
- Tell the owner that draft PR #80 (`add-code-signing`) needs one extra line when revived: keep the release-signature step (design D4).
