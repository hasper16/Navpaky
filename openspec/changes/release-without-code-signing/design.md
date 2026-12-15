# Design

## Context

See proposal.md, "Why". Today's update check, from `add-auto-update-and-installer` (D2) and `publish-as-folder` (D4):

- `NavpakyUpdateManager.VerifyPackageChecksumAsync` runs after Velopack downloads a full package. It runs Velopack's checksum check against the feed, then `NavpakyPublisher.Verify` → `PackageSignature.Verify`. That reads the Authenticode signature of every `.exe` and `.dll` (WinVerifyTrust through CsWin32, in `Authenticode.Read`). A throw deletes the package and records `IncidentType.UpdateSignatureFailed` with a `SignatureVerdict`.
- `NavpakyPublisher.Pin` is `PublisherPin.None`, which matches no signer, so every update is refused.
- `VersionGate` refuses any version not newer than the running one. Deltas are off (`MaximumDeltasBeforeFallback = -1`), so only full packages reach the check.
- `release.yml` throws on a tag without `VPK_SIGN_PARAMS`, then runs `Assert-PackageSigners.ps1` and Authenticode checks on the wizards.

The feed and packages come from `GithubSource` over HTTPS. An attacker who can change the release assets (a stolen maintainer token, a compromised workflow) could otherwise ship any code. The checksum only ties a package to the feed, and the feed sits in the same place. A second, independent proof is needed, and without a CA it has to be a key we hold ourselves.

Draft PR #80 (`add-code-signing`) plans SignPath signing, a product-name pin and a signed release file list. It must stay revivable on top of this change.

## Goals / Non-Goals

**Goals:**
- Installed and portable copies apply only packages signed with a key the app pins, without any certificate.
- Downgrade and replay protection at least as strong as today.
- Authenticode, once a certificate exists, adds to the release signature and replaces nothing.
- The private key never leaves the `release` environment and the owner's offline backup. No agent or log ever sees it.

**Non-Goals:**
- Signing the wizards, setup or portable zip in any way Windows checks. They stay unsigned and SmartScreen warns. Their integrity on first download rests on HTTPS from GitHub plus the published SHA-256 hashes.
- Key rotation tooling. The format leaves room for it (D3), but rotation is its own change.
- Microsoft Store packaging (`add-store-package`, later) and SignPath (V3, later).
- Freeze attacks (a feed that withholds updates). Same as today.

## Decisions

### D1. ECDSA P-256 with SHA-256, from the .NET base library

The signature is ECDSA over NIST P-256 with SHA-256, made and checked with `System.Security.Cryptography.ECDsa` (Windows CNG underneath). The signature is in IEEE P1363 form (64 bytes, `DSASignatureFormat.IeeeP1363FixedFieldConcatenation`), and the public key is a PEM SubjectPublicKeyInfo. Verification checks that the imported key is P-256 before using it.

