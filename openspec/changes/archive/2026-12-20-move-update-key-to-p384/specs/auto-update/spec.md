## MODIFIED Requirements

### Requirement: Release signature
Each tag release SHALL publish, beside its full update package, a release signature file made with the Navpaky release key. Each line of the file SHALL be a signature that covers the package's SHA-256 hash, package id and version. The release key SHALL be ECDSA on NIST P-384; A Release build of Navpaky v0.2.3 and later SHALL accept a signature only from the P-384 release key built into the app; a Debug build MAY instead take a P-384 test key from a `--update-key` file for the local-feed checks (`docs/release.md`). Either build SHALL refuse a key on any other curve. Until the legacy line is dropped (see `docs/release.md`, design decision), the file SHALL also carry, as its first line, a legacy signature made with the previous P-256 release key in the form Navpaky v0.1.0–v0.2.2 verify, so those copies keep updating. The private keys SHALL exist only as secrets of the release environment, never in the repository, logs or artifacts. The P-384 public key SHALL be committed in the repository and built into the app; until it is committed, Navpaky applies no update. The previous P-256 public key SHALL stay in the repository only for the release workflow's check and SHALL NOT be built into the app.

#### Scenario: Signature published with the package
- **WHEN** version `0.2.0` is released
- **THEN** the release lists `navpaky-app-0.2.0-full.nupkg.sig` next to `navpaky-app-0.2.0-full.nupkg`

#### Scenario: No public key built in
- **WHEN** a build without a committed release public key downloads a package
- **THEN** the package is discarded and an Incident records the signature failure

#### Scenario: Older copy updates through the legacy line
- **WHEN** Navpaky v0.2.2, which trusts only the P-256 key, downloads a release whose signature file carries the legacy P-256 line and the P-384 line
- **THEN** the legacy line verifies and the update is applied

#### Scenario: P-256-only signature refused
- **WHEN** Navpaky v0.2.3 or later downloads a package whose signature file carries only a P-256 signature
- **THEN** the package is discarded and an Incident records the signature failure

#### Scenario: P-256 key refused
- **WHEN** a build or a `--update-key` file offers a P-256 public key as the release key
- **THEN** Navpaky treats it as no release key and applies no update

### Requirement: Release key checked before publishing
A tag release SHALL fail before it publishes anything when either release key secret (P-256 legacy or P-384) is missing or holds a key on the wrong curve, when no P-384 public key is committed, when the P-384 line does not verify against the committed P-384 public key, or when the legacy line does not verify against the committed legacy P-256 public key. A dry run SHALL sign both lines with throwaway keys it creates and discards, so the signing path runs without the secrets.

#### Scenario: Secret missing
- **WHEN** a version tag is pushed and the release environment lacks either release key secret
- **THEN** the release workflow fails and no release is created

#### Scenario: Secret and committed key differ
- **WHEN** a version tag is pushed and either secret's key does not match its committed public key
- **THEN** the release workflow fails and no release is created
