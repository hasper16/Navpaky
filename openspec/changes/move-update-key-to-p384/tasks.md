# Tasks

## 1. App trusts P-384 only (design D1)

- [x] 1.1 Failing tests first in `tests/Navpaky.Win32.Tests/Updates/ReleaseSignatureTests.cs` and the App test fixtures: switch fixtures to P-384; `KeyOnAnotherCurveIsRefused` refuses P-256; signatures are 96 bytes; a P-256-only signature file is refused. Then accept only `nistP384` in `ReleaseKey.FromPem` and sign/verify with SHA-384 in `ReleaseSignature`. Verify: `Navpaky.Win32.Tests` and `Navpaky.App.Tests` update tests pass (except `BuildCarriesTheReleaseKey` until the owner's key is committed)

## 2. Legacy line and dual signing in the tool (design D2, D3, D4, D5)

- [x] 2.1 Failing tests first in `tests/Navpaky.ReleaseSigning.Tests/LegacySignatureTests.cs`: a legacy line verifies with the v0.2.2 algorithm; a P-384 line before it is skipped without throwing; another key fails. Add `tools/Navpaky.ReleaseSigning/LegacySignature.cs`. Verify: `LegacySignatureTests` pass
- [x] 2.2 Failing tests first in `SigningCommandTests`: `sign` writes legacy line then P-384 line; fails without writing when either secret is missing, unreadable or on the wrong curve, without echoing it; `sign-ephemeral` writes both public keys and `verify` passes with them; `verify` fails when either line is bad. Update `SigningCommand`. Verify: `Navpaky.ReleaseSigning.Tests` pass
- [x] 2.3 Move `src/Navpaky.App/Updates/update-key.pub` to `tools/Navpaky.ReleaseSigning/legacy-update-key-p256.pub`; a test checks it parses as P-256 and is not embedded. Verify: `Navpaky.ReleaseSigning.Tests` pass

## 3. Release workflow and docs

- [x] 3.1 `release.yml` "Sign the update package": pass `NAVPAKY_UPDATE_KEY_P384` through the step env only, fail when either secret is missing, sign once (both lines), verify both lines against the committed keys; dry run uses `sign-ephemeral` with two public keys. Verify: the workflow parses as YAML; the tool's `sign-ephemeral` and `verify` with two public keys pass locally, and `verify` fails against the real legacy key (actionlint is not installed)
- [x] 3.2 `docs/release.md` (P-384 key setup, both secrets, rotation rule D6, local test build), `docs/roadmap.md` (row), `docs/manual-tests/deferred-by-hand.md` (v0.2.2 → v0.2.3 → next update; v0.2.3 refuses a P-256-only package). Verify: grep finds no stale P-256-only wording in `docs/` and `openspec/specs`

## 4. Verification

- [ ] 4.1 Run `dotnet build Navpaky.slnx -c Release` and `dotnet test Navpaky.slnx -c Release --no-build`. Verify: both pass at the head commit, except `BuildCarriesTheReleaseKey` until the owner commits `update-key.pub`
- [ ] 4.2 The owner's P-384 public key is committed as `src/Navpaky.App/Updates/update-key.pub` (owner step). Verify: `BuildCarriesTheReleaseKey` passes
