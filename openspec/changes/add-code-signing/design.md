# Design

## Context

What exists today:
- `release.yml` publishes the app as a self-contained ReadyToRun folder and runs `vpk pack --signParams $VPK_SIGN_PARAMS`. `vpk` signs every file that has no trusted signature yet. That includes the app's upstream libraries, whose signatures ReadyToRun strips or which never had one. It also includes Velopack's `Update.exe` (packed as `Squirrel.exe`), the portable launcher `Navpaky.exe` and `Setup.exe`.
- The workflow then publishes the one-file wizard around that `Setup.exe` and the folder wizard with `payload\Setup.exe`, and signs both with `signtool` using the same parameters.
- `Assert-PackageSigners.ps1` checks the update package and the portable zip.
- In the app, `PackageSignature.Verify` checks each entry of a downloaded package with `SignaturePolicy`:
  - the main executable, `Squirrel.exe` and `Navpaky*` files need `NavpakyPublisher.Pin`;
  - other files need the pin or one of `NavpakyPublisher.ThirdParty` (Microsoft).
- The pin is `PublisherPin.None`, so every update is refused, and no certificate backs `VPK_SIGN_PARAMS`.

The owner chose SignPath Foundation (2026-12-14). What its terms (signpath.org/terms, read 2026-12-14, marked draft) require:
- **Certificate.** It is issued to SignPath Foundation, which is the publisher users see. Every project in the programme shares it. Projects get no certificate of their own.
- **Build origin.** Signing requests come from a verified build. For OSS projects on GitHub, every job leading up to the request runs on GitHub-hosted runners, and the files are uploaded as workflow artifacts before signing.
- **Approval.** An approver approves every release signing request by hand.
- **Own binaries only.** Only binaries built from the team's own source are signed. Upstream binaries must not be signed with the subscription, but they may ship unsigned inside a signed package.
- **Metadata restrictions.** Signed binaries carry the project's name as product name and one product version per build. SignPath enforces both.
- **MFA.** Every team member uses MFA on SignPath and on GitHub.
- **Code signing policy.** A code signing policy is published (team roles, privacy statement or policy link, attribution line).
- **Privacy.** Software that sends user data to systems the user did not choose describes it in a privacy policy, shows that policy at install, and offers a way to turn those functions off.
- **Licences.** All components are under OSI licences, with no proprietary parts. Navpaky is GPL-3.0. Its libraries are MIT, its fonts OFL, and the .NET runtime is a system library.

Shipped libraries and their upstream signatures (NuGet cache, 2026-12-14):
- Authenticode-signed by their publishers: CommunityToolkit.Mvvm (.NET Foundation) and Microsoft.Diagnostics.Runtime (Microsoft). ReadyToRun strips both signatures from the published copies.
- Not signed: H.NotifyIcon, Sentry, Velopack and WPF-UI.

## Goals / Non-Goals

**Goals:**
- Every executable built from Navpaky's source carries the Navpaky publisher's signature in every download: update package, portable zip, `NavpakySetup.exe`, `NavpakySetup.zip` and `navpaky-app-win-Setup.exe`. So do the three Velopack executables that `vpk` builds into Navpaky (updater, launcher stub, setup), if SignPath consents (Q1).
- The update check accepts exactly what the release ships and nothing signed by another SignPath Foundation project.
- As few signing requests per release as the build order allows.
- The repository meets SignPath Foundation's rules for policy, privacy and roles.

**Non-Goals:**
- V4's blocked-by-policy message and IT page. This change only records how the shared publisher affects them (Q6).
- Renewing lab test certificates. Lab and VM builds stay unsigned (owner, 2026-12-09).
- Re-signing third-party libraries, or getting their maintainers to sign them.
- MSIX, WinGet, or any other signing provider as a fallback.

## Decisions

### D1. SignPath through its GitHub connector, in the tag workflow only

