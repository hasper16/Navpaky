## MODIFIED Requirements

### Requirement: One signed download
Each release SHALL offer `NavpakySetup.exe` as the one-file installer download, with Velopack's setup inside it, and `NavpakySetup.zip`, which holds the same wizard as a folder with Velopack's setup as a file in it. Both wizards, every `Navpaky*` binary in the folder wizard and the setup SHALL carry a valid Authenticode signature from the Navpaky publisher, as the update check defines it: SignPath Foundation's pinned certificate and the product name `Navpaky`. A release whose wizard is unsigned or signed by another publisher MUST NOT be published.

#### Scenario: Release assets
- **WHEN** a version tag is released
- **THEN** the GitHub release lists `NavpakySetup.exe` and `NavpakySetup.zip` next to the update packages
- **AND** `NavpakySetup.exe`, the wizard in `NavpakySetup.zip` and the setup each of them runs are signed by the Navpaky publisher

#### Scenario: Same wizard in both downloads
- **WHEN** a user unpacks `NavpakySetup.zip` and runs the `NavpakySetup.exe` in it
- **THEN** the wizard shows the same pages and installs the same version as the one-file `NavpakySetup.exe` of that release, except that it installs only for the current user

#### Scenario: Embedded setup signed before the wizard
- **WHEN** a version tag is released
- **THEN** the setup inside `NavpakySetup.exe` is the same signed file as the setup in `NavpakySetup.zip` and in the release's `navpaky-app-win-Setup.exe`

## ADDED Requirements

### Requirement: Privacy policy on the Licence page
The Licence page SHALL show a "Privacy policy" link under the licence text. The link SHALL open Navpaky's privacy policy on the project's GitHub page in the default browser. It SHALL NOT be a condition for Next. The link is required by SignPath Foundation's terms: an installer shows the privacy policy of software that can send data.

#### Scenario: Open the privacy policy
- **WHEN** the user selects "Privacy policy" on the Licence page
- **THEN** the privacy policy opens in the default browser and the wizard stays on the Licence page

#### Scenario: Not required to continue
- **WHEN** the user checks "I accept the licence" without opening the privacy policy
- **THEN** Next is enabled
