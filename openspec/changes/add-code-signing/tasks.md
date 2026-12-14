# Tasks

Tasks marked **(owner)** need the owner's own accounts, MFA or judgement. Agents never apply, sign up, enter personal data or approve signing requests.

## 1. SignPath setup (owner)

- [ ] 1.1 **(owner)** Answer Q1, Q2 and Q5 in `design.md` before task 4.1. Ask SignPath Q1 in writing in the application. If Q1 is "no", run `/opsx:update add-code-signing` (D2 fallback) before task 4.1. Verify: the answers are recorded in `design.md`'s Open Questions.
- [ ] 1.2 **(owner)** Turn on MFA for GitHub and apply to SignPath Foundation at signpath.org for `hasper16/Navpaky`. Verify: SignPath's acceptance message.
- [ ] 1.3 **(owner)** Set up the SignPath project. Verify: the project page lists the GitHub trusted build system, the three artifact configurations and the release policy with its approvers.
  - Turn on MFA for every SignPath team member.
  - Create the project and link the GitHub trusted build system.
  - Upload the three artifact configurations from `.signpath/artifact-configurations/` (task 3.2).
  - Create the release signing policy with manual approval, and name the approvers (Q2).
  - Create a submitter user with an API token.
- [ ] 1.4 **(owner)** In the `release` environment:
  - add the secret `SIGNPATH_API_TOKEN`;
  - add the variables `SIGNPATH_ORGANIZATION_ID`, `SIGNPATH_PROJECT_SLUG` and `SIGNPATH_POLICY_SLUG`;
  - delete `VPK_SIGN_PARAMS`.

  Verify: `gh api repos/hasper16/Navpaky/environments/release/secrets` lists only `SIGNPATH_API_TOKEN`, and the variables list the three names.

## 2. Publisher pin with product name (design D5)

- [ ] 2.1 `SignatureFacts` gains `Product`, read from the file's version resource in `Authenticode`. `PublisherPin` gains `Product`, empty by default, and `SignaturePolicy` requires an ordinal match when it is set. Write failing tests first in `SignaturePolicyTests`: matching product → `Valid`; other product → `WrongPublisher`; empty pin product → any product. Verify: `dotnet test tests/Navpaky.Win32.Tests` passes.
- [ ] 2.2 `Directory.Build.props` sets `<Product>Navpaky</Product>`, and the two csproj copies go. Write a test that reads `ProductName` from each built `Navpaky*` assembly in the test output. Verify: `dotnet test` passes, and `(Get-Item src/Navpaky.Core/bin/Release/net11.0-windows/Navpaky.Core.dll).VersionInfo.ProductName` is `Navpaky`.

## 3. Release file list (design D4)

- [ ] 3.1 Check how `vpk pack` 1.2.161 writes Velopack's files, on a local unsigned folder publish packed twice with the release workflow's arguments. Record the answers in D2/D4 with `/opsx:update` if they differ from the design. Verify: the answers are recorded in the design.
  - Are `Squirrel.exe` in the package and `Update.exe` and `Navpaky.exe` in the portable zip byte-identical across the two packs, also when only the `Navpaky*` files differ (signed or not)?
  - Does `Setup.exe` carry the product name `Navpaky` and the pack version in its version information? If not, request 2 cannot pass SignPath's restriction, and D2's fallback applies.
- [ ] 3.2 Add `.signpath/artifact-configurations/binaries.xml`, `setup.xml` and `wizard.xml`. `binaries.xml` and `wizard.xml` use `pe-file-set` include patterns for `Navpaky*` only; `setup.xml` names `navpaky-app-win-Setup.exe` (D2/D3). Each enforces `product-name` `Navpaky` and `product-version` from a `version` parameter. Verify: each file validates against SignPath's artifact-configuration schema (xmllint with the published XSD), and `binaries.xml` matches no upstream DLL name from a local publish.
- [ ] 3.3 `tools/signing/New-ReleaseFileList.ps1` writes `release-files.json` (path and SHA-256) for every `.exe`/`.dll` that is not `Navpaky*` and has no valid `ThirdParty` signature, plus `Squirrel.exe` from a given scratch package and `Update.exe` and `Navpaky.exe` from a given scratch portable zip (D4). Pester-style test script first under `tests/signing/`, on a synthetic folder and package: an unsigned DLL is listed, a Microsoft-signed DLL is not, a `Navpaky*` file in `current` is not, and the three Velopack files are. Verify: the test script passes.
- [ ] 3.4 Add `src/Navpaky.Manifest` (class library, embedded resource from `$(ReleaseFileList)`, empty list when unset) to `Navpaky.slnx`, with no project references to it. Verify: `dotnet build Navpaky.slnx -c Release` passes, and a build with `-p:ReleaseFileList=<sample>` embeds the sample (a unit test reads it back).
- [ ] 3.5 `PackageSignature.Verify` reads `Navpaky.Manifest.dll` from the package through `PEReader`, after its Navpaky signature passes. A non-`Navpaky*` file without an allowed signature passes only on a matching path and hash. Write failing tests first in `PackageSignatureTests`:
  - a listed unsigned DLL → `Valid`;
  - an unlisted unsigned DLL → `NotSigned`;
  - a listed path with the wrong hash → `NotSigned`;
  - an unsigned or missing manifest → `NotSigned`;
  - an unsigned `Navpaky*` file that is on the list → `NotSigned`.

  Verify: `dotnet test tests/Navpaky.Win32.Tests` passes.
