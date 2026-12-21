# Design

## Context

`move-update-key-to-p384` made v0.2.3 trust only a P-384 release key and made every release dual-signed: `tools/Navpaky.ReleaseSigning` writes a legacy P-256 line (`LegacySignature`, a frozen copy of the v0.2.2 check) and then the P-384 line (`ReleaseSignature`, as the app checks it). `release.yml` reads both secrets and verifies both lines against committed public keys. Its design D6 kept the legacy line for at least 6 months after v0.2.3 and until a release announced the drop. All crypto is BCL `System.Security.Cryptography.ECDsa`, in-process in the tool on the CI runner. No Win32 or UIA API is involved, and no thread changes.

## Goals / Non-Goals

**Goals:**
- From v1.0.0 a release carries only the P-384 line, and the release path holds no P-256 signing code, key or secret reference.
- The workflow still refuses to publish a `.sig` the app would not verify.

**Non-Goals:**
- Any change to the client. `ReleaseKey` already accepts only P-384, and `ReleaseSignature.Message` and its SHA-256 package hash stay as they are, because copies v0.2.3 and later compute that exact message.
- Deleting the `NAVPAKY_UPDATE_KEY` secret. That is the owner's step, after v1.0.0 ships.

## Decisions

### D1. The owner overrides D6 of move-update-key-to-p384 (owner decision, 2026-12-21)

The 6-month wait and the announcement in D6 existed to protect users still on v0.1.0–v0.2.2. Those copies exist only on the owner's own machines, and the owner moves them to v0.2.3 before v1.0.0 is tagged. Velopack updates a copy straight to the newest release, so that order matters: once v1.0.0 is the newest release, a v0.2.2 copy finds only a package it cannot verify and must reinstall. `docs/release.md` therefore puts the move to v0.2.3 before the v1.0.0 tag.

Alternative: keep dual signing until D6's terms hold. It keeps P-256 code and a second secret in the release path for months, for no users, so it is rejected.

### D2. Tool commands

- `sign <package> <version>` reads only `NAVPAKY_UPDATE_KEY_P384` (must be a key `ReleaseKey` accepts) and writes one line. It fails without writing when the secret is missing, unreadable or on another curve, naming the variable and an exception type, never a value.
- `sign-ephemeral <package> <version> <public key out>` makes one throwaway P-384 key, signs and writes its public PEM.
- `verify <package> <version> <public key>` requires the line to verify through `ReleaseSignature.Verify`, as the app does, and prints that verdict.

The old five-argument forms of `sign-ephemeral` and `verify` show usage and exit 2, so a stale workflow fails loudly rather than skipping a check.

### D3. What is removed

`LegacySignature.cs`, `LegacySignatureTests.cs`, `legacy-update-key-p256.pub` with its `.gitattributes` rule, the `NAVPAKY_UPDATE_KEY` reads in the tool and `release.yml`, and the local test build's P-256 test key. The client's `PreviousCurveOnlySignatureFails` unit test stays: it pins that v0.2.3 and later refuse a P-256-only `.sig`, which closes that by-hand check.

## Risks / Trade-offs

- [A v0.1.0–v0.2.2 copy is still installed when v1.0.0 ships] → it can no longer update; the owner reinstalls it from the release page. By owner decision there are no such copies outside the owner's machines.
- [The legacy private key stays a secret after v1.0.0] → nothing reads it; the owner may delete it (`docs/release.md`).

## Migration Plan

1. The owner moves every v0.1.0–v0.2.2 copy to v0.2.3 (already published, dual-signed).
2. This change merges; v1.0.0 is tagged and signed with one P-384 line.
3. The owner may delete `NAVPAKY_UPDATE_KEY` from the `release` environment.
4. Rollback before v1.0.0 is tagged: revert this change. After v1.0.0 is published, restoring the legacy line needs the legacy secret, so delete it only once no rollback is wanted.
