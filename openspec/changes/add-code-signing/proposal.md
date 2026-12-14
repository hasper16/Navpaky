# Proposal

## Why

Navpaky has no real code-signing certificate yet. `NavpakyPublisher.Pin` is `PublisherPin.None`, so installed copies refuse every update. The release workflow expects a `VPK_SIGN_PARAMS` secret that no certificate backs, so no tag can publish. Windows SmartScreen also warns about the unsigned downloads, and IT cannot allow Navpaky by publisher (V4). This is roadmap item V3. The owner rejected paid options (Azure Artifact Signing, OV certificates) and chose SignPath Foundation's free signing for open-source projects (2026-12-14). With it, the certificate names SignPath Foundation as the publisher, not the owner.

## What Changes

- **Releases are signed by SignPath Foundation through SignPath.io.** `release.yml` uploads unsigned files as GitHub Actions artifacts and sends signing requests through SignPath's GitHub connector. An approver approves each request by hand, and the workflow downloads the signed files. `VPK_SIGN_PARAMS`, `signtool` and `vpk --signParams` leave the workflow. The connector checks that a GitHub-hosted workflow of this repository built the files.
- **Three signing requests per release, in build order** (design D3):
  1. Navpaky's own binaries: the app's `Navpaky*` files and both wizard builds' own files. This happens before `vpk pack`.
  2. Velopack's `Setup.exe`, after `vpk pack`, if SignPath allows it (open question Q1).
  3. The one-file `NavpakySetup.exe`, which embeds that signed setup.
- **Only Navpaky's own code gets Navpaky's signature.** SignPath Foundation's terms allow a project to sign only binaries built from its own source. Upstream libraries (H.NotifyIcon, Sentry, Velopack, WPF-UI) are not signed upstream, and the .NET runtime is signed by Microsoft; both kinds ship as they are. A **release file list** carries the SHA-256 hash of every shipped file that has no allowed signature. The list is built into the signed `Navpaky.Manifest.dll`, so it is covered by Navpaky's signature.
- **Velopack's updater and portable launcher stay unsigned.** `vpk pack` rewrites their resources (icon, version information) and packs them in the same run, so no outside signing request can come between the two. The release file list covers them by hash instead (design D2).
- **The publisher pin becomes SignPath Foundation plus the product name.** Every SignPath Foundation project shares one certificate. The update check therefore also requires the file's product name to be `Navpaky`, which SignPath enforces for this project's signing requests (design D5).
- **The update check accepts listed hashes.** An executable or library that carries no allowed signature passes only if its hash is on the release file list in the package's `Navpaky.Manifest.dll`, which must itself carry the Navpaky signature. Everything else is refused as before (**BREAKING** for packages signed with the old test pin, which no release ever used).
- **Privacy, as SignPath's policy requires.** The wizard's Licence page and the welcome window link the privacy policy. `docs/privacy.md` adds the update check and what it sends.
- **Code signing policy.** A new `docs/code-signing-policy.md` names team roles and approvers, links the privacy policy, and carries SignPath's attribution line. `README.md`, the release notes and `docs/release.md` link to it.
- **Lab and dry runs stay unsigned.** The expired lab test certificates are not renewed. The Debug `--update-pin` path for local test certificates stays.
- **Owner tasks:**
  - apply to SignPath Foundation;
  - turn on MFA;
  - create the SignPath project, its artifact configurations and its signing policy;
  - choose approvers;
  - add the API token to the `release` environment;
  - approve each release's signing requests.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `auto-update`:
  - "Only authentic updates are applied": the Navpaky publisher is the pinned SignPath Foundation certificate with product name `Navpaky`; a file that carries no allowed signature passes only when its hash is on the signed release file list.
  - "Releases carry only listed signers": an unsigned file must be on that list.
  - "Portable release asset": the portable zip follows the same rules; its launcher and updater are covered by the release file list.
  - New: releases are signed only by the release workflow, after an approver's approval.
- `install-wizard`:
  - "One signed download": the wizards and the setup carry the Navpaky publisher's signature as now defined.
  - New: the Licence page links the privacy policy.
- `onboarding`: new: the welcome window links the privacy policy next to the telemetry switch.

## Impact

- Code:
  - `src/Navpaky.Win32/Updates/` (`PublisherPin`, `SignaturePolicy`, `PackageSignature`, `SignatureFacts`, `Authenticode`);
  - `src/Navpaky.App/Updates/NavpakyPublisher.cs`;
  - a new `src/Navpaky.Manifest` resource-only project;
  - `Directory.Build.props` (`Product` = `Navpaky`);
  - wizard Licence page and welcome window (privacy link, `Strings` en/uk/ru).
- Release:
  - `.github/workflows/release.yml` (SignPath steps, file list, no `signtool`);
  - `tools/signing/Assert-PackageSigners.ps1`;
  - a new `tools/signing/New-ReleaseFileList.ps1`;
  - SignPath artifact configurations in `.signpath/`.
- Docs: `docs/release.md`, `docs/privacy.md`, new `docs/code-signing-policy.md`, `README.md`, `docs/roadmap.md`.
- External: a SignPath.io project under SignPath Foundation. The `release` environment gets `SIGNPATH_API_TOKEN` (secret) and variables for the organization id and slugs; `VPK_SIGN_PARAMS` is deleted.
- Security-sensitive areas: auto-update and installer; CI.
