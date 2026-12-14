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
- Every executable built from Navpaky's source carries the Navpaky publisher's signature in every download: update package, portable zip, `NavpakySetup.exe`, `NavpakySetup.zip` and `navpaky-app-win-Setup.exe`. Velopack's `Setup.exe` carries it too, if SignPath allows it (Q1). Velopack's updater and launcher stay unsigned but are covered by hash (D2).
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
- **Signing:** each signing request is two steps. `actions/upload-artifact@v7` uploads the unsigned files, then `signpath/github-action-submit-signing-request@v3` sends the request with `wait-for-completion: true` and `output-artifact-directory`. The workflow copies the signed files back in place.
- **Secrets and variables:** the only secret is `SIGNPATH_API_TOKEN`, the token of a SignPath submitter user, in the `release` environment. The organization id, project slug and signing-policy slug are environment variables, not secrets.
- **Wait time:** `wait-for-completion-timeout-in-seconds: 3600` per request (design decision: one hour for an approver to act). A request that is denied or times out fails the job, and nothing is published. The owner re-runs the job after approving.
- **Permissions:** `actions: read` and `contents: read` for the connector. The release job keeps `contents: write` for the upload.
- **Runners:** the release job already runs on `windows-latest`, a GitHub-hosted runner, as SignPath requires for OSS projects. No self-hosted runner may ever take part in a release.
- **Dry runs** (`workflow_dispatch`) never enter the environment and send no request. They keep unsigned outputs as today. If SignPath Foundation offers a test-signing policy without approval, dry runs may use it later (Q4). That needs no spec change, because a dry run publishes nothing.

Alternatives considered:
- `vpk pack --signTemplate` calling SignPath's PowerShell module. This makes one request per `vpk` signing batch, and those requests come from inside a process rather than from a verified GitHub artifact. The GitHub connector's origin check needs the artifact, so this was rejected.
- Azure Artifact Signing or an OV certificate: rejected by the owner (cost).

### D2. Sign only Navpaky's own binaries

The requests contain only files built from this repository. In both wizard builds and the app folder, these are `Navpaky*.exe` and `Navpaky*.dll`, plus the new `Navpaky.Manifest.dll` (D4). Each SignPath artifact configuration lists them by `pe-file-set` include patterns, so a new upstream DLL never slips into a request.

The .NET runtime keeps Microsoft's signatures, as now. Upstream libraries ship as published: unsigned, because ReadyToRun strips a signature and some never had one. The update check covers them by hash (D4).

`Directory.Build.props` sets `<Product>Navpaky</Product>` for every project. Every publish already passes the tag's version, so all files in a request share one product name and version, as SignPath's metadata restrictions require. Each artifact configuration enforces `product-name` = `Navpaky` and `product-version` = the request's `version` parameter.

Velopack's executables are Velopack's code, not Navpaky's, and `vpk pack` 1.2.161 changes two of them while it packs:
- **Updater** (`Update.exe`, packed as `Squirrel.exe`): `vpk` sets its icon from `--icon`. Its version information still names the product `Velopack` and Velopack's own version.
- **Launcher stub** (the portable zip's and the install root's `Navpaky.exe`): `vpk` copies the main executable's resources into it.

`vpk` packs both into the update package and `Setup.exe` in the same run. A signature made before `vpk pack` would break when the resources are rewritten. A signature made afterwards would not reach the copies already inside the package and the setup. Only `vpk`'s own signing hook (`--signTemplate`) runs at the right moment, and it runs inside the process, where the GitHub connector's artifact-based origin check cannot reach (D1). The updater's `Velopack` product name would also fail SignPath's product-name restriction. So **the updater and the launcher ship unsigned**, and the release file list covers them by hash (D4). The cost: SmartScreen may warn when a user starts the portable launcher from a downloaded zip, and IT cannot allow these two files by publisher (Q6).

`Setup.exe` is different: it is the outermost file `vpk` writes, so it can be signed after `vpk pack` (request 2). That is allowed only if SignPath accepts signing Velopack's setup code with Navpaky's package inside (Q1), and only if its version information passes the product-name restriction (task 3.1 checks this). If either fails, the change is revised with `/opsx:update` before the workflow task: `Setup.exe` stays unsigned, request 2 goes away, and "One signed download" drops the setup's signature.

### D3. Three signing requests per release, in build order

Nesting fixes the order: `Setup.exe` contains the update package, and the one-file wizard contains `Setup.exe`. Each signature must exist before its file is wrapped.

1. **Request "binaries"**, after both `dotnet publish` runs, the file list (D4) and before the final `vpk pack`. One zip with two folders:
   - `app/`: the app folder's `Navpaky*` files and `Navpaky.Manifest.dll`;
   - `wizard/`: the folder wizard's `Navpaky*` files.

   `vpk` signs nothing without `--signParams`, so the signed files go into the package as they are.
2. **Request "setup"**, after `vpk pack`: `navpaky-app-win-Setup.exe`. The signed copy replaces the one in `releases/` and becomes the folder wizard's `payload\Setup.exe`.
3. **Request "wizard"**, after the one-file publish that embeds the signed setup: `NavpakySetup.exe`.

Three requests means three approvals per release, a few minutes apart. Fewer is not possible without dropping a signature the specs require: no SignPath container type can deep-sign a .NET single-file bundle or Velopack's setup. The approver gets one email per request. The run summary lists the three requests in order, with each request's web URL from the action's output.

