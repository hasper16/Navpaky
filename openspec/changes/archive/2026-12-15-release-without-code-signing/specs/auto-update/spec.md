# Spec Delta

## MODIFIED Requirements

### Requirement: Only authentic updates are applied
Navpaky SHALL read update feeds only over HTTPS from the project's GitHub Releases, fixed in the app. An install that updates in the app SHALL download packages and their release signatures only from there in the same way. It SHALL apply a package only if its checksum matches the feed and its release signature verifies against the Navpaky release key built into the app (see "Release signature"). When the app also pins an Authenticode publisher, every executable and library in the package SHALL in addition carry a valid Authenticode signature: Navpaky's own executable, the updater `Squirrel.exe` and every file whose name starts with `Navpaky` signed by the Navpaky publisher, any other file signed by the Navpaky publisher or by a third-party publisher on a list fixed in the app (the publishers of the .NET runtime and of the libraries Navpaky ships). While no publisher is pinned, the Authenticode check is skipped and the release signature alone decides. Otherwise the update MUST be discarded and an Incident recorded. An all-users install downloads and applies no package.

#### Scenario: Tampered package
- **WHEN** a downloaded package's checksum does not match the feed
- **THEN** the package is discarded and the current version keeps running

#### Scenario: Unsigned release accepted by its release signature
- **WHEN** no Authenticode publisher is pinned, a package's checksum matches the feed and its release signature verifies against the built-in key
- **THEN** the package is applied, although its files carry no Authenticode signature

#### Scenario: Missing release signature
- **WHEN** a package's checksum matches but the release has no signature for it, or the signature cannot be downloaded
- **THEN** the package is discarded, an Incident records the signature failure, and the current version keeps running

#### Scenario: Release signature by another key
- **WHEN** a package's checksum matches but its release signature does not verify against the built-in key, for example because the feed and package were replaced together and signed with another key
- **THEN** the package is discarded and an Incident records the signature failure

#### Scenario: Wrong signer
- **WHEN** an Authenticode publisher is pinned, a package's checksum and release signature are valid, but its executable is unsigned or signed by another publisher
- **THEN** the package is discarded and an Incident records the signature failure

#### Scenario: Runtime library signed by its own publisher
- **WHEN** an Authenticode publisher is pinned, a package's checksum and release signature are valid, Navpaky's files carry the Navpaky signature, a .NET runtime library in it carries Microsoft's valid signature, and every other executable and library in the package passes its signer check
- **THEN** the package is applied

#### Scenario: Navpaky file signed by a third party
- **WHEN** an Authenticode publisher is pinned, a package's checksum and release signature are valid, and `Squirrel.exe` or a file whose name starts with `Navpaky` carries a valid signature from a listed third-party publisher instead of the Navpaky publisher
- **THEN** the package is discarded and an Incident records the signature failure

#### Scenario: Library signed by an unlisted publisher
- **WHEN** an Authenticode publisher is pinned, a package's checksum and release signature are valid, and a library in it carries a valid signature from a publisher that is neither Navpaky nor listed
- **THEN** the package is discarded and an Incident records the signature failure

### Requirement: No downgrades
An install that updates in the app SHALL NOT apply a package whose version is lower than or equal to the running version. The version compared is the one the release signature covers, so a package SHALL be applied only under the version it was signed for. An all-users install SHALL NOT offer such a version.

#### Scenario: Older version in feed
- **WHEN** the feed lists a version lower than the running one as latest
- **THEN** Navpaky does not install it

#### Scenario: Old package relabelled as newer
- **WHEN** a tampered feed lists a genuine older package, with its genuine signature, under a version higher than the running one
- **THEN** the release signature does not verify for that version, the package is discarded and an Incident records the signature failure

#### Scenario: Same or older version for all users
- **WHEN** Navpaky is installed for all users and the feed lists the running version or a lower one as latest
- **THEN** Navpaky says it is up to date and offers no version

### Requirement: Releases carry only listed signers
A tag release made with an Authenticode certificate SHALL fail before it publishes anything when an executable or library in its update package is unsigned, or signed by a publisher that is neither the Navpaky publisher nor on the app's third-party list. A dependency signed by a new publisher therefore fails the release, not the users' updates. A tag release without a certificate skips this check.

#### Scenario: New dependency with its own publisher
- **WHEN** a version tag is pushed with a certificate configured and the package holds a library signed by a publisher missing from the list
- **THEN** the release workflow fails and no release is created

#### Scenario: Release without a certificate
- **WHEN** a version tag is pushed and no certificate is configured
- **THEN** the signer check is skipped and the release continues to the release-signature check