`release.yml` keeps its trigger and its `release` environment. These change:
- **Removed:** the `VPK_SIGN_PARAMS` secret, the `--signParams` argument and the `signtool` step.
- **Signing:** each signing request is two workflow steps. `actions/upload-artifact@v7` uploads the unsigned files, then `signpath/github-action-submit-signing-request@v3` sends the request with `wait-for-completion: true` and `output-artifact-directory`. The workflow copies the signed files back in place. Requests 1 and 2 are made while `vpk pack` waits for them (D3).
- **Secrets and variables:** the only secret is `SIGNPATH_API_TOKEN`, the token of a SignPath submitter user, in the `release` environment. The organization id, project slug and signing-policy slug are environment variables, not secrets.
- **Wait time:** `wait-for-completion-timeout-in-seconds: 3600` per request (design decision: one hour for an approver to act). A request that is denied or times out fails the job, and nothing is published. The owner re-runs the job after approving.
- **Permissions:** `actions: read` and `contents: read` for the connector. The release job keeps `contents: write` for the upload.
- **Runners:** the release job already runs on `windows-latest`, a GitHub-hosted runner, as SignPath requires for OSS projects. No self-hosted runner may ever take part in a release.
- **Dry runs** (`workflow_dispatch`) never enter the environment and send no request. They keep unsigned outputs as today. If SignPath Foundation offers a test-signing policy without approval, dry runs may use it later (Q4). That needs no spec change, because a dry run publishes nothing.

Alternatives considered:
- `vpk pack --signTemplate` calling SignPath's PowerShell module (`Submit-SigningRequest -WaitForCompletion`) or REST API directly. Rejected. Open Source Code Signing requires a trusted build system ([docs.signpath.io/projects](https://docs.signpath.io/projects), "Trusted build systems"). For GitHub, that is the connector, which takes origin data from GitHub rather than from the build script, and only signs files stored as a workflow artifact ([docs.signpath.io/trusted-build-systems/github](https://docs.signpath.io/trusted-build-systems/github), "Checks performed by SignPath"). The PowerShell module's `-Origin` data is supplied by the script, so it cannot pass that check. A script inside `vpk` could only reach the connector through undocumented paths: exposing the runner's artifact token to a script step, or running the action's code outside the runner. D3 keeps the official action and connector instead.
- Azure Artifact Signing or an OV certificate: rejected by the owner (cost).

### D2. Sign only Navpaky's code, plus Velopack's files that `vpk` builds into Navpaky

The requests contain files built from this repository: `Navpaky*.exe` and `Navpaky*.dll` in both wizard builds and the app folder, plus the new `Navpaky.Manifest.dll` (D4). They also contain three Velopack files that `vpk pack` rewrites into Navpaky-specific files:

| File | What `vpk` 1.2.161 does to it | Version information after `vpk` |
|---|---|---|
| Updater `Update.exe`, packed as `Squirrel.exe` | sets the icon from `--icon` (`WindowsPackCommandRunner.cs` 77–84) | product `Velopack`, Velopack's version (`src/bins/build.rs` 17–23) |
| Launcher stub, the portable zip's and install root's `Navpaky.exe` | copies the main executable's resources into Velopack's stub (`WindowsPackCommandRunner.cs` 86–93, 296–306) | Navpaky's: product `Navpaky`, release version |
| `Setup.exe` | rewrites its version information from the package, sets the icon and appends the package (`WindowsPackCommandRunner.cs` 213–226, `ResourceEdit.SetVersionInfo`) | product = `--packTitle` `Navpaky`, release version |

Under SignPath Foundation's "own binaries only" rule they are upstream code, so signing them needs SignPath's written consent (Q1). As `vpk` leaves it, the updater names the product `Velopack`, so it cannot meet a `Navpaky` product-name restriction. The updater keeps Velopack's version information untouched, and gets its own restriction instead: product `Velopack`, file name `Squirrel.exe` (Q1b, option A). The update check mirrors that (D5). Rewriting its version information to `Navpaky` is only option B, kept for the case where SignPath asks for it in writing: changing another project's metadata just to pass a restriction would look like working around it. Each artifact configuration lists its files by `pe-file-set` include patterns (`Navpaky*`, `Squirrel.exe`, `*_ExecutionStub.exe`, `*-Setup.exe`), so a new upstream DLL never slips into a request.

