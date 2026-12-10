## MODIFIED Requirements

### Requirement: One signed download
Each release SHALL offer `NavpakySetup.exe` as the one-file installer download, with Velopack's setup inside it, and `NavpakySetup.zip`, which holds the same wizard as a folder with Velopack's setup as a file in it. Both wizards and the setup SHALL carry a valid Authenticode signature from the Navpaky publisher. A release whose wizard is unsigned or signed by another publisher MUST NOT be published.

#### Scenario: Release assets
- **WHEN** a version tag is released
- **THEN** the GitHub release lists `NavpakySetup.exe` and `NavpakySetup.zip` next to the update packages
- **AND** `NavpakySetup.exe`, the wizard in `NavpakySetup.zip` and the setup each of them runs are signed by the Navpaky publisher

#### Scenario: Same wizard in both downloads
- **WHEN** a user unpacks `NavpakySetup.zip` and runs the `NavpakySetup.exe` in it
- **THEN** the wizard shows the same pages and installs the same version as the one-file `NavpakySetup.exe` of that release, except that it installs only for the current user

## ADDED Requirements

### Requirement: The folder wizard runs nothing from the temporary folder
The wizard from `NavpakySetup.zip` SHALL run Velopack's setup from its own folder. It SHALL NOT write an executable or library to `%TEMP%` and SHALL NOT load or run one from there. Its log files may still go to `%TEMP%`.

#### Scenario: Install for the current user from the zip
- **WHEN** a user unpacks `NavpakySetup.zip` to a folder and installs Navpaky just for themselves with its wizard
- **THEN** the wizard and Velopack's setup ran from that folder
- **AND** no `.exe` or `.dll` was created under `%TEMP%` during the install

#### Scenario: The setup is missing from the folder
- **WHEN** the unpacked folder no longer holds Velopack's setup and the user starts the install
- **THEN** the wizard reports that the install failed, and nothing was installed

### Requirement: The folder wizard installs only for the current user
The wizard from `NavpakySetup.zip` SHALL offer only an install for the current user and SHALL NOT start an elevated step; all-users installs and updates stay with `NavpakySetup.exe`. (Owner decision 2026-12-10: the unpacked folder is the user's to change.) The Folder page SHALL say that all-users installs use `NavpakySetup.exe`. Asked for the elevated step directly, the folder wizard SHALL refuse with the elevated step's failure code and run nothing.

#### Scenario: All-users choice from the zip
- **WHEN** a user reaches the Folder page of the wizard from `NavpakySetup.zip`
- **THEN** "For all users" can't be chosen
- **AND** the page says that all-users installs use `NavpakySetup.exe`

#### Scenario: An all-users install already exists
- **WHEN** the user's install is the all-users one, or the wizard could otherwise update an older all-users install, and the user runs the wizard from `NavpakySetup.zip`
- **THEN** the wizard offers no all-users update and starts no elevated step
- **AND** where only the all-users install could be updated, the Folder page can't go on and says to use `NavpakySetup.exe`

#### Scenario: Elevated step asked of the folder wizard
- **WHEN** the wizard from `NavpakySetup.zip` is started with administrator rights and the elevated all-users argument
- **THEN** it exits with the elevated step's failure code
- **AND** Velopack's setup did not run and nothing was installed
