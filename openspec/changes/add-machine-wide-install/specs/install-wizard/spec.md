## MODIFIED Requirements

### Requirement: Branded install wizard
Navpaky SHALL be installed through its own wizard, `NavpakySetup.exe`, drawn in the Navpaky look in the light or dark theme Windows uses. Its pages are Language, Licence, Welcome back (only when kept data is found), Folder, Options, Installing and Done, in that order, with a step counter. The wizard SHALL start without administrator rights. It SHALL ask for elevation only when the user chose "For all users", and then once, when the install starts.

#### Scenario: Navigation
- **WHEN** the user is on any page before Installing
- **THEN** it offers Back (except the first page) and Next, Options offers Install instead of Next, and Done offers Finish

#### Scenario: New install
- **WHEN** a user with no Navpaky data runs `NavpakySetup.exe`
- **THEN** the wizard shows Language, Licence, Folder, Options, Installing and Done, in that order, with no Welcome back page

#### Scenario: Standard user
- **WHEN** a user without administrator rights runs the wizard and finishes it with "Just for me"
- **THEN** no UAC prompt appears and Navpaky is installed for that user

## ADDED Requirements

### Requirement: Install mode
The Folder page SHALL offer two modes: "Just for me", selected by default, and "For all users". "For all users" SHALL say that:
- Windows asks for an administrator's approval when the install starts, with an administrator's password for other accounts;
- updates are installed with this wizard, and each one asks for that approval again;
- Navpaky goes into `%ProgramFiles%\Navpaky` for every account on the PC, and each user keeps their own settings.

#### Scenario: Default mode
- **WHEN** a user with no Navpaky install reaches the Folder page
- **THEN** "Just for me" is selected and the proposed folder is `%LOCALAPPDATA%\Programs\Navpaky`

#### Scenario: All users chosen
- **WHEN** the user selects "For all users"
- **THEN** the page shows the administrator warning and the folder `%ProgramFiles%\Navpaky`, the folder cannot be changed, and no UAC prompt has appeared yet

#### Scenario: Back to just me
- **WHEN** the user selects "For all users" and then "Just for me"
- **THEN** the page shows the per-user folder again, with its rules and without the warning

### Requirement: Sign-in choice over an all-users install
When an all-users install is already registered, the sign-in hint on the Options page SHALL say that the choice applies only to the user's own account. Otherwise, for all users, it SHALL say that the choice applies at every user's first sign-in.

#### Scenario: Update
- **WHEN** Navpaky is installed for all users and any user reaches the Options page
- **THEN** the sign-in hint says that the choice applies only to this account and doesn't change the setup for other users

#### Scenario: First all-users install
- **WHEN** no all-users install is registered and a user reaches the Options page with "For all users" selected
- **THEN** the sign-in hint says that launch at sign-in turns on at each user's first sign-in

### Requirement: Folder rules for all users
For all users, the target SHALL be `%ProgramFiles%\Navpaky`. The wizard SHALL still refuse it when it is not empty and holds no Navpaky install, and SHALL show the space needed and free, as for "Just for me". It SHALL NOT refuse it for being unwritable to the user: the setup runs with administrator rights.

#### Scenario: Program Files folder
- **WHEN** the user selects "For all users" and `%ProgramFiles%\Navpaky` does not exist
- **THEN** Next is enabled when the drive has the space the install needs

#### Scenario: Foreign files in the Program Files folder
- **WHEN** `%ProgramFiles%\Navpaky` holds files that are not a Navpaky install
- **THEN** Next is disabled and the page says the folder is not empty

### Requirement: An existing install keeps its mode
When Navpaky is installed for the current user, "For all users" SHALL be unavailable and the page SHALL say that Navpaky is already installed for this account. When Navpaky is installed for all users, "For all users" SHALL be selected and "Just for me" unavailable, and the page SHALL say that Navpaky is installed for all users. Two installs of Navpaky on one account would both start and both update.

#### Scenario: Per-user install exists
- **WHEN** Navpaky is installed for the user in `%LOCALAPPDATA%\Programs\Navpaky` and the user runs the wizard
- **THEN** "Just for me" is selected, "For all users" is disabled, and the page says why

#### Scenario: All-users install exists
- **WHEN** Navpaky is installed for all users and any user runs the wizard
- **THEN** "For all users" is selected, "Just for me" is disabled, and the folder is `%ProgramFiles%\Navpaky`