The .NET runtime keeps Microsoft's signatures, as now. Upstream libraries ship as published: unsigned, because ReadyToRun strips a signature and some never had one. The update check covers them by hash (D4).

`Directory.Build.props` sets `<Product>Navpaky</Product>` for every project. Every publish already passes the tag's version, so all of Navpaky's files share one product name and version, as SignPath's metadata restrictions require. Each artifact configuration enforces `product-name` = `Navpaky` and `product-version` = the request's `version` parameter. `Squirrel.exe` is the one exception, with its own entry (Q1b).

**Fallback, if SignPath refuses Q1** (revised with `/opsx:update` before task 4.1): the three Velopack files ship unsigned. A scratch `vpk pack` produces the updater and launcher so that their hashes go on the release file list. The specs drop their signatures from "Only authentic updates are applied", "Portable release asset" and "One signed download". The cost is large for V1, V3 and V4: AppLocker and WDAC policies that allow by publisher block unsigned executables, hash rules change with every release, and SmartScreen may warn on the portable launcher.

### D3. Three signing requests per release; `vpk` waits for the first two

Nesting fixes the order, and `vpk pack` does the nesting itself. In one run it:
1. rewrites the updater and creates the launcher stub;
2. calls its signing hook once for every unsigned PE file in the pack folder;
3. builds the update package and portable zip;
4. writes `Setup.exe` around the package and calls the hook again for `Setup.exe` (`PackageBuilder.cs` 113–161; `WindowsPackCommandRunner.cs` 21–31, 207–256).

The hook skips files Windows already trusts (`CodeSign.ShouldSign`), so the runtime's Microsoft files never reach it. With `--signTemplate "<script> {{file...}}"` and `--signParallel 1000`, each call passes every file in one batch (`CodeSign.Sign` 84–110). A pack therefore makes exactly two hook calls. `--signExclude` names every file that is neither `Navpaky*`, `Squirrel.exe` nor the stub, so upstream libraries never reach the hook.

The hook cannot send a verified request itself (D1), so the workflow relays it:
- The step "Pack" starts `vpk pack` in the background and writes its exit code to a file when it ends.
- `tools/signing/Request-Signing.ps1`, the template script, copies the files it is given to `sign-queue/<n>/in/` and writes `sign-queue/<n>/ready`. It then waits for `sign-queue/<n>/done`, copies the signed files back over the originals, and exits 0. It exits non-zero if `done` does not appear within 70 minutes, or if the files come back unsigned.
- For each of requests 1 and 2, the workflow waits for `ready` (or for `vpk` to fail), then uploads `sign-queue/<n>/in/` with `actions/upload-artifact`, runs the SignPath action into `sign-queue/<n>/out/`, and writes `done`.
- A last step waits for `vpk` and fails the job on a non-zero exit code.

A `vpk` that makes a third hook call, or fewer than two, fails the run: the template script refuses `n > 2`, and the relay steps time out. This catches a `vpk` upgrade that changes the batching.

The three requests:
1. **"pack"**, the first hook call: the app folder's `Navpaky*` files and `Navpaky.Manifest.dll`, `Squirrel.exe` and the launcher stub.
2. **"setup"**, the second hook call: `navpaky-app-win-Setup.exe`. The signed file stays in `releases/` and becomes the folder wizard's `payload\Setup.exe`.
3. **"wizard"**, after `vpk pack` and the one-file publish that embeds the signed setup: `NavpakySetup.exe` plus the folder wizard's `Navpaky*` files, in one zip.

Three requests means three approvals per release, a few minutes apart. Fewer is not possible: the package must be signed inside before `Setup.exe` wraps it, and `Setup.exe` must be signed before the one-file wizard embeds it. No SignPath container type can deep-sign a .NET single-file bundle or Velopack's setup. The run summary lists each request's web URL from the action's output.

`Assert-PackageSigners.ps1` runs after `vpk` ends, on the update package and the portable zip. After request 3, a check covers both wizards and the setup. A failure stops the run before anything is uploaded.

Alternatives considered:
- Sign Navpaky's files before `vpk pack`, then `Setup.exe` after it, without the hook. Rejected: no outside request can sign the updater and stub. `vpk` rewrites them and packs them in the same run, so a signature made before is broken, and one made after does not reach their copies inside the package and setup.
- The e5b87f3 design: ship the updater and stub unsigned, covered by hash. Kept only as the Q1 fallback (D2).

