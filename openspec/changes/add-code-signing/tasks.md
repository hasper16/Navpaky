# Tasks

Tasks marked **(owner)** need the owner's own accounts, MFA or judgement. Agents never apply, sign up, enter personal data or approve signing requests.

## 1. SignPath setup (owner)

- [ ] 1.1 **(owner)** Answer Q1 and Q1b in `design.md` before task 4.1 (Q2, Q3, Q5 and Q6 were answered on 2026-12-15). Ask SignPath Q1 and Q1b in writing in the application. If Q1 is "no", run `/opsx:update add-code-signing` (D2 fallback) before task 4.1. Verify: the answers are recorded in `design.md`'s Open Questions.
- [ ] 1.2 **(owner)** Turn on MFA for GitHub and apply to SignPath Foundation at signpath.org for `hasper16/Navpaky`. Verify: SignPath's acceptance message.
- [ ] 1.3 **(owner)** Set up the SignPath project. Verify: the project page lists the GitHub trusted build system, the three artifact configurations and the release policy with its approvers.
  - Turn on MFA for every SignPath team member.
  - Create the project and link the GitHub trusted build system.
  - Upload the three artifact configurations from `.signpath/artifact-configurations/` (task 3.2).
  - Create the release signing policy with manual approval, with the owner as the only approver (Q2).
  - Create a submitter user with an API token.
- [ ] 1.4 **(owner)** In the `release` environment:
  - add the secret `SIGNPATH_API_TOKEN`;
  - add the variables `SIGNPATH_ORGANIZATION_ID`, `SIGNPATH_PROJECT_SLUG` and `SIGNPATH_POLICY_SLUG`;
  - delete `VPK_SIGN_PARAMS`.

  Verify: `gh api repos/hasper16/Navpaky/environments/release/secrets` lists only `SIGNPATH_API_TOKEN`, and the variables list the three names.

## 2. Publisher pin with product name (design D5)

- [ ] 2.1 `SignatureFacts` gains `Product`, read from the file's version resource in `Authenticode`. `PublisherPin` gains `Product` and `FileName`, both empty by default (empty file name: any file), and `SignaturePolicy` requires an ordinal match when it is set. Write failing tests first in `SignaturePolicyTests`: matching product → `Valid`; other product → `WrongPublisher`; empty pin product → any product; a `Velopack` pin with file name `Squirrel.exe` → `Valid` for that name only, `WrongPublisher` for any other name (Q1b option A). Verify: `dotnet test tests/Navpaky.Win32.Tests` passes.
- [ ] 2.2 `Directory.Build.props` sets `<Product>Navpaky</Product>`, and the two csproj copies go. Write a test that reads `ProductName` from each built `Navpaky*` assembly in the test output. Verify: `dotnet test` passes, and `(Get-Item src/Navpaky.Core/bin/Release/net11.0-windows/Navpaky.Core.dll).VersionInfo.ProductName` is `Navpaky`.

## 3. Release file list (design D4)

