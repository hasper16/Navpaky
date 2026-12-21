# Proposal

## Why

From v0.2.3 every release is dual-signed (`move-update-key-to-p384`): a legacy ECDSA P-256 line for copies v0.1.0–v0.2.2 and the P-384 line that v0.2.3 and later trust. Its design D6 kept the legacy line for at least 6 months after v0.2.3 and until a release announced the drop. The owner overrode D6 on 2026-12-21: copies v0.1.0–v0.2.2 exist only on the owner's own machines, and the owner moves them to v0.2.3 before v1.0.0 is tagged. v1.0.0, the next GitHub release, also takes the Microsoft Store listing public, and it should ship with one release key and no P-256 code in the release path.

## What Changes

- **One signature line.** From v1.0.0 `<package>.sig` holds only the P-384 line. **BREAKING** for copies v0.1.0–v0.2.2: they can no longer update and must reinstall (by owner decision, there are none outside the owner's machines once they are on v0.2.3).
- **Signing tool.** `tools/Navpaky.ReleaseSigning` reads only `NAVPAKY_UPDATE_KEY_P384`. `sign-ephemeral` and `verify` take one public key. `LegacySignature`, its tests, `legacy-update-key-p256.pub` and its `.gitattributes` rule are removed.
- **Release workflow.** "Sign the update package" no longer passes `NAVPAKY_UPDATE_KEY` or checks a legacy line; it still fails on a missing secret, a missing committed `update-key.pub` or a P-384 line that does not verify.
- **Docs.** `docs/release.md` records the override, the precondition that every v0.1.0–v0.2.2 copy is on v0.2.3 before the v1.0.0 tag, and the owner's optional removal of the `NAVPAKY_UPDATE_KEY` secret afterwards. `docs/manual-tests/deferred-by-hand.md` closes the by-hand P-256-only check by owner decision and adds a check for the first single-line tag. `docs/roadmap.md` gets a row.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `auto-update`: "Release signature" drops the legacy P-256 line and the committed P-256 public key; "Release key checked before publishing" covers one secret and one line.

## Impact

- `tools/Navpaky.ReleaseSigning/`, `tests/Navpaky.ReleaseSigning.Tests/`, `.gitattributes`, `.github/workflows/release.yml`.
- `src/Navpaky.Win32/Updates/ReleaseSignature.cs`: a comment only. The client already pins P-384 and its message is unchanged.
- `docs/release.md`, `docs/manual-tests/deferred-by-hand.md`, `docs/roadmap.md`.
- The `NAVPAKY_UPDATE_KEY` secret is no longer read; the owner may delete it after v1.0.0 ships. No new dependencies, no stored data change. The Store copy updates through the Store and is unaffected.