### D4. Release file list in a signed `Navpaky.Manifest.dll`

After `dotnet publish`, `tools/signing/New-ReleaseFileList.ps1` hashes every `.exe` and `.dll` in the app folder that is neither `Navpaky*` nor validly signed by a `ThirdParty` publisher. These are the upstream libraries. The script writes `release-files.json`: `{ "files": [ { "path": "<relative path>", "sha256": "<hex>" } ] }`.

A new resource-only class library, `src/Navpaky.Manifest`, embeds that file as a manifest resource. It is built after the publish with `-p:ReleaseFileList=<path>` and copied into the app folder before `vpk pack`, so it travels in the update package and the portable zip and is signed in request 1. No other project references it. A build without `ReleaseFileList` embeds an empty list, so the solution still builds.

The update check (`PackageSignature.Verify`, on the update worker thread that already runs it) reads `Navpaky.Manifest.dll` from the package. It requires the Navpaky pin on that file first, then reads the resource with `System.Reflection.Metadata` (`PEReader`, `GetManifestResource`). That reads metadata only and loads no code. A file that has no allowed signature passes when its relative path and SHA-256 hash match an entry. A missing, unsigned or unreadable manifest gives `NotSigned` for every file that depended on it.

Alternatives considered:
- Leave upstream DLLs unsigned and skip their check. Rejected: anyone who could replace the feed could swap a library.
- Exclude upstream libraries from ReadyToRun so they keep their publishers' signatures. Rejected: only two of the six have signatures, so the hash list is needed anyway.
- A plain JSON file next to the app. Rejected: SignPath cannot Authenticode-sign JSON, so nothing would protect the list.

### D5. The pin adds the product name