- [ ] 3.1 Check `vpk pack` 1.2.161's signing hook on a local folder publish, with `--signTemplate "<logging script> {{file...}}" --signParallel 1000 --signExclude <regex>` and the release workflow's other arguments. Record any difference from D3 with `/opsx:update`. Verify: the log shows exactly two calls, the first listing only `Navpaky*`, `Squirrel.exe` and the stub, the second only the setup. `Setup.exe`'s and the stub's version information name `Navpaky` and the pack version.
- [ ] 3.2 Add `.signpath/artifact-configurations/pack.xml`, `setup.xml` and `wizard.xml`. `pack.xml` lists `Navpaky*`, `Squirrel.exe` and `*_ExecutionStub.exe`; `setup.xml` lists `*-Setup.exe`; `wizard.xml` lists `NavpakySetup.exe` and the folder wizard's `Navpaky*`. Each enforces `product-name` `Navpaky` and `product-version` from a `version` parameter, except for `Squirrel.exe`, which gets its own entry as Q1b settles (option A: product `Velopack` and that file name; a separate `updater.xml` if SignPath requires one). Verify: each file validates against SignPath's artifact-configuration XSD (xmllint), and no pattern matches an upstream DLL name from a local publish.
- [ ] 3.3 `tools/signing/New-ReleaseFileList.ps1` writes `release-files.json` (path and SHA-256) for every `.exe`/`.dll` in the app folder that is not `Navpaky*` and has no valid `ThirdParty` signature. Pester-style test script first under `tests/signing/`, on a synthetic folder: an unsigned DLL is listed, a Microsoft-signed DLL is not, a `Navpaky*` file is not. Verify: the test script passes.
- [ ] 3.4 Add `src/Navpaky.Manifest` (class library, embedded resource from `$(ReleaseFileList)`, empty list when unset) to `Navpaky.slnx`, with no project references to it. Verify: `dotnet build Navpaky.slnx -c Release` passes, and a build with `-p:ReleaseFileList=<sample>` embeds the sample (a unit test reads it back).
- [ ] 3.5 `PackageSignature.Verify` reads `Navpaky.Manifest.dll` from the package through `PEReader`, after its Navpaky signature passes. A non-`Navpaky*` file without an allowed signature passes only on a matching path and hash. Write failing tests first in `PackageSignatureTests`:
  - a listed unsigned DLL → `Valid`;
  - an unlisted unsigned DLL → `NotSigned`;
  - a listed path with the wrong hash → `NotSigned`;
  - an unsigned or missing manifest → `NotSigned`;
  - an unsigned `Navpaky*` file that is on the list → `NotSigned`.

  Verify: `dotnet test tests/Navpaky.Win32.Tests` passes.
- [ ] 3.6 `Assert-PackageSigners.ps1` applies the same rules as the update check. `Squirrel.exe`, the portable zip's `Update.exe` and `Navpaky.exe`, and every `Navpaky*` file need the Navpaky signer and the product name `Navpaky`. Under Q1b option A, `Squirrel.exe` and the portable `Update.exe` need `Velopack` instead, and `Velopack` fails on any other file. Any other file needs the Navpaky signer, a listed third-party signer, or a path and hash on the release file list of the package's signed `Navpaky.Manifest.dll`; this includes an unlisted signer whose file is on the list. Every listed path must exist with its listed hash. The Navpaky signer is the script's Navpaky pair once set; while the pair is unset (until task 6.3), it is the main executable's own signer, as today (D5). Extend the script test that keeps its pairs equal to `NavpakyPublisher.ThirdParty`. Verify: on synthetic packages, the script passes a listed unsigned DLL and a listed DLL with an unlisted signer; it fails an unlisted unsigned DLL, a listed file whose hash differs, a wrong product name and an unsigned manifest; and both pair modes behave as described.

## 4. Release workflow (design D1, D3)

- [ ] 4.0 `tools/signing/Request-Signing.ps1`, the `vpk` signing hook (D3). It copies the given files to `sign-queue/<n>/in/`, writes `ready`, waits up to 70 minutes for `done`, copies the signed files back over the originals, and exits 0. It exits non-zero on a timeout, on `n > 2`, or when a returned file is not validly signed. Test script first under `tests/signing/`, with a fake relay: a normal round trip, a timeout, a third call, and an unsigned return. Under Q1b option A with a separate `updater.xml`, it splits the first call into two requests. Under option B only, it also rewrites the updater's version information, tested on a sample PE. Verify: the test script passes.
- [ ] 4.1 `release.yml`:
  - remove `SIGN_PARAMS`, `--signParams` and the `signtool` step;
  - after the app publish, build the file list and `Navpaky.Manifest.dll` into the app folder (D4);
  - start `vpk pack` in the background with `--signTemplate` pointing at `Request-Signing.ps1`, `--signParallel 1000` and `--signExclude`; relay requests 1 (`pack`) and 2 (`setup`) through `sign-queue/<n>/` (D3), then wait for `vpk` and fail on its exit code;
  - add request 3 (`wizard`) after the one-file publish. Each request is an `upload-artifact` step plus `signpath/github-action-submit-signing-request@v3` (pinned by commit SHA), with a one-hour wait;
  - set the job's `timeout-minutes` to bound the whole run;
  - add `permissions: actions: read`;
  - write the request URLs to the job summary;
  - keep the signer checks before any upload.

  Verify: `actionlint` passes, and a `workflow_dispatch` dry run on the branch produces all three downloads unsigned, with `Navpaky.Manifest.dll` in the package and a non-empty file list.
