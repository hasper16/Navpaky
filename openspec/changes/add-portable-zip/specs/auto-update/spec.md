## ADDED Requirements

### Requirement: Portable release asset
Each release SHALL include `Navpaky-Portable.zip`, Velopack's portable package built from the self-contained folder layout. On a tag release, its launcher `Navpaky.exe`, updater `Update.exe`, and `Navpaky*` binaries SHALL carry valid Authenticode signatures from the Navpaky publisher, and every other executable and library in it SHALL pass the same signer rules as the update package.

#### Scenario: Release includes portable zip
- **WHEN** a version tag is released
- **THEN** the GitHub release includes `Navpaky-Portable.zip` next to `NavpakySetup.exe` and `NavpakySetup.zip`
- **AND** `Navpaky-Portable.zip` contains `.portable`, `Navpaky.exe`, `Update.exe`, and the `current` folder, all passing the release signer check

#### Scenario: Unsigned or unlisted file in portable zip
- **WHEN** a tag build produces a `Navpaky-Portable.zip` whose `Navpaky.exe`, `Update.exe`, or `current` binary is unsigned or signed by an unlisted publisher
- **THEN** the release workflow fails before publishing

### Requirement: Portable updates in place
When running as a portable build and the portable folder is writable, Navpaky SHALL check the release feed, enforce the same checksum, version, and Authenticode signature rules as an installed build, and apply verified updates in place while keeping portable data and the remembered location choice.

#### Scenario: Writable portable update applied
- **WHEN** a writable portable Navpaky downloads a verified newer package and the user chooses "Restart to update"
- **THEN** the portable folder updates to the new version in place
- **AND** portable data and the remembered data-location choice stay intact

#### Scenario: Wrong signer in portable update
- **WHEN** a writable portable Navpaky downloads a package whose signature fails the publisher check
- **THEN** the package is discarded, an Incident records the signature failure, and the current version keeps running

### Requirement: Updates disabled on read-only portable folder
When running as a portable build and the portable folder is not writable, automatic and manual update checks and update application SHALL be disabled, and Settings SHALL explain why (owner decision).

#### Scenario: Read-only portable folder
- **WHEN** a portable build starts from a folder the user cannot write to
- **THEN** no update check runs automatically, the tray update item is disabled, and Settings shows why updates are disabled
