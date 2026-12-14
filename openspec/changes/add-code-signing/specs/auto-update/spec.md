## MODIFIED Requirements

### Requirement: Only authentic updates are applied
Navpaky SHALL read update feeds only over HTTPS from the project's GitHub Releases, fixed in the app. An install that updates in the app SHALL download packages only from there in the same way. It SHALL apply a package only if the package's checksum matches the feed and every executable and library in the package passes the signer rules below.

The Navpaky publisher is a signature that meets all three conditions:
- Windows trusts it;
- its certificate subject and issuing CA match the pin fixed in the app;
- the file's version information names the product `Navpaky`.

The pin names SignPath Foundation's code-signing certificate (owner decision, 2026-12-14). The product-name condition tells Navpaky's files apart from other projects signed with the same certificate (design D5).

Navpaky's own executable and every file whose name starts with `Navpaky` SHALL carry the Navpaky publisher's signature. Any other file, Velopack's updater `Squirrel.exe` included, SHALL meet one of these conditions:
- it carries the Navpaky publisher's signature;
- it carries the valid signature of a third-party publisher on a list fixed in the app: the publishers of the .NET runtime and of the libraries Navpaky ships;
- its SHA-256 hash is on the release file list that `Navpaky.Manifest.dll` in the same package carries.

Otherwise the update MUST be discarded and an Incident recorded. An all-users install downloads and applies no package.

#### Scenario: Tampered package
- **WHEN** a downloaded package's checksum does not match the feed
- **THEN** the package is discarded and the current version keeps running

#### Scenario: Wrong signer
- **WHEN** a package's checksum matches but its executable is unsigned or signed by another publisher
- **THEN** the package is discarded and an Incident records the signature failure

#### Scenario: Runtime library signed by its own publisher
- **WHEN** a package's checksum matches, Navpaky's files carry the Navpaky signature, a .NET runtime library in it carries Microsoft's valid signature, and every other executable and library in the package passes its signer check
- **THEN** the package is applied

#### Scenario: Navpaky file signed by a third party
- **WHEN** a package's checksum matches and a file whose name starts with `Navpaky` carries a valid signature from a listed third-party publisher instead of the Navpaky publisher
- **THEN** the package is discarded and an Incident records the signature failure

#### Scenario: Library signed by an unlisted publisher
- **WHEN** a package's checksum matches and a library in it carries a valid signature from a publisher that is neither Navpaky nor listed, and its hash is not on the release file list
- **THEN** the package is discarded and an Incident records the signature failure

#### Scenario: Another project signed by the same certificate
- **WHEN** a package's checksum matches and its main executable carries a valid SignPath Foundation signature whose version information names a product other than `Navpaky`
- **THEN** the package is discarded and an Incident records the signature failure

#### Scenario: Unsigned upstream library on the release file list
- **WHEN** a package's checksum matches, `Navpaky.Manifest.dll` carries the Navpaky signature, and an unsigned upstream library's SHA-256 hash is on its release file list
- **THEN** that library passes its signer check

#### Scenario: Velopack's updater on the list
- **WHEN** a package's checksum matches, `Squirrel.exe` is unsigned and its path and SHA-256 hash are on the release file list of a `Navpaky.Manifest.dll` that carries the Navpaky signature
- **THEN** `Squirrel.exe` passes its signer check

#### Scenario: Unsigned library not on the list
- **WHEN** a package's checksum matches and an unsigned library's hash is missing from the release file list, or `Navpaky.Manifest.dll` is missing or does not carry the Navpaky signature
- **THEN** the package is discarded and an Incident records the signature failure

### Requirement: Releases carry only listed signers
A tag release SHALL fail before it publishes anything when an executable or library in its update package or portable zip fails the update check's signer rules. This includes a `Navpaky*` file without the Navpaky publisher's signature, and any other file that carries no Navpaky or listed third-party signature and whose path and hash are not on the release file list. A dependency that is signed by a new publisher and not on the list therefore fails the release, not the users' updates.

#### Scenario: New dependency with its own publisher
- **WHEN** a version tag is pushed and the package holds a library signed by a publisher missing from the list and not on the release file list
- **THEN** the release workflow fails and no release is created

#### Scenario: Navpaky file left unsigned
- **WHEN** a version tag is pushed and a file whose name starts with `Navpaky` carries no Navpaky publisher signature
- **THEN** the release workflow fails and no release is created

### Requirement: Portable release asset
Each release SHALL include `Navpaky-Portable.zip`, Velopack's portable package built from the self-contained folder layout. On a tag release, its `Navpaky*` binaries in `current` SHALL carry valid signatures from the Navpaky publisher. Velopack's launcher `Navpaky.exe` and updater `Update.exe` at its root SHALL be on the release file list of the zip's `current\Navpaky.Manifest.dll` (design D2: `vpk` rewrites both while packing). Every other executable and library in it SHALL pass the same signer rules as the update package.

#### Scenario: Release includes portable zip
- **WHEN** a version tag is released
- **THEN** the GitHub release includes `Navpaky-Portable.zip` next to `NavpakySetup.exe` and `NavpakySetup.zip`
- **AND** `Navpaky-Portable.zip` contains `.portable`, `Navpaky.exe`, `Update.exe`, and the `current` folder, all passing the release signer check

#### Scenario: Unsigned or unlisted file in portable zip
- **WHEN** a tag build produces a `Navpaky-Portable.zip` whose `Navpaky.exe` or `Update.exe` is missing from the release file list, or whose `current` binary fails the signer rules
- **THEN** the release workflow fails before publishing

## ADDED Requirements

### Requirement: Releases are signed only after approval
Navpaky's files SHALL be signed only by the release workflow of the project's repository, run for a version tag on GitHub-hosted runners. The workflow sends each signing request to SignPath, and an approver approves it by hand. No signing key, certificate or password SHALL exist in the repository, on a developer machine or on the runner. A release whose signing request is denied or not approved within the wait time SHALL publish nothing. A manual dry run SHALL sign nothing and publish nothing.

#### Scenario: Request not approved
- **WHEN** a version tag is pushed and an approver denies a signing request, or nobody approves it within the wait time
- **THEN** the release workflow fails and no release is created

#### Scenario: Dry run
- **WHEN** the release workflow runs by hand for a version
- **THEN** it sends no signing request, publishes nothing and keeps the unsigned packages as a run artifact

#### Scenario: Only Navpaky's code is signed
- **WHEN** a release is signed
- **THEN** its signing requests hold only files built from the project's source, plus Velopack's setup if SignPath has allowed it in writing
- **AND** upstream libraries and the .NET runtime ship with the signatures their publishers gave them, or unsigned