- [ ] 4.2 Run a `security-audit` review in guidance mode on the workflow and update-check diff, and record it in the PR body. Verify: the PR body has the four-line Security review section.

## 5. Privacy links (design D6)

- [ ] 5.1 Wizard Licence page: add a "Privacy policy" link under the licence text that opens the policy URL through the existing link opener. Add the string in en/uk/ru. Write a test first in `tests/Navpaky.Setup.Tests`: the command opens the fixed URL, and Next depends only on the check box. Verify: the tests pass; the visual check goes to `deferred-by-hand.md`.
- [ ] 5.2 Welcome window: add a "Privacy policy" link shown on every step from step 1, and next to the telemetry switch on the last step, with strings in en/uk/ru. Write tests first: the link is present on step 1, and the command opens the URL and leaves both consents and the current step unchanged. Verify: `dotnet test` passes; the visual check goes to `deferred-by-hand.md`.
- [ ] 5.4 Wizard Options page: add "Check for updates automatically", on by default, preset from kept data after "Use previous settings", with a hint and strings in en/uk/ru. The install hook applies it with the other choices, before Done (Q3). Write tests first in `tests/Navpaky.Setup.Tests` (default on, kept value preset, choice carried in the hand-off) and in the app's choice-reading tests (an off choice turns `AutoCheckForUpdates` off before the first start). Verify: `dotnet test` passes; the visual check goes to `deferred-by-hand.md`.
- [ ] 5.5 Welcome window, installs without the wizard: step 3 offers "Check for updates automatically", on by default, beside launch at sign-in and the shortcut; it is hidden after a wizard install. Write tests first: shown without the wizard, hidden with it, and turning it off sets `AutoCheckForUpdates` off. Verify: `dotnet test` passes.
- [ ] 5.3 `docs/privacy.md`: add an "Update checks" section (endpoint, frequency, request contents, the Settings switch) and the third-party policies (GitHub, Sentry). Verify: every network request made in `src/` (grep `HttpClient`, `Sentry`, `UpdateManager`) is described in the document.

## 6. Docs and the first signed build

- [ ] 6.1 Write `docs/code-signing-policy.md` (D7), stating that AI agents write the code, that the orchestrator merges after the automated gates, and that the owner is the reviewer (once per release, the full diff since the previous tag) and sole approver (Q5). Link it and the attribution line from `README.md`. Update `docs/release.md`: a checklist step before pushing a tag, where the owner reviews `git diff <previous tag>..main` and approves the signing requests only after that review; SignPath setup instead of `VPK_SIGN_PARAMS`, three approvals, the pre-release pin step, the attribution line in release notes, and the test-certificate expiry note. Update V3 in `docs/roadmap.md`, and add "Release File List" and "Navpaky publisher" to `GLOSSARY.md`. Verify: the release checklist has the review step before the tag push; the policy has the "Code signing policy" heading, the exact attribution text, the roles, and the privacy link; `docs/release.md` has no `VPK_SIGN_PARAMS` left.
- [ ] 6.2 **(owner)** Push a pre-release tag (for example `v0.1.0-rc.1`) and approve its three requests. Then read the subject and issuing CA of the signed `Navpaky.App.exe` with the `docs/release.md` snippet. The run's gate uses the main executable's signer, because the pair is still unset (task 3.6). Verify: the release run is green, and the values are posted in the PR (public certificate data only).
- [ ] 6.3 Set `NavpakyPublisher.Pin` to the subject and CA from 6.2 with product `Navpaky`, and add the same pair to `Assert-PackageSigners.ps1`, which switches the gate to pair mode. Write a test that a file from the pre-release passes `NavpakyPublisher.Verify`, and run the script in pair mode on the pre-release's package. Verify: `dotnet build Navpaky.slnx -c Release` and `dotnet test Navpaky.slnx -c Release --no-build` pass.
- [ ] 6.4 Append by-hand checks for this change to `docs/manual-tests/deferred-by-hand.md`: SmartScreen on both wizards and the portable launcher from a real download, the privacy links, and an in-app update between two signed pre-releases. Verify: the section exists and names each check's pass criteria.

## Workflow follow-up

- After merge, the orchestrator asks for `/opsx:archive add-code-signing` on `chore/archive-add-code-signing`.
- V4 starts only after the owner answers Q6.