- [ ] 3.6 `Assert-PackageSigners.ps1` applies the same rules as the update check. A `Navpaky*` file needs the Navpaky signer and product name. Any other file needs the Navpaky signer, a listed third-party signer, or a path and hash on the release file list of the package's signed `Navpaky.Manifest.dll`; this includes an unlisted signer whose file is on the list. Every listed path must exist with its listed hash. The Navpaky signer is the script's Navpaky pair once set; while the pair is unset (until task 6.3), it is the main executable's own signer, as today (D5). Extend the script test that keeps its pairs equal to `NavpakyPublisher.ThirdParty`. Verify: on synthetic packages, the script passes a listed unsigned DLL and a listed DLL with an unlisted signer; it fails an unlisted unsigned DLL, a listed file whose hash differs, a wrong product name and an unsigned manifest; and both pair modes behave as described.

## 4. Release workflow (design D1, D3)

- [ ] 4.1 `release.yml`:
  - remove `SIGN_PARAMS`, `--signParams` and the `signtool` step;
  - after the app publish, run the scratch `vpk pack`, then build the file list and `Navpaky.Manifest.dll` (D4);
  - add request 1 (`binaries`) before `vpk pack`, request 2 (`setup`) after it, and request 3 (`wizard`) after the one-file publish. Each request is an `upload-artifact` step plus `signpath/github-action-submit-signing-request@v3` (pinned by commit SHA), with a one-hour wait and the signed files copied back;
  - add `permissions: actions: read`;
  - write the request URLs to the job summary;
  - keep the signer checks before any upload.

  Verify: `actionlint` passes, and a `workflow_dispatch` dry run on the branch produces all three downloads unsigned, with `Navpaky.Manifest.dll` in the package and a non-empty file list.
- [ ] 4.2 Run a `security-audit` review in guidance mode on the workflow and update-check diff, and record it in the PR body. Verify: the PR body has the four-line Security review section.

## 5. Privacy links (design D6)

- [ ] 5.1 Wizard Licence page: add a "Privacy policy" link under the licence text that opens the policy URL through the existing link opener. Add the string in en/uk/ru. Write a test first in `tests/Navpaky.Setup.Tests`: the command opens the fixed URL, and Next depends only on the check box. Verify: the tests pass; the visual check goes to `deferred-by-hand.md`.
- [ ] 5.2 Welcome window: add a "Privacy policy" link shown on every step from step 1, and next to the telemetry switch on the last step, with strings in en/uk/ru. Write tests first: the link is present on step 1, and the command opens the URL and leaves both consents and the current step unchanged. Verify: `dotnet test` passes; the visual check goes to `deferred-by-hand.md`.
- [ ] 5.3 `docs/privacy.md`: add an "Update checks" section (endpoint, frequency, request contents, the Settings switch) and the third-party policies (GitHub, Sentry). Verify: every network request made in `src/` (grep `HttpClient`, `Sentry`, `UpdateManager`) is described in the document.

## 6. Docs and the first signed build

- [ ] 6.1 Write `docs/code-signing-policy.md` (D7). Link it and the attribution line from `README.md`. Update `docs/release.md`: SignPath setup instead of `VPK_SIGN_PARAMS`, three approvals, the pre-release pin step, the attribution line in release notes, and the test-certificate expiry note. Update V3 in `docs/roadmap.md`, and add "Release File List" and "Navpaky publisher" to `GLOSSARY.md`. Verify: the policy has the "Code signing policy" heading, the exact attribution text, the roles, and the privacy link; `docs/release.md` has no `VPK_SIGN_PARAMS` left.
- [ ] 6.2 **(owner)** Push a pre-release tag (for example `v0.1.0-rc.1`) and approve its three requests. Then read the subject and issuing CA of the signed `Navpaky.App.exe` with the `docs/release.md` snippet. The run's gate uses the main executable's signer, because the pair is still unset (task 3.6). Verify: the release run is green, and the values are posted in the PR (public certificate data only).
- [ ] 6.3 Set `NavpakyPublisher.Pin` to the subject and CA from 6.2 with product `Navpaky`, and add the same pair to `Assert-PackageSigners.ps1`, which switches the gate to pair mode. Write a test that a file from the pre-release passes `NavpakyPublisher.Verify`, and run the script in pair mode on the pre-release's package. Verify: `dotnet build Navpaky.slnx -c Release` and `dotnet test Navpaky.slnx -c Release --no-build` pass.
- [ ] 6.4 Append by-hand checks for this change to `docs/manual-tests/deferred-by-hand.md`: SmartScreen on both wizards from a real download, what SmartScreen shows for the unsigned portable launcher, the privacy links, and an in-app update between two signed pre-releases. Verify: the section exists and names each check's pass criteria.

## Workflow follow-up

- After merge, the orchestrator asks for `/opsx:archive add-code-signing` on `chore/archive-add-code-signing`.
- V4 starts only after the owner answers Q6.
