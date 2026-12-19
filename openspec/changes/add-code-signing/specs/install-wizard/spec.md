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

### Requirement: Install options
The Options page SHALL offer:
- "Start Navpaky when I sign in to Windows", on by default;
- "Create a desktop shortcut", off by default (owner decision). The hint says Navpaky is always in the Start menu and the tray;
- "Check for updates automatically", on by default (owner decision, 2026-12-15). The hint says Navpaky then asks the project's GitHub page for new versions, and that the privacy policy says what that request contains.

After "Use previous settings", all three SHALL be preset from the kept data and show what they were before.

#### Scenario: Defaults
- **WHEN** a new user reaches the Options page
- **THEN** launch at sign-in is on, the desktop shortcut is off and automatic update checks are on

#### Scenario: Shortcut chosen
- **WHEN** the user turns the desktop shortcut on and finishes the install
- **THEN** the user's desktop has a Navpaky shortcut that starts Navpaky

#### Scenario: Sign-in applied without starting
- **WHEN** the user keeps launch at sign-in on and unchecks "Start Navpaky now" on the Done page
- **THEN** Navpaky starts at the user's next sign-in

#### Scenario: Update checks turned off in the wizard
- **WHEN** the user turns "Check for updates automatically" off and finishes the install
- **THEN** Navpaky makes no automatic update check, and Settings shows automatic update checks as off

#### Scenario: Previous update-check choice kept
- **WHEN** the user had turned automatic update checks off, reinstalls and chooses "Use previous settings"
- **THEN** "Check for updates automatically" on the Options page is off

### Requirement: Choices reach the app
The wizard's choices SHALL take effect even when Navpaky is not started after the install:
- the interface language;
- launch at sign-in;
- the desktop shortcut;
- automatic update checks;
- keep or start fresh.

They SHALL be applied when the install completes, before the wizard reports Done. The choices contain no typed text.

#### Scenario: Not started after install
- **WHEN** the user unchecks "Start Navpaky now" and finishes
- **THEN** the chosen interface language, launch at sign-in, desktop shortcut and automatic update checks are already in effect

## ADDED Requirements

### Requirement: Privacy policy on the Licence page
The Licence page SHALL show a "Privacy policy" link under the licence text. The link SHALL open Navpaky's privacy policy on the project's GitHub page in the default browser. It SHALL NOT be a condition for Next. The link is required by SignPath Foundation's terms: an installer shows the privacy policy of software that can send data.

#### Scenario: Open the privacy policy
- **WHEN** the user selects "Privacy policy" on the Licence page
- **THEN** the privacy policy opens in the default browser and the wizard stays on the Licence page

#### Scenario: Not required to continue
- **WHEN** the user checks "I accept the licence" without opening the privacy policy
- **THEN** Next is enabled