`Assert-PackageSigners.ps1` runs after request 1 on the update package and the portable zip. After request 3, a check covers both wizards and the setup. A failure stops the run before anything is uploaded.

### D4. Release file list in a signed `Navpaky.Manifest.dll`

The list is built in two passes, because Velopack's rewritten updater and launcher exist only after a pack:
1. After `dotnet publish`, a first `vpk pack` with the same arguments writes into a scratch folder, with an empty `Navpaky.Manifest.dll`.
2. `tools/signing/New-ReleaseFileList.ps1` hashes every `.exe` and `.dll` in the app folder that is neither `Navpaky*` nor validly signed by a `ThirdParty` publisher. It adds `Squirrel.exe` from the scratch package, and the portable zip's root `Update.exe` and `Navpaky.exe`.

The final `vpk pack` (after request 1) must reproduce those two Velopack files byte for byte. `Assert-PackageSigners.ps1` checks every listed hash against the final package and portable zip, so any drift fails the release instead of the users' updates (task 3.1 checks the determinism first). The script writes `release-files.json`: `{ "files": [ { "path": "<relative path>", "sha256": "<hex>" } ] }`.

A new resource-only class library, `src/Navpaky.Manifest`, embeds that file as a manifest resource. It is built after the publish with `-p:ReleaseFileList=<path>` and copied into the app folder, so it travels in the update package and the portable zip and is signed in request 1. No other project references it. A build without `ReleaseFileList` embeds an empty list, so the solution still builds.

The update check (`PackageSignature.Verify`, on the update worker thread that already runs it) reads `Navpaky.Manifest.dll` from the package. It requires the Navpaky pin on that file first, then reads the resource with `System.Reflection.Metadata` (`PEReader`, `GetManifestResource`). That reads metadata only and loads no code. A file that has no allowed signature passes when its relative path and SHA-256 hash match an entry. A missing, unsigned or unreadable manifest gives `NotSigned` for every file that depended on it.

Alternatives considered:
- Leave upstream DLLs unsigned and skip their check. Rejected: anyone who could replace the feed could swap a library.
- Exclude upstream libraries from ReadyToRun so they keep their publishers' signatures. Rejected: only two of the six have signatures, so the hash list is needed anyway.
- A plain JSON file next to the app. Rejected: SignPath cannot Authenticode-sign JSON, so nothing would protect the list.

### D5. The pin adds the product name

`PublisherPin` gains a `Product` field. `SignaturePolicy.IsPinned` also requires `SignatureFacts.Product` (the file's `ProductName` version resource, read with `FileVersionInfo.GetVersionInfo` on the same worker thread) to equal `Navpaky` ordinally. This holds when the pin's product is set.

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
- **Let the user turn it off:** telemetry is off until the user turns it on, and each part can be turned off later in Settings. Automatic update checks can be turned off in Settings. Whether the wizard should offer that switch as well is Q3.

The link opens the policy on the project's GitHub page (`https://github.com/hasper16/Navpaky/blob/main/docs/privacy.md`) with `Process.Start` and `UseShellExecute = true`, on the UI thread. This is the same way the app already opens links.

### D7. Code signing policy and attribution

New `docs/code-signing-policy.md`, headed "Code signing policy", with:
- **Attribution:** "Free code signing provided by SignPath.io, certificate by SignPath Foundation", linking https://about.signpath.io and https://signpath.org.
- **Team roles:**
  - committers and reviewers: the repository owner, linking the repository's collaborators;
  - approvers: the people the owner names (Q2).
  - The section also says how changes reach `main`: pull requests only, with required checks and review (Q5).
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
- **[Unsigned Velopack updater and launcher]** SmartScreen may warn on the portable launcher, and IT cannot allow either file by publisher. → They are covered by hash for updates (D4); V4 describes a hash or path rule for them (Q6). If SignPath refuses Q1, `Setup.exe` joins them (D2 fallback).
- **[Non-deterministic pack]** If `vpk` writes the updater or launcher differently in the two passes, the listed hashes no longer match. → The release gate compares them and fails before publishing; task 3.1 checks determinism first.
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

For the owner. Q1 and Q5 must be settled before the workflow task (4.1). Q1's "no" answer revises the specs (D2).

- **Q1.** May Velopack's `Setup.exe`, with Navpaky's update package inside it, be signed with the Foundation certificate? Velopack's maintainers build the setup code, not this project. Ask SignPath in the application. If the answer is no, D2's fallback applies. The updater and launcher are not asked about: `vpk` rewrites them while it packs, so no outside request could sign them (D2).
- **Q2.** Who approves signing requests besides the owner? Is three approvals per release (D3) acceptable?
- **Q3.** The automatic update check is on by default and contacts GitHub without being asked. Is the privacy-policy link plus the Settings switch enough, or should the wizard also offer "Check for updates automatically"?
- **Q4.** Does the SignPath Foundation project come with a test-signing policy without manual approval that dry runs could use?
- **Q5.** AI coding agents write most changes, and the orchestrator session merges PRs under the owner's account after automated reviews. How should the code signing policy describe this, given SignPath's roles (committers, reviewers, approvers)? Should merges need the owner's own review from now on?
- **Q6 (V4, not decided here).** The publisher shown to IT is SignPath Foundation, shared with every project in the programme. An AppLocker publisher rule can narrow it to the product name `NAVPAKY` (and file name). A WDAC signer rule trusts every Foundation-signed program unless it is combined with file attributes. V4's IT page must describe a narrowed rule, and the owner may want to weigh this against V4's goals.