`PublisherPin` gains a `Product` field. `SignaturePolicy.IsPinned` also requires `SignatureFacts.Product` (the file's `ProductName` version resource, read with `FileVersionInfo.GetVersionInfo` on the same worker thread) to equal `Navpaky` ordinally. This holds when the pin's product is set. The updater is the one exception (option A of Q1b): for an entry named `Squirrel.exe` (and the portable zip's `Update.exe`), the product must equal `Velopack` instead. `NavpakyPublisher` holds a second pin with the same subject and CAs, product `Velopack` and that file name. Matching on file name matters, because a `Velopack` product name is accepted nowhere else. The remaining risk: another SignPath Foundation project's Velopack updater could pass in its place. That file is still Velopack's own unmodified code, which Navpaky would run anyway, signed and approved by SignPath. Option B removes even that, by requiring `Navpaky` on the updater too.

`NavpakyPublisher.Pin` names:
- SignPath Foundation's certificate subject;
- the thumbprints of the CAs that issue it;
- the product `Navpaky`.

`ThirdParty` pins keep an empty product, which matches any product.

The product name is what separates Navpaky from every other project signed with the same certificate. SignPath enforces it per project through D2's restrictions, so another project cannot get a file named `Navpaky` signed. A second project actually named Navpaky would be for SignPath to refuse when it registers that project.

The certificate's exact subject and issuer are read from the first signed build, a pre-release tag that installed copies ignore (task 6.2). They are then committed in an ordinary PR before the first real release. Until then, the Navpaky pair in `Assert-PackageSigners.ps1` is unset, and the gate keeps today's rule: the main executable's own signer is the reference that every `Navpaky*` file must match. Once the pair is set, the gate requires it, and the main executable must match it too. SignPath Foundation renews its certificate periodically. A renewal under another CA needs a release that adds that CA first, as `docs/release.md` already says.

The Debug `--update-pin` path keeps working for local test certificates. Test builds carry the product `Navpaky` too, through `Directory.Build.props`.

### D6. Privacy: link our own policy instead of the no-transfer statement

SignPath offers two forms of privacy statement. One is the sentence "will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it". The other is a link to the project's own privacy policy.

The no-transfer sentence is not true for Navpaky. The automatic update check is on by default and sends an HTTPS request to GitHub (IP address, user agent, the version it asks about) without the user asking. Navpaky therefore links its own policy, `docs/privacy.md`, which gains:
- an "Update checks" section: what is requested, from where, how often, and the setting that turns it off;
- a line that GitHub's and Sentry's own privacy policies apply to requests they receive.

Each SignPath condition and how Navpaky meets it:
- **Describe the data in a privacy policy:** `docs/privacy.md`, which already covers crash reports, Usage Digest, setup signal and email sign-up, plus the new update-check section.
- **Show the policy at install:** a link on the wizard's Licence page (new install-wizard requirement). Installs without the wizard get the link in the welcome window (new onboarding requirement).
- **Let the user turn it off:** telemetry is off until the user turns it on, and each part can be turned off later in Settings. Automatic update checks can be turned off in Settings. The wizard also offers it, on by default (Q3, answered). Installs without the wizard (portable zip, plain setup) get the same switch on the welcome window's last step, like the wizard's other choices (onboarding "Main choices up front").

The link opens the policy on the project's GitHub page (`https://github.com/hasper16/Navpaky/blob/main/docs/privacy.md`) with `Process.Start` and `UseShellExecute = true`, on the UI thread. This is the same way the app already opens links.

### D7. Code signing policy and attribution

New `docs/code-signing-policy.md`, headed "Code signing policy", with:
- **Attribution:** "Free code signing provided by SignPath.io, certificate by SignPath Foundation", linking https://about.signpath.io and https://signpath.org.
- **Team roles:**
  - authors: AI coding agents write the code, which the policy states plainly. The orchestrator session merges pull requests into `main` under the owner's account, after the automated gates: CI, CodeQL, CodeRabbit or PR-Agent, and a security review where the change needs one (Q5);
  - reviewer: the owner. Human review happens once per release: before pushing a release tag, the owner reviews the full diff since the previous release (`git diff <previous tag>..main`; for the first release, everything on `main`);
  - approver: the owner only (Q2). The owner approves the release's signing requests only after that review.
- **What is signed:** only files built from this repository (D2). Upstream libraries are listed by name and shipped as their publishers released them. The release file list makes them verifiable (D4).
- **Privacy:** a link to `docs/privacy.md`, and the third-party services whose policies apply (GitHub for releases and update checks, Sentry for crash reports).
- **Reporting:** where to report a suspicious signed file (the repository's security contact and support@signpath.io).

`README.md` gets a "Code signing policy" section that links it and repeats the attribution line. The release notes carry the attribution line and the link; `docs/release.md` adds them to its release-notes checklist.

### D8. Lab, dry runs and local tests

- The expired lab CA and publisher certificate (2026-12-08) are not renewed. VM runs use unsigned builds, as the owner chose on 2026-12-09.
- `docs/release.md`'s local test-certificate recipe stays for by-hand update checks. It gains a note that its certificates expire and how to read the product name.
- Dry runs stay unsigned and run every step except signing and upload (D1). This includes building `Navpaky.Manifest.dll` with a real file list, so the list is tested on every dry run.

## Risks / Trade-offs

- **[Approval latency]** Three approvals per release. A forgotten approval holds the release job, and it times out after one hour per request. → The run summary lists the request links. Re-running the job is safe, because nothing is uploaded before the last check.
- **[Shared publisher]** Any SignPath Foundation project has the same subject and issuer. → The product-name check (D5), which SignPath enforces per project. IT rules in V4 need the same narrowing (Q6).
- **[Terms are a draft]** SignPath's terms are marked draft and may change, for example to require signed libraries inside signed packages. → Q1 is asked in writing at application time. The policy doc records the terms' date.
- **[Relay between `vpk` and the workflow]** `vpk` waits in the background while workflow steps make requests 1 and 2. A hung relay could hold the job. → Every wait has a timeout (70 minutes in the script, a matching one in each relay step), and the job's `timeout-minutes` bounds the whole run. The script refuses a third call, so a `vpk` upgrade that changes batching fails loudly.
- **[Velopack files refused]** If SignPath refuses Q1, the D2 fallback leaves Velopack's three executables unsigned, and publisher-based AppLocker and WDAC rules block them. → Ask early, in the application; V4 must then describe hash or path rules for them (Q6).
- **[ReadyToRun determinism]** The file list is hashed after the publish that ships, never from a second publish, so non-deterministic output cannot cause a mismatch.
- **[Certificate renewal]** A renewal can change the issuing CA, or even the subject text. → The pin lists every CA SignPath announces. A release that adds the new CA ships before the old one expires; `docs/release.md` covers this.
- **[Revocation]** SignPath may revoke the Foundation certificate for a project's violation. Revocation makes existing signatures `Revoked`, so the update check refuses them, as it should.

## Migration Plan

1. The owner applies to SignPath Foundation, sets up the project and the `release` environment, and deletes `VPK_SIGN_PARAMS` (tasks section 1).
2. Code and workflow changes merge, with the pin still `PublisherPin.None`.
3. A pre-release tag (for example `v0.1.0-rc.1`) runs the full signed pipeline. Installed copies ignore pre-releases. The certificate's subject and issuer are read from its files.
4. A PR sets `NavpakyPublisher.Pin` and the script's Navpaky pair. The first real tag follows.

No release exists yet, so no user install has to move. Rollback: revert the workflow commit. The app keeps refusing updates until a pin is set.

## Open Questions

For the owner. Q2, Q3 and Q6 are answered; Q5 is answered too; Q1, Q1b and Q4 wait for SignPath's reply. Q1 must be settled before the workflow task (4.1). Q1's "no" answer revises the specs (D2 fallback).

- **Q1.** May the three Velopack executables that `vpk` builds into each Navpaky release be signed with the Foundation certificate? They are the updater (`Squirrel.exe`/`Update.exe`), the launcher stub (`Navpaky.exe`, carrying Navpaky's resources) and `Setup.exe` (carrying Navpaky's version information and package). Velopack's maintainers write their code, not this project. Ask SignPath in writing in the application. A "no" applies the D2 fallback.
- **Q1b.** How should the updater (product `Velopack` in its version information) meet SignPath's metadata restriction? Ask SignPath with Q1.
  - **Option A (first choice):** `pack.xml` gives `Squirrel.exe` its own entry, restricted to product `Velopack` and that exact file name, while every other file keeps `Navpaky`. The update check accepts `Velopack` only on that file name (D5). If SignPath accepts per-file restrictions inside one artifact configuration, there are still three requests. If it requires a separate artifact configuration, the hook splits its first call into two requests (`pack` and `updater`), so four approvals per release.
  - **Option B (only with SignPath's written yes):** the hook rewrites the updater's version information to product `Navpaky` and the release version before the request, with Win32 `UpdateResource`, keeping Velopack's company and copyright strings. Then no exception is needed anywhere. Without that written yes, B is not built.
- **Q2 (answered 2026-12-15).** Only the owner approves signing requests. Three approvals per release are acceptable, or four if SignPath needs a separate updater configuration (Q1b, option A).
- **Q3 (answered 2026-12-15).** The install wizard's Options page gets "Check for updates automatically", on by default, in addition to the privacy link and the Settings switch. Specified in install-wizard "Install options" and "Choices reach the app", and in auto-update "Automatic update checks".
- **Q4.** Does the SignPath Foundation project come with a test-signing policy without manual approval that dry runs could use?
- **Q5 (answered 2026-12-15).** The code signing policy says plainly that AI agents write the code and that the orchestrator merges PRs after the automated gates (CI, CodeQL, CodeRabbit or PR-Agent, and a security review where needed). The owner is the reviewer and sole approver. Human review happens once per release: before pushing a release tag, the owner reviews the full diff since the previous release (`tag..main`), and only then approves the SignPath signing requests (D7; `docs/release.md` checklist, task 6.1).
- **Q6 (deferred to V4, owner 2026-12-15).** The publisher shown to IT is SignPath Foundation, shared with every project in the programme. An AppLocker publisher rule can narrow it to the product name `NAVPAKY` (and file name). A WDAC signer rule trusts every Foundation-signed program unless it is combined with file attributes. V4's IT page must describe a narrowed rule, and the owner may want to weigh this against V4's goals.
