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

### Requirement: Start fresh deletes only after a complete install
After Start fresh, the kept data SHALL be deleted only after the whole install has completed, including its Installed apps entry and the application of the wizard's choices. When the install fails at any point, the kept data SHALL be as it was before, or be put back at a later start of the wizard (see "Kept data that can't be put back"). The only exception is when the wizard can neither remove the failed attempt's acknowledgement nor put the data back: its next start may then delete the data.

#### Scenario: Install fails after confirmation
- **WHEN** the user confirms Start fresh, the install fails, and the kept data can be put back
- **THEN** the kept data is still there

#### Scenario: A file is in use when the data is moved aside
- **WHEN** the user confirms Start fresh, and a file in use keeps the local data folder from being moved aside
- **THEN** no file in that folder has moved, and if the install fails, all the kept data is still there

#### Scenario: Stopped right after the data was moved aside
- **WHEN** the install hook stops after it moved the local data folder aside, before it could go on
- **THEN** the install does not count as successful, and all the kept data is put back

### Requirement: Install progress and errors
The Installing page SHALL show progress while the files are copied, and SHALL NOT allow going back. The install SHALL count as successful only when the setup succeeded and every choice was applied. When the install fails, the wizard SHALL say so in the chosen language, keep the earlier state except where another requirement here says otherwise, and offer Close. It SHALL also offer Retry unless "Retry only after the setup stopped" rules it out. Velopack's own windows SHALL NOT appear during the install.

#### Scenario: Setup fails
- **WHEN** the embedded setup ends with an error, and no kept data is left to put back
- **THEN** the wizard shows that the install failed and offers Retry and Close
- **AND** the earlier install, if any, still works

### Requirement: Retry only after the setup stopped
The wizard SHALL offer Retry only once the failed setup, and any install hook that the wizard ran again, is known to have stopped and no Start-fresh backup is left. If either may still be running, it SHALL offer only Close and say so, so two setups never write the same folder. If a backup is left, it SHALL offer only Close and SHALL NOT say that a setup may still be running.

#### Scenario: Setup does not finish
- **WHEN** the embedded setup is still running after the time limit
- **THEN** the wizard stops it and offers Retry only after it has stopped
- **AND** no second setup starts while the first one may still be running

#### Scenario: Install hook does not stop
- **WHEN** the install hook that the wizard ran again can't be stopped, and it hasn't confirmed the choices
- **THEN** the wizard says that the setup may still be running, offers only Close and doesn't put kept data back

#### Scenario: Choices not applied
- **WHEN** the setup reports success but the choices were not all applied, even after the wizard ran the install hook again, and no kept data is left to put back
- **THEN** the wizard reports the install as failed and offers Retry and Close

#### Scenario: Install hook stopped by the setup's time limit
- **WHEN** the setup reports success and the app is installed, but the setup stopped the install hook before it applied the choices (its 30 s limit, as when an antivirus scans the new app on its first start)
- **THEN** the wizard runs the same install hook again itself, without that limit, before reporting Done
- **AND** the install counts as successful once that run has applied every choice

## ADDED Requirements

### Requirement: Kept data that can't be put back
When the kept data can't be put back after a failed install, in either mode, the wizard SHALL offer only Close. It SHALL say that the install didn't finish, that Navpaky's files may be in place and that the data isn't fully back. It SHALL say not to use Navpaky, and to restart Windows and run the wizard again. It SHALL NOT say that a setup is running or that nothing changed. Until a data folder is back, its whole backup SHALL stay where it is.

#### Scenario: A file is in use
- **WHEN** an install fails after Start fresh, and a file keeps the data from being put back
- **THEN** the wizard shows this message and offers only Close

#### Scenario: Later start of the wizard
- **WHEN** putting the data back failed partway, the file is free again, and the wizard starts
- **THEN** every file of the kept data is back, before the wizard looks for kept data

### Requirement: No install over a leftover backup
Right before each install attempt, also a Retry, the wizard SHALL check for a Start-fresh backup left by any earlier attempt, completed or not. When it finds one, or the check fails, it SHALL start no setup, raise no administrator prompt, write no choices and leave the backup as it is. It SHALL say that this attempt changed nothing and how to go on, and offer only Close.

#### Scenario: Backup left
- **WHEN** a Start-fresh backup is still there when the user presses Install
- **THEN** no setup or administrator prompt starts, the backup is unchanged, and the wizard offers only Close

#### Scenario: Retry after the data was put back
- **WHEN** an install fails after Start fresh, the data is put back, and the user presses Retry
- **THEN** the wizard starts the install again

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
When Navpaky is installed for the current user, "For all users" SHALL be unavailable and the page SHALL say that Navpaky is already installed for this account. When Navpaky is installed for all users and not for the current user, "For all users" SHALL be selected and "Just for me" unavailable, and the page SHALL say that Navpaky is installed for all users. Two installs of Navpaky on one account would both start and both update.

#### Scenario: Per-user install exists
- **WHEN** Navpaky is installed for the user in `%LOCALAPPDATA%\Programs\Navpaky` and the user runs the wizard
- **THEN** "Just for me" is selected, "For all users" is disabled, and the page says why

#### Scenario: All-users install exists
- **WHEN** Navpaky is installed for all users but not for the user who runs the wizard
- **THEN** "For all users" is selected, "Just for me" is disabled, and the folder is `%ProgramFiles%\Navpaky`

#### Scenario: Both installs exist
- **WHEN** Navpaky is installed both for all users and for the user who runs the wizard
- **THEN** "Just for me" is selected, "For all users" is disabled, and the page says that Navpaky is already installed for this account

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
When the setup of an all-users install succeeds but the install can't be registered, whatever the error, the wizard SHALL say that Navpaky's files were installed but the install didn't finish. It SHALL NOT say that nothing changed, SHALL NOT report success or start Navpaky, and SHALL offer Retry. If the kept data can't be put back, "Kept data that can't be put back" applies instead. After Start fresh, a backup of the kept data SHALL NOT be deleted because of this attempt.

#### Scenario: Registration fails
- **WHEN** no kept data is left to put back and the setup succeeds, but the installed version can't be read or registering the install fails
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
