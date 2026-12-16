## ADDED Requirements

### Requirement: Release downloads
A tag release SHALL offer as downloads only the install wizard (`NavpakySetup.exe`, `NavpakySetup.zip`) and `Navpaky-Portable.zip`, beside the files automatic updates read (`releases.win.json`, the full package and its signature). It SHALL NOT upload Velopack's standalone `navpaky-app-win-Setup.exe`, which installs without the wizard's checks (owner decision). The wizard SHALL still carry that release's Velopack setup as its payload.

#### Scenario: Release assets
- **WHEN** a version tag is released
- **THEN** the release has no `navpaky-app-win-Setup.exe` asset
- **AND** `releases.win.json` and the full package with its signature are assets, so installed copies still update

## MODIFIED Requirements

### Requirement: Checksums and SmartScreen note in release notes
The release notes SHALL list the SHA-256 hash of every downloadable asset of the release. While the downloads carry no Authenticode signature, the notes SHALL also explain that Windows SmartScreen may warn about an unrecognized app, that "More info" then "Run anyway" starts it, and how to compare a download's hash with the listed one.

#### Scenario: Hashes listed
- **WHEN** a version tag is released
- **THEN** the release notes list a SHA-256 hash for `NavpakySetup.exe`, `NavpakySetup.zip`, `Navpaky-Portable.zip`, the full package and its signature, and each hash matches the uploaded file

#### Scenario: Unsigned release explains SmartScreen
- **WHEN** a version tag is released without a certificate
- **THEN** the release notes explain the "More info → Run anyway" step and how to check a hash with `Get-FileHash`
