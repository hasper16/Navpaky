## ADDED Requirements

### Requirement: All-users installation
An all-users install SHALL put Navpaky in `%ProgramFiles%\Navpaky` with:
- one Installed apps entry for the whole PC, which reads "Navpaky" and shows the installed version;
- no Installed apps entry in the profile of the administrator who approved the install;
- one Start-menu shortcut shared by every user, and none per user.

Each user's settings and data SHALL stay in that user's own `%APPDATA%\Navpaky` and `%LOCALAPPDATA%\Navpaky`.

#### Scenario: Entries after an all-users install
- **WHEN** an administrator installs Navpaky for all users
- **THEN** Installed apps lists Navpaky once, for every user, with the installed version
- **AND** every user's Start menu shows one Navpaky shortcut that starts Navpaky

#### Scenario: Second user's data
- **WHEN** a second user signs in after an all-users install and changes a setting
- **THEN** the change is saved in that user's own `%APPDATA%\Navpaky` only

### Requirement: Sign-in launch for every user
When the all-users install was made with launch at sign-in on, every user's first sign-in after the install SHALL turn on that user's own launch at sign-in, once. A user, standard or not, SHALL be able to turn it off in Navpaky's settings or in Windows startup apps without an administrator, and an update SHALL NOT turn it on again. The user who ran the wizard SHALL get the choice made in the wizard. With launch at sign-in off in the wizard, no user's launch at sign-in is turned on.

#### Scenario: Second user signs in
- **WHEN** a user who has never signed in since the all-users install signs in
- **THEN** Navpaky starts and shows its Welcome window

#### Scenario: Standard user turns it off
- **WHEN** a standard user turns off "Start Navpaky when I sign in to Windows"
- **THEN** no administrator prompt appears, and Navpaky does not start at that user's next sign-in, also after an update

#### Scenario: Off in the wizard
- **WHEN** the all-users install was made with launch at sign-in off and a second user signs in
- **THEN** Navpaky does not start

### Requirement: Updates of an all-users install
An all-users install SHALL apply an update only when a user chooses "Restart to update". A downloaded update SHALL NOT be applied, nor an approval asked for, when Navpaky starts or a user signs in. Applying an update SHALL first close Navpaky in every session, after it saved that user's settings, word lists and statistics, so a second user's running Navpaky does not make the update fail. After the update, the Installed apps entry SHALL show the new version, and the approving administrator's profile SHALL hold no Installed apps entry of its own. When the approval is declined or times out, Navpaky SHALL keep running the current version and keep offering the update.

#### Scenario: Pending update at start
- **WHEN** an update was downloaded but not applied, and Navpaky starts at sign-in
- **THEN** no UAC or credential prompt appears and Navpaky runs the current version

#### Scenario: Another user runs Navpaky
- **WHEN** an administrator chooses "Restart to update" and approves while another signed-in user has Navpaky running
- **THEN** the other user's Navpaky closes after saving their data, the update is applied, and the administrator's Navpaky restarts in the new version

#### Scenario: Entry after an update
- **WHEN** an update of an all-users install is applied
- **THEN** Installed apps lists Navpaky once, with the new version

#### Scenario: Approval declined
- **WHEN** the user chooses "Restart to update" and declines the prompt
- **THEN** Navpaky runs the current version again and still offers "Restart to update"

### Requirement: Uninstall of an all-users install
The Installed apps entry of an all-users install SHALL start an uninstall that asks for an administrator's approval through a prompt that names Navpaky. The uninstall SHALL remove the app files, the Installed apps entry, the shared Start-menu shortcut and the sign-in setup for new users, and SHALL close Navpaky in every session first, after it saved that user's settings, word lists and statistics. It SHALL ask the data question for the account that approved the uninstall. Other users' data and sign-in entries SHALL stay. A sign-in entry left in another user's profile points to a removed program, and Windows skips it.

#### Scenario: Uninstall from Installed apps
- **WHEN** an administrator uninstalls Navpaky from Installed apps and approves the prompt
- **THEN** `%ProgramFiles%\Navpaky`, the Installed apps entry and the shared Start-menu shortcut are gone
- **AND** a user who signs in for the first time afterwards gets no Navpaky sign-in entry

#### Scenario: Unsaved data when the uninstall starts
- **WHEN** an administrator approves the uninstall while Navpaky runs in two sessions, each with statistics not saved yet
- **THEN** both users' statistics include them, and the other user's other data is unchanged

#### Scenario: Prompt declined
- **WHEN** the uninstall prompt is declined
- **THEN** Navpaky stays installed and listed, and no file is removed

### Requirement: Close request
Only an administrator or Windows itself SHALL be able to ask the Navpaky of an all-users install to close. A standard user SHALL NOT be able to make, change, remove or block that request. A request SHALL end when the step that made it is done with it, and by itself after at most 15 s of the time the PC is awake. A Navpaky that cannot read the request SHALL keep running.

#### Scenario: Standard user tries to make a request
- **WHEN** a standard user tries to create, change or delete the request
- **THEN** Windows refuses, and no Navpaky closes

#### Scenario: The requester crashes
- **WHEN** the process that made the request ends without ending the request
- **THEN** a Navpaky started more than 15 s later, not counting sleep, keeps running

#### Scenario: Request that cannot be trusted
- **WHEN** the request is missing, malformed, expired or too far ahead, cannot be read, or could have been written by a standard user
- **THEN** Navpaky keeps running

### Requirement: Uninstall when Navpaky cannot be closed
When a Navpaky is still running after it was asked to close and then stopped, or closing fails, the uninstall started from Installed apps SHALL remove nothing and say so. When Navpaky cannot be asked to close, it SHALL also stop no Navpaky. It SHALL say that Navpaky is still running only when it knows that. The message SHALL be in the Windows display language as Navpaky's interface maps it, and SHALL name no user and no window.

#### Scenario: Navpaky cannot be closed
- **WHEN** an administrator approves the uninstall from Installed apps and a Navpaky keeps running after it was stopped
- **THEN** a message says that Navpaky is still running and nothing was removed
- **AND** the app files, the Installed apps entry, the shared Start-menu shortcut and the sign-in setup stay

#### Scenario: Closing Navpaky fails
- **WHEN** an administrator approves the uninstall from Installed apps and closing Navpaky fails with an error
- **THEN** a message says that the uninstall could not start and nothing was removed, and does not say that Navpaky is running
- **AND** the app files, the Installed apps entry, the shared Start-menu shortcut and the sign-in setup stay

#### Scenario: Navpaky cannot be asked to close
- **WHEN** an administrator approves the uninstall from Installed apps and the close request cannot be made
- **THEN** every Navpaky keeps running, and a message says that the uninstall could not start and nothing was removed
