## MODIFIED Requirements

### Requirement: One signed download
Each release SHALL offer `NavpakySetup.exe` as the one-file installer download, with Velopack's setup inside it, and `NavpakySetup.zip`, which holds the same wizard as a folder with Velopack's setup as a file in it. Both wizards and the setup SHALL carry a valid Authenticode signature from the Navpaky publisher. A release whose wizard is unsigned or signed by another publisher MUST NOT be published.

#### Scenario: Release assets
- **WHEN** a version tag is released
- **THEN** the GitHub release lists `NavpakySetup.exe` and `NavpakySetup.zip` next to the update packages
- **AND** `NavpakySetup.exe`, the wizard in `NavpakySetup.zip` and the setup each of them runs are signed by the Navpaky publisher

#### Scenario: Same wizard in both downloads
- **WHEN** a user unpacks `NavpakySetup.zip` and runs the `NavpakySetup.exe` in it
- **THEN** the wizard shows the same pages and installs the same version as the one-file `NavpakySetup.exe` of that release

## ADDED Requirements

### Requirement: The folder wizard runs nothing from the temporary folder
The wizard from `NavpakySetup.zip` SHALL run Velopack's setup from its own folder. It SHALL NOT write an executable or library to `%TEMP%` and SHALL NOT load or run one from there, in either install mode. That includes the elevated step of an all-users install. Its log files may still go to `%TEMP%`.

#### Scenario: Install for the current user from the zip
- **WHEN** a user unpacks `NavpakySetup.zip` to a folder and installs Navpaky just for themselves with its wizard
- **THEN** the wizard and Velopack's setup ran from that folder
- **AND** no `.exe` or `.dll` was created under `%TEMP%` during the install

#### Scenario: Install for all users from the zip
- **WHEN** an administrator approves an all-users install started from the unpacked `NavpakySetup.zip`
- **THEN** the elevated step and Velopack's setup ran from the unpacked folder
- **AND** no `.exe` or `.dll` was created under the `%TEMP%` of either account

#### Scenario: The setup is missing from the folder
- **WHEN** the unpacked folder no longer holds Velopack's setup and the user starts the install
- **THEN** the wizard reports that the install failed, and nothing was installed
