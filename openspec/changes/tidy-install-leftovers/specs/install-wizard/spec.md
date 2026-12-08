## ADDED Requirements

### Requirement: An updater-only folder isn't an install
The wizard SHALL count the current user's Installed apps entry as an install only when the folder it names holds both Velopack's updater and the Navpaky app. A folder that holds only Velopack's leftovers (the updater, its packages folder and its log files), with no app and no launcher, SHALL be accepted as an empty install folder. Any other content SHALL keep today's "not empty" refusal. The rule for an all-users entry SHALL NOT change.

#### Scenario: Stale entry and the fallback folder
- **WHEN** the user's entry names `%LOCALAPPDATA%\navpaky-app`, which holds only the updater, and the user runs the wizard
- **THEN** "Just for me" and "For all users" are offered as for a user without an install, and the folder can be changed

#### Scenario: Install into the updater-only folder
- **WHEN** the user picks or is offered a folder that holds only the updater, its packages folder and its log files
- **THEN** Next is enabled when the folder is writable and has the space needed, and no extra files are listed for deletion

#### Scenario: Other files beside the updater
- **WHEN** the folder holds the updater and any other file or folder
- **THEN** Next is disabled and the page says the folder is not empty

#### Scenario: Complete per-user install
- **WHEN** the user's entry names a folder that holds the updater and the app
- **THEN** the wizard keeps that folder and mode, as before