### Requirement: Portable release asset
Each release SHALL include `Navpaky-Portable.zip`, Velopack's portable package built from the self-contained folder layout. On a tag release made with an Authenticode certificate, its launcher `Navpaky.exe`, updater `Update.exe`, and `Navpaky*` binaries SHALL carry valid Authenticode signatures from the Navpaky publisher, and every other executable and library in it SHALL pass the same signer rules as the update package. Without a certificate, the zip ships unsigned and its SHA-256 hash is published in the release notes.

#### Scenario: Release includes portable zip
- **WHEN** a version tag is released
- **THEN** the GitHub release includes `Navpaky-Portable.zip` next to `NavpakySetup.exe` and `NavpakySetup.zip`
- **AND** `Navpaky-Portable.zip` contains `.portable`, `Navpaky.exe`, `Update.exe`, and the `current` folder

#### Scenario: Unsigned or unlisted file in portable zip
- **WHEN** a tag build with a certificate configured produces a `Navpaky-Portable.zip` whose `Navpaky.exe`, `Update.exe`, or `current` binary is unsigned or signed by an unlisted publisher
- **THEN** the release workflow fails before publishing

### Requirement: Portable updates in place
When running as a portable build and the portable folder is writable, Navpaky SHALL check the release feed, enforce the same checksum, version, release-signature and Authenticode rules as an installed build, and apply verified updates in place while keeping portable data and the remembered location choice.

#### Scenario: Writable portable update applied
- **WHEN** a writable portable Navpaky downloads a verified newer package and the user chooses "Restart to update"
- **THEN** the portable folder updates to the new version in place
- **AND** portable data and the remembered data-location choice stay intact

#### Scenario: Wrong signer in portable update
- **WHEN** a writable portable Navpaky downloads a package whose release signature or, with a pinned publisher, Authenticode signature fails its check
- **THEN** the package is discarded, an Incident records the signature failure, and the current version keeps running

## ADDED Requirements

### Requirement: Release signature
Each tag release SHALL publish, beside its full update package, a release signature made with the Navpaky release key. The signature SHALL cover the package's SHA-256 hash, package id and version. The private key SHALL exist only as a secret of the release environment, never in the repository, logs or artifacts. The public key SHALL be committed in the repository and built into the app; until it is committed, Navpaky applies no update.

#### Scenario: Signature published with the package
- **WHEN** version `0.2.0` is released
- **THEN** the release lists `navpaky-app-0.2.0-full.nupkg.sig` next to `navpaky-app-0.2.0-full.nupkg`

#### Scenario: No public key built in
- **WHEN** a build without a committed release public key downloads a package
- **THEN** the package is discarded and an Incident records the signature failure

### Requirement: Release key checked before publishing
A tag release SHALL fail before it publishes anything when the release key secret is missing, when no public key is committed, or when the signature it made does not verify against the committed public key. A dry run SHALL sign with a throwaway key it creates and discards, so the signing path runs without the secret.

#### Scenario: Secret missing
- **WHEN** a version tag is pushed and the release environment has no release key secret
- **THEN** the release workflow fails and no release is created

#### Scenario: Secret and committed key differ
- **WHEN** a version tag is pushed and the secret's key does not match the committed public key
- **THEN** the release workflow fails and no release is created

### Requirement: Release published complete
A tag release SHALL stay unpublished (a draft) until every asset, the release signature and the release notes are uploaded. Installed copies SHALL therefore never see a release without its signature.

#### Scenario: Upload fails midway
- **WHEN** uploading the signature or a wizard fails
- **THEN** the release stays a draft, the feed installed copies read is unchanged, and the workflow fails

### Requirement: Checksums and SmartScreen note in release notes
The release notes SHALL list the SHA-256 hash of every downloadable asset of the release. While the downloads carry no Authenticode signature, the notes SHALL also explain that Windows SmartScreen may warn about an unrecognized app, that "More info" then "Run anyway" starts it, and how to compare a download's hash with the listed one.

#### Scenario: Hashes listed
- **WHEN** a version tag is released
- **THEN** the release notes list a SHA-256 hash for `NavpakySetup.exe`, `NavpakySetup.zip`, `Navpaky-Portable.zip`, `navpaky-app-win-Setup.exe`, the full package and its signature, and each hash matches the uploaded file

#### Scenario: Unsigned release explains SmartScreen
- **WHEN** a version tag is released without a certificate
- **THEN** the release notes explain the "More info → Run anyway" step and how to check a hash with `Get-FileHash`