### Requirement: Close Navpaky before an all-users install
After the administrator's approval and before the setup starts, an all-users install SHALL close every Navpaky of the all-users install, in every session, after it saved that user's settings, word lists and statistics. A Navpaky that doesn't close in time SHALL be stopped. "Just for me" installs close Navpaky as before.

#### Scenario: Reinstall with unsaved data
- **WHEN** an administrator approves an all-users install over an existing one, while Navpaky runs in two sessions, each with statistics not saved yet
- **THEN** both exit normally before the setup starts, and both users' statistics include them

#### Scenario: Navpaky that has just been created
- **WHEN** a Navpaky of the all-users install has been created but has loaded nothing yet
- **THEN** it counts as running

#### Scenario: Prompt declined with Navpaky running
- **WHEN** the prompt of an all-users install is declined
- **THEN** every Navpaky keeps running

### Requirement: All-users install when Navpaky cannot be closed
When a Navpaky is still running after it was stopped, or closing fails, the setup SHALL NOT start and the existing install SHALL stay as it is. The wizard SHALL say that nothing was changed and offer Retry and Close. It SHALL say that Navpaky is still running only when it knows that. The message SHALL name no user and no window. When Navpaky cannot be asked to close, no Navpaky SHALL be stopped.

#### Scenario: Navpaky cannot be closed
- **WHEN** a Navpaky of the all-users install keeps running after it was stopped
- **THEN** the setup doesn't start, and the wizard says that Navpaky is still running and nothing was changed

#### Scenario: Closing Navpaky fails
- **WHEN** closing Navpaky fails with an error
- **THEN** the setup doesn't start, and the wizard says that the install couldn't start and nothing was changed, and does not say that Navpaky is running

### Requirement: All-users install that isn't registered
When the setup of an all-users install succeeds but the install can't be registered, whatever the error, the wizard SHALL say that Navpaky's files were installed but the install didn't finish. It SHALL NOT say that nothing changed, SHALL NOT report success or start Navpaky, and SHALL offer Retry. After Start fresh, a backup of the kept data SHALL NOT be deleted because of this attempt.

#### Scenario: Registration fails
- **WHEN** the setup succeeds, but the installed version can't be read or registering the install fails
- **THEN** the wizard says that the files were installed but the install didn't finish, and offers Retry and Close

#### Scenario: Retry registers a first install
- **WHEN** a first all-users install wasn't registered, and Retry succeeds
- **THEN** the install is registered, and sign-in follows the wizard's choice for every user

#### Scenario: Retry registers an update
- **WHEN** an all-users update wasn't registered, and Retry succeeds
- **THEN** Installed apps lists Navpaky once, with the new version, and other users' sign-in setup is unchanged

#### Scenario: Kept data that can't be put back
- **WHEN** registration fails after Start fresh moved the kept data aside, and it can't be put back
- **THEN** the next start of the wizard puts it back and doesn't delete it

### Requirement: Elevation for an all-users install
For all users, pressing Install SHALL raise one UAC prompt for the Navpaky wizard. Everything that needs administrator rights SHALL run in that elevated wizard, with no window of its own. The elevated part SHALL NOT run, write or delete files at paths the unelevated user chose or can change. When the prompt is declined or times out, the wizard SHALL report the install as failed, change nothing, and offer Retry and Close.

#### Scenario: Approved
- **WHEN** an administrator selects "For all users", presses Install and approves the UAC prompt
- **THEN** Navpaky is installed in `%ProgramFiles%\Navpaky` and the wizard shows Done

#### Scenario: Declined
- **WHEN** the user presses Install for all users and declines the UAC prompt
- **THEN** the wizard says the install failed and offers Retry and Close
- **AND** nothing is installed and kept data is unchanged

### Requirement: Own choices in an all-users install
The choices in the wizard (interface language, sign-in, desktop shortcut, keep or start fresh) SHALL apply to the user who ran it, also when an administrator approved with their own password.

#### Scenario: Standard user with an administrator's password
- **WHEN** a standard user installs for all users and an administrator types their password at the prompt
- **THEN** Navpaky is installed for all users, and the standard user's interface language, sign-in and desktop shortcut follow the wizard's choices
