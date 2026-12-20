# Proposal

## Why

The release key that every update is checked with is ECDSA on NIST P-256. Code-scanning alert #1616 (cwe-327) flags the P-256-only curve check, and the owner decided to move the release key to P-384 before v0.2.3 (owner decision, 2026-12-20). Installed GitHub copies v0.1.0–v0.2.2 trust only the P-256 key, so they must keep updating while new copies trust only P-384.

## What Changes

- **Client pins P-384 only.** From v0.2.3 the app embeds a P-384 release public key and accepts no other curve. A package whose signature file holds only a P-256 line is refused. **BREAKING** for the release key the app trusts; older copies are carried over by the legacy line below.
- **Dual signing.** Every release from v0.2.3 on writes two lines into `<package>.sig`: first a legacy P-256 line, byte-compatible with what v0.2.2 verifies (same message, SHA-256, IEEE P1363), then a P-384 line (SHA-384, IEEE P1363) for v0.2.3 and later.
- **Signing tool.** `tools/Navpaky.ReleaseSigning` signs with both keys from two secrets (`NAVPAKY_UPDATE_KEY` for P-256, new `NAVPAKY_UPDATE_KEY_P384`), makes both lines with throwaway keys for dry runs, and verifies both lines: P-384 against the committed `update-key.pub`, P-256 against the old public key kept as `tools/Navpaky.ReleaseSigning/legacy-update-key-p256.pub`, which the app never embeds.
- **Release workflow.** "Sign the update package" passes both secrets through the step environment only, fails when either is missing, and checks both lines before anything is published.
- **Rotation rule.** `docs/release.md` records the rotation and when the legacy line may be dropped.
- **Docs.** The owner's one-time key setup in `docs/release.md` makes a P-384 pair; the local test build signs with both test keys; `docs/manual-tests/deferred-by-hand.md` gets the by-hand update checks.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `auto-update`: "Release signature" names the P-384 release key, the legacy P-256 line for copies up to v0.2.2 and refuses a P-256-only signature in v0.2.3+; "Release key checked before publishing" covers both secrets and both lines.

## Impact

- `src/Navpaky.Win32/Updates/ReleaseKey.cs` (P-384 only), `ReleaseSignature.cs` (hash chosen from the key's curve).
- `src/Navpaky.App/Updates/update-key.pub`: the P-256 key moves out to `tools/Navpaky.ReleaseSigning/legacy-update-key-p256.pub`; the owner commits the new P-384 public key here. Until then no update verifies (the existing "No public key built in" rule).
- `tools/Navpaky.ReleaseSigning/`, `.github/workflows/release.yml`, `docs/release.md`, `docs/manual-tests/deferred-by-hand.md`, `docs/roadmap.md`.
- New secret `NAVPAKY_UPDATE_KEY_P384` in the `release` environment (owner sets it). `NAVPAKY_UPDATE_KEY` stays.
- The Store copy updates through the Store and is unaffected. No new package dependencies, no stored data change.
