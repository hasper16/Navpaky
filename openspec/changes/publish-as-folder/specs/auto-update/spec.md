## MODIFIED Requirements

### Requirement: Only authentic updates are applied
Navpaky SHALL read update feeds only over HTTPS from the project's GitHub Releases, fixed in the app. An install that updates in the app SHALL download packages only from there in the same way, and SHALL apply a package only if its checksum matches the feed and every executable and library in it carries a valid Authenticode signature. Navpaky's own executable, the updater `Squirrel.exe` and every file whose name starts with `Navpaky` SHALL be signed by the Navpaky publisher. Any other file SHALL be signed by the Navpaky publisher or by a third-party publisher on a list fixed in the app: the publishers of the .NET runtime and of the libraries Navpaky ships. Otherwise the update MUST be discarded and an Incident recorded. An all-users install downloads and applies no package.

#### Scenario: Tampered package
- **WHEN** a downloaded package's checksum does not match the feed
- **THEN** the package is discarded and the current version keeps running

#### Scenario: Wrong signer
- **WHEN** a package's checksum matches but its executable is unsigned or signed by another publisher
- **THEN** the package is discarded and an Incident records the signature failure

#### Scenario: Runtime library signed by its own publisher
- **WHEN** a package's checksum matches, Navpaky's files carry the Navpaky signature, and a .NET runtime library in it carries Microsoft's valid signature
- **THEN** the package is applied

#### Scenario: Navpaky file signed by a third party
- **WHEN** a package's checksum matches and `Squirrel.exe` or a file whose name starts with `Navpaky` carries a valid signature from a listed third-party publisher instead of the Navpaky publisher
- **THEN** the package is discarded and an Incident records the signature failure

#### Scenario: Library signed by an unlisted publisher
- **WHEN** a package's checksum matches and a library in it carries a valid signature from a publisher that is neither Navpaky nor listed
- **THEN** the package is discarded and an Incident records the signature failure

## ADDED Requirements

### Requirement: Releases carry only listed signers
A tag release SHALL fail before it publishes anything when an executable or library in its update package is unsigned, or signed by a publisher that is neither the Navpaky publisher nor on the app's third-party list. A dependency signed by a new publisher therefore fails the release, not the users' updates.

#### Scenario: New dependency with its own publisher
- **WHEN** a version tag is pushed and the package holds a library signed by a publisher missing from the list
- **THEN** the release workflow fails and no release is created
