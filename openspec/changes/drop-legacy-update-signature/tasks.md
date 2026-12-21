# Tasks

## 1. Signing tool signs one P-384 line (design D2, D3)

- [x] 1.1 Failing tests first in `tests/Navpaky.ReleaseSigning.Tests/SigningCommandTests.cs`: `sign` writes exactly one 96-byte line with only `NAVPAKY_UPDATE_KEY_P384` set; a P-256 key in it is refused; `sign-ephemeral` and `verify` take one public key; the old five-argument forms show usage. Then remove the legacy paths from `SigningCommand`, delete `LegacySignature.cs`, `LegacySignatureTests.cs`, `legacy-update-key-p256.pub` and its `.gitattributes` rule. Verify: `Navpaky.ReleaseSigning.Tests` pass

## 2. Release workflow and docs

- [x] 2.1 `release.yml` "Sign the update package": drop `NAVPAKY_UPDATE_KEY` and the legacy key; check one secret and the committed `update-key.pub`; `sign-ephemeral` and `verify` with one public key. Verify: the workflow parses as YAML, and the tool's `sign-ephemeral` then `verify` with one public key pass locally
- [x] 2.2 `docs/release.md` (single line, D6 override, move to v0.2.3 before the v1.0.0 tag, optional secret removal, dry run, local test build), `docs/manual-tests/deferred-by-hand.md` (P-256-only check closed by owner decision; first single-line tag check), `docs/roadmap.md` (row), the stale comment in `src/Navpaky.Win32/Updates/ReleaseSignature.cs`. Verify: grep finds no live reference to `NAVPAKY_UPDATE_KEY` (without `_P384`), `LegacySignature` or `legacy-update-key-p256` outside history notes and `openspec/changes/archive`

## 3. Verification

- [ ] 3.1 Run `dotnet build Navpaky.slnx -c Release` and `dotnet test Navpaky.slnx -c Release --no-build`. Verify: 0 warnings, all tests pass at the head commit
