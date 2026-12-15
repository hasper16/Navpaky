# Spec Delta

## RENAMED Requirements

- FROM: `### Requirement: One signed download`
- TO: `### Requirement: Installer downloads`

## MODIFIED Requirements

### Requirement: Installer downloads
Each release SHALL offer `NavpakySetup.exe` as the one-file installer download, with Velopack's setup inside it, and `NavpakySetup.zip`, which holds the same wizard as a folder with Velopack's setup as a file in it. When the release is made with an Authenticode certificate, both wizards and the setup SHALL carry a valid Authenticode signature from the Navpaky publisher, and a release whose wizard is unsigned or signed by another publisher MUST NOT be published. Without a certificate they ship unsigned, and the release notes list their SHA-256 hashes (spec `auto-update`, "Checksums and SmartScreen note in release notes").

#### Scenario: Release assets
- **WHEN** a version tag is released
- **THEN** the GitHub release lists `NavpakySetup.exe` and `NavpakySetup.zip` next to the update packages
- **AND** the release notes list the SHA-256 hash of each

#### Scenario: Signed release assets
- **WHEN** a version tag is released with a certificate configured
- **THEN** `NavpakySetup.exe`, the wizard in `NavpakySetup.zip` and the setup each of them runs are signed by the Navpaky publisher

#### Scenario: Same wizard in both downloads
- **WHEN** a user unpacks `NavpakySetup.zip` and runs the `NavpakySetup.exe` in it
- **THEN** the wizard shows the same pages and installs the same version as the one-file `NavpakySetup.exe` of that release, except that it installs only for the current user
