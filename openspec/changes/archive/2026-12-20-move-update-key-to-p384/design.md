# Design

## Context

`ReleaseSignature` (Navpaky.Win32) signs and checks `<package>.sig`: one Base64 signature per line, any line with any pinned `ReleaseKey` may match. The message is `Message(packageId, version, SHA-256 of the package)`; v0.1.0–v0.2.2 sign it with SHA-256 in IEEE P1363 form and accept only a P-256 key. `NavpakyPublisher` embeds `Updates/update-key.pub` and reads one PEM. `tools/Navpaky.ReleaseSigning` signs in `release.yml` with `NAVPAKY_UPDATE_KEY`. All crypto is BCL `System.Security.Cryptography.ECDsa` (CNG on Windows): on the update worker in the app, in-process in the tool on the CI runner. No Win32 or UIA API is involved, and no thread changes.

## Goals / Non-Goals

**Goals:**
- v0.2.3+ trusts only one P-384 key; copies v0.1.0–v0.2.2 keep updating unchanged.
- The release workflow cannot publish a `.sig` that either generation fails to verify.

**Non-Goals:**
- Several pinned keys in the app, or key rotation inside the app. `ReadKeys` keeps reading one PEM.
- Changing `Message` or the package hash (`Hash()` stays SHA-256).
- The Store copy, which the Store updates.

## Decisions

### D1. The app accepts P-384 only, with SHA-384

`ReleaseKey.FromPem` accepts only `nistP384`. `ReleaseSignature` signs and verifies with SHA-384 over the unchanged message, in IEEE P1363 form (96-byte signatures).

SHA-384 over P-384 is the CNSA pairing and leaves nothing for a scanner to flag. It adds no strength beyond the message's own SHA-256 package hash, which stays because the message must not change (the legacy line signs the same message). Alternative: keep SHA-256 for both lines. It saves no code and looks like a weak pairing, so it is rejected.

### D2. The legacy line lives only in the signing tool, frozen

`tools/Navpaky.ReleaseSigning/LegacySignature.cs` holds a frozen copy of what v0.2.2 does: the same `ReleaseSignature.Message`, a SHA-256 hash of the package, SHA-256 and IEEE P1363, a P-256 key, any line matching. The tool signs the legacy line and checks it with this class. `Navpaky.Win32` keeps no P-256 code, so the app cannot accept a P-256 key by accident.

Alternatives: a per-key hash choice inside `ReleaseSignature` (the app would still carry the P-256 path); or `ReleaseKey.FromLegacyPem` (loosens the type the app trusts). Both are rejected.

### D3. Line order: legacy first; the order is not load-bearing

A probe on .NET 11.0.1 (Windows, CNG), the major version v0.2.2 ships self-contained (`net11.0`), shows `ECDsa.VerifyData` with a P-256 key **returns false** for a 96-byte P1363 signature. It does not throw, with the span or array overload, over a SHA-256 or SHA-384 signature. The existing `UnusableSignatureFileFails("AAAA")` case also shows that a short line returns false. So v0.2.2 skips a P-384 line, and the P-384 line could come first. The tool writes the legacy line first anyway, at no cost. A test on `LegacySignature.Verify` pins that a P-384 line before the legacy line still verifies, and the 0.2.3 side refuses a P-256-only file.

### D4. Tool commands

- `sign <package> <version>` reads `NAVPAKY_UPDATE_KEY` (must be P-256) and `NAVPAKY_UPDATE_KEY_P384` (must be P-384) from the environment. It fails without writing anything when either is missing, unreadable or on the wrong curve, then writes both lines in one file. Errors name the variable and an exception type, never a value.
- `sign-ephemeral <package> <version> <public key out> <legacy public key out>` makes two throwaway keys, signs both lines and writes both public PEMs.
- `verify <package> <version> <public key> <legacy public key>` requires the P-384 line to verify through `ReleaseSignature.Verify` (as the app does) **and** the legacy line through `LegacySignature.Verify`. It prints both verdicts.

### D5. Key files

The current P-256 public key moves from `src/Navpaky.App/Updates/update-key.pub` to `tools/Navpaky.ReleaseSigning/legacy-update-key-p256.pub`, outside the embedding path. CI uses it only to check the legacy line. The owner commits the new P-384 public key as `src/Navpaky.App/Updates/update-key.pub`. Until then the app has no release key and no update verifies (existing rule), and `BuildCarriesTheReleaseKey` fails. The owner makes the pair with the PowerShell in `docs/release.md`; no keygen command is added, because the documented BCL one-liner is shorter than a command and keeps the private key out of any tool.

### D6. When the legacy line may be dropped (design decision)

Velopack updates a copy straight to the newest full package, so only the newest release needs the legacy line. Dropping it strands every copy still at v0.2.2 or older; those users must reinstall from the release page. The line stays until both of these hold, and dropping it is an owner decision recorded in `docs/release.md`:
- at least 6 months have passed since v0.2.3 was published (design decision);
- one release's notes have announced the drop.

Dropping it removes `NAVPAKY_UPDATE_KEY`, `legacy-update-key-p256.pub` and `LegacySignature`.

## Risks / Trade-offs

- [A dual-signed `.sig` breaks v0.2.2] → D3 probe and test; the owner's by-hand check updates a real v0.2.2 install.
- [The legacy P-256 private key stays a secret for months] → it can only sign updates for ≤ v0.2.2 copies, which already trust it; it is dropped per D6.
- [A scanner flags the remaining `nistP256` check in the tool] → all P-256 handling sits in `LegacySignature`, with a one-line reason.
- [The owner commits the wrong file or a P-256 key as `update-key.pub`] → `BuildCarriesTheReleaseKey` fails, and the tag's `verify` fails before publishing.

## Migration Plan

1. The owner makes the P-384 pair, sets `NAVPAKY_UPDATE_KEY_P384` in the `release` environment and commits `update-key.pub`.
2. v0.2.3 is tagged: dual-signed, checked both ways before publishing.
3. Rollback before v0.2.3 is published: revert this change; the P-256 key file moves back and releases sign one line again. After v0.2.3 is published, a full revert would strand every copy that trusts only P-384, so a later fix keeps the P-384 key built in and keeps dual signing.
4. Lost or withdrawn legacy key: `release.yml` then refuses every release, also for P-384 copies. The owner restores the key from the password-manager backup; if that is impossible, an own change drops the legacy line early (D6), and copies at v0.2.2 or older reinstall.