Alternatives considered:
- **Ed25519** (the brief's first idea, as in minisign and signify). .NET 11 has no Ed25519 type in `System.Security.Cryptography` (checked in the 11.0.1 reference assemblies, which list ECDsa, RSA and ML-DSA among the signature types, but no EdDSA). It would need NSec (libsodium native binaries) or BouncyCastle, a new dependency in the update path. Rejected: the brief prefers the base library.
- **ML-DSA** (in the base library since .NET 10). It needs post-quantum support in Windows CNG, which older Windows 10 and 11 builds lack, so some users could never verify. Rejected for now. A later key can add it (D3).
- **RSA-3072 PSS.** Also in the base library and equally sound, with larger keys and signatures. ECDSA's short PEM is easier to review in a PR. Either works.
- **GPG / minisign.** Neither has a maintained, verified .NET implementation in the base library. Rejected.

ECDSA needs a good random nonce when signing. Signing runs only in the workflow on a Windows runner (CNG's system RNG). The app only verifies, which needs no randomness.

### D2. What is signed: the package hash bound to its id and version

The signed message is UTF-8 text with `\n` line ends and no trailing newline:

```
navpaky-update-signature-v1
navpaky-app
<version as in the feed, e.g. 0.2.0>
<lowercase hex SHA-256 of the full .nupkg>
```

- The first line separates this signature from anything else the key might ever sign.
- The version line makes the version part of the proof. The app builds the message from the version of the asset it is about to apply (`VelopackAsset.Version`, the same value `VersionGate` compared). A genuine old package listed under a new version therefore fails (spec "No downgrades", relabelled scenario). This is stronger than today, where the Authenticode check does not tie a package to a version.
- The app computes the hash itself from the downloaded file. It does not trust the feed's `SHA256`.

Alternatives considered:
- **Sign the feed `releases.win.json`.** One signature would cover every asset. But Velopack downloads and parses the feed inside `GithubSource`, so verifying the raw bytes means replacing `GetReleaseFeed` and the parsing it does. More code in the update path, for no gain while only full packages are used. Rejected.
- **A signed file list inside the package** (like #80's D4). `vpk pack` adds `Squirrel.exe` after the publish step. With a certificate it also rewrites signed files in place, which would invalidate a list made beforehand. Rejected: a detached signature over the final bytes stays valid whatever `vpk` does.

### D3. Where the signature lives and how the app gets it

The workflow writes `navpaky-app-<version>-full.nupkg.sig` and uploads it as a release asset. The file is text, with one Base64 P1363 signature per line. The app accepts the package when any line verifies with the built-in key. Today the workflow writes one line. A future rotation can sign with the old and new keys at once, so copies on either key keep updating without a format change.

The app fetches the `.sig` file through the same update source as the package:
- `NavpakyGithubSource : GithubSource` overrides `DownloadReleaseEntry`. It downloads the package through `base`, then the asset named `<FileName>.sig` from the same release. It uses `GetAssetUrlFromName` and `Downloader`, which `GitBase<T>` exposes to subclasses. The file is saved as `<localFile>.sig`. Same HTTPS host and headers, and no new network client.
- The Debug-only local feed (`--update-feed`) uses `NavpakyFileSource : SimpleFileSource`, which copies `<file>.sig` from the folder in the same way.
- A missing or unreadable `.sig` gives `SignatureVerdict.NoReleaseSignature`.

`VerifyPackageChecksumAsync` reads `<package>.sig` beside the file it was given. It deletes both files on failure, and the `.sig` file after success too.

Alternatives considered:
- **A plain `HttpClient` GET of `https://github.com/hasper16/Navpaky/releases/download/v<version>/<file>.sig`.** Rejected: a second network path to review, the tag naming baked into the app, and no local-feed testing.
- **Signature in the release notes or a feed field.** Velopack drops unknown feed fields, and the notes are free text. Rejected.

### D4. Verification order and coexistence with Authenticode

`NavpakyUpdateManager.VerifyPackageChecksumAsync`, on the thread-pool task Velopack downloads on (not the UI thread, not the keyboard hook's), runs these steps:
1. Velopack's checksum against the feed (unchanged).
2. **Release signature** (`ReleaseSignature.Verify(package, sigFile, packageId, version, publicKeys)` in `Navpaky.Win32/Updates`, pure BCL). It is always required.
3. **Authenticode** (`PackageSignature.Verify`, unchanged) only when `NavpakyPublisher.Pin` is not `PublisherPin.None`.

Any failure throws `UpdateSignatureException(verdict)` and records the existing `UpdateSignatureFailed` Incident. New verdicts are `NoReleaseSignature`, `BadReleaseSignature` and `NoReleaseKey`. The Incident carries the verdict only: no paths, no key material.

Today `Pin = None` means "refuse everything". After this change it means "no Authenticode required". The release signature makes that safe, because step 2 can never be skipped.

Reviving #80 sets `Pin` (with its product name), makes `VPK_SIGN_PARAMS` required again in `release.yml`, and keeps step 2. Users then need both the release key and the SignPath certificate to accept an update. A stolen certificate alone, or a stolen release key alone, is not enough. #80's tasks need one line added: "keep the release signature step". Its D4 file list works unchanged, because the detached signature covers the final package.

### D5. The public key in the app

The public key is committed as `src/Navpaky.App/Updates/update-key.pub` (PEM `BEGIN PUBLIC KEY`; the `.pub` extension passes the pre-commit secret filter, which blocks `.pem`). It is embedded as a manifest resource of `Navpaky.App`. `NavpakyPublisher.ReleaseKeys` reads it once. A build without the file embeds nothing, and every update fails with `NoReleaseKey` (spec "Release signature", no-key scenario). Public and Debug builds alike carry only this key.

For local by-hand update tests, Debug builds accept `--update-key <path to a .pub file>` next to `--update-feed`, as `--update-pin` already works. Release builds ignore both.

The release workflow reads the same committed file to check the signature it made (D6). The app and CI therefore cannot disagree about the key.

### D6. The release tool and the workflow

The release tool is a small console project, `tools/Navpaky.ReleaseSigning`, referencing `Navpaky.Win32`:
- `sign --package <nupkg> --version <v>` reads the PEM private key from the environment variable `NAVPAKY_UPDATE_KEY` and writes `<nupkg>.sig`. It never prints, logs or writes the key, and on a bad key it exits non-zero with a type-only message.
- `verify --package <nupkg> --version <v> --public-key <file>` runs the same `ReleaseSignature.Verify` the app runs.
- `sign --ephemeral` creates a throwaway key in memory, signs, and writes the throwaway public key to a given path for `verify`. Only dry runs use it.

One implementation of the message format (D2) serves the app, CI and tests. PowerShell scripts would duplicate it.

`release.yml` changes on a tag:
1. **Pack**: `--signParams` only when `VPK_SIGN_PARAMS` is set; a tag without it packs unsigned. "Check the package's signers", "Check the portable zip's signers" and "Sign the install wizard" run only when the secret is set (an `env` flag, since `secrets` cannot appear in `if:`).
2. **Sign the update package** (new, after "Pack"): fails when `NAVPAKY_UPDATE_KEY` is empty or `update-key.pub` is missing. It signs, then verifies against the committed key, and fails on mismatch. A dry run uses `--ephemeral`.
3. **Hashes and notes** (new, before upload): `Get-FileHash -Algorithm SHA256` over every asset to be uploaded. It writes `release-notes.md` with the download guide (today's step 4 text from `docs/release.md`), the SmartScreen paragraph while unsigned, and a table of file name and hash.
4. **Upload**: `vpk upload github` without `--publish` leaves a draft. `gh release upload` adds the wizards, portable zip and `.sig`. `gh release edit --notes-file release-notes.md --draft=false` publishes last (spec "Release published complete"). `GithubSource` reads only published releases, so no copy sees a half-uploaded one.

The secret is passed only to step 2's `env`, never on a command line. Dry runs never enter the `release` environment, so they cannot read it.

### D7. Owner's one-time key setup (docs/release.md)

The owner runs this in PowerShell 7 (`pwsh`), on their own PC, outside the repository folder:

```powershell
$key = [Security.Cryptography.ECDsa]::Create([Security.Cryptography.ECCurve+NamedCurves]::nistP256)
Set-Content -NoNewline -Path navpaky-update-key.private.pem -Value $key.ExportPkcs8PrivateKeyPem()
Set-Content -NoNewline -Path update-key.pub -Value $key.ExportSubjectPublicKeyInfoPem()
Get-Content -Raw navpaky-update-key.private.pem | gh secret set NAVPAKY_UPDATE_KEY --env release --repo hasper16/Navpaky
# Store navpaky-update-key.private.pem in your password manager now, then:
Remove-Item navpaky-update-key.private.pem
```

PowerShell has no `<` input redirection, so the secret goes through a pipe. `-Path` and `-Value` are named, because a positional `Set-Content` binds the key text as the path. The commands were checked in pwsh 7 with a throwaway key, without the `gh secret set` line.

The owner stores the private PEM in their password manager as the offline backup before the `Remove-Item` line. They then hand over only `update-key.pub`. A small follow-up PR commits it to `src/Navpaky.App/Updates/` before the first tag. This change merges without it (Migration Plan, step 1).

Agents never run these steps. The docs also cover losing the key (copies can no longer update and need a manual reinstall) and a leaked key (replace the key in a release signed with the old key, and treat it as an incident).

### D8. User-facing text

`README.md` and `docs/user-guide.md#installing` get a short paragraph:
- Navpaky is not code-signed yet, so Windows SmartScreen may show "Windows protected your PC"; choose "More info", then "Run anyway".
- To check a download first, run `Get-FileHash .\NavpakySetup.exe` and compare the hash with the one in the release notes.
- Updates inside the app are checked against Navpaky's own release key.

The release notes carry the same text (D6 step 3). It is English only, as the release notes and README are. The app's UI does not change.

## Risks / Trade-offs

- [The release key leaks with the ability to replace release assets] → An attacker could ship a signed update. Mitigations: the environment only admits `v*` tags and can require the owner's approval; the key never reaches PR workflows; the backup lives offline. This is the same exposure a certificate's key has.
- [The key is lost] → No further update verifies, and users must reinstall by hand. Mitigation: the documented offline backup. The multi-line `.sig` format (D3) lets a later change rotate keys while the old key still exists.
- [A Velopack upgrade changes `GitBase<T>`'s protected members or how `DownloadReleaseEntry` names files] → The fetch breaks and updates fail closed (`NoReleaseSignature`), never open. The update-manager tests with a fake source catch it on upgrade.
- [SmartScreen warnings reduce installs; corporate policies that allow by publisher block Navpaky] → Accepted by the owner. V3 (SignPath, after the first release) and `add-store-package` address it. V4 waits for V3.
- [Velopack's `Update.exe` applies the package after our check] → It runs the package we checked from the packages folder, as today. Nothing changes in the hand-off.
- [`Pin = None` changes meaning from "refuse all" to "no Authenticode"] → Safe only because the release signature step is unconditional. A unit test asserts that a package without a valid `.sig` is refused with `Pin = None`.

## Migration Plan

1. Merge this change. Until the owner commits `update-key.pub`, builds refuse updates (`NoReleaseKey`) and tag releases fail at "Sign the update package". No release exists yet, so no user is affected.
2. The owner runs D7: secret, backup and the public key PR.
3. A pre-release tag (`v0.x.y-rc.1`, ignored by installed copies) checks the whole pipeline. Then the first release follows.
4. Rollback: revert the change. No installed copy exists yet that depends on it.
