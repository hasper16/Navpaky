# Proposal

## Why

Navpaky has no Authenticode certificate and will not get one soon: SignPath Foundation declined for now, Azure Artifact Signing does not issue to individuals in the EU, and the owner will not pay for an OV certificate (owner decision, 2026-12-15). On `main`, a tag release refuses to run without `VPK_SIGN_PARAMS`, and installed copies refuse every update until a publisher pin is set. So the first public release can be neither published nor updated. This change makes an unsigned release possible without weakening update integrity, the way qBittorrent and Jellyfin ship.

## What Changes

- **Release signature.** Each tag release signs its update package with a release key: an ECDSA P-256 signature over the package's SHA-256 hash, its package id and its version, published as a `.sig` asset beside the package. The private key exists only as a secret of the `release` environment. The matching public key is committed in the repository and built into the app.
- **Updates require the release signature.** An installed or writable portable Navpaky applies a package only when the feed checksum matches **and** the release signature verifies against the built-in key. The Authenticode check runs in addition when a publisher pin is set; with no pin (today) it is skipped instead of refusing every update. **BREAKING** for the update rule in spec `auto-update`: Authenticode becomes conditional, the release signature becomes mandatory.
- **No downgrades stays as strong.** The version gate is unchanged, and because the signature covers the version, an old genuine package relabelled as a newer version in a tampered feed is refused.
- **Tag workflow publishes unsigned code.** `VPK_SIGN_PARAMS` becomes optional: with it, today's signing and signer checks run; without it, the wizards, setup and portable zip ship unsigned. The workflow fails before publishing when the release key is missing or does not match the committed public key. The release is created as a draft and published only after every asset, the signature and the notes are uploaded.
- **Checksums and SmartScreen note.** The release notes list the SHA-256 of every downloadable asset and explain the SmartScreen "More info → Run anyway" step and how to check a download's hash. The README and user guide say the same.
- **Docs.** `docs/release.md` gets the one-time release-key setup: the owner generates the key pair locally with a documented command, commits the public key, stores the private key as the environment secret and keeps an offline backup. The certificate setup moves to an "Optional: Authenticode" section.
- **Roadmap.** V3 (code signing) is deferred until after the first release (SignPath reapplication). This change and a later `add-store-package` (MSIX for the Microsoft Store, not implemented here) are added; V4 waits for V3.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `auto-update`: "Only authentic updates are applied" requires the release signature and makes the Authenticode check conditional on a publisher pin; "No downgrades" covers relabelled packages; "Releases carry only listed signers", "Portable release asset" and "Portable updates in place" apply their Authenticode rules only to signed releases; new requirements for the release signature asset, the release-key check in the tag workflow, and checksums with the SmartScreen note in the release notes.
- `install-wizard`: "One signed download" becomes "Installer downloads": the wizards and setup are Authenticode-signed only when the release has a certificate; their SHA-256 hashes are always published.

## Impact

- `src/Navpaky.Win32/Updates/`: a release-signature verifier (BCL `System.Security.Cryptography.ECDsa`), new `SignatureVerdict` values.
- `src/Navpaky.App/Updates/`: `NavpakyUpdateManager` checks the release signature before the Authenticode check; the GitHub source (and the Debug local-feed source) also download `<package>.sig`; `NavpakyPublisher` skips Authenticode while the pin is `None`; the public key as an embedded resource `update-key.pub`.
- `.github/workflows/release.yml`, `tools/signing/` (sign and verify scripts), `docs/release.md`, `docs/user-guide.md`, `README.md`, `docs/roadmap.md`, `docs/manual-tests/deferred-by-hand.md`.
- New secret `NAVPAKY_UPDATE_KEY` in the `release` environment (owner sets it). `VPK_SIGN_PARAMS` becomes optional.
- No new package dependencies. No change to stored data. Draft PR #80 (`add-code-signing`) stays compatible: reviving it sets the pin and `VPK_SIGN_PARAMS`, which add the Authenticode checks on top of the release signature.
- Depends on V1 (`add-portable-zip`) and the installer changes I1–I4, all merged.
