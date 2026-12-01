# auto-update Specification

## Purpose

Defines how Navpaky is installed for a Windows user, how it finds, verifies and applies updates without exposing users to tampered builds, and how it is removed.

## Requirements

### Requirement: Per-user installation
The install wizard SHALL install Navpaky for the current Windows user without administrator rights. It installs into the folder the user confirmed (spec `install-wizard`) and adds a Start menu entry and an entry in Windows "Installed apps". It then starts Navpaky if the user asked for it. Updates SHALL keep using the folder of the install. An install made before this change (in `%LOCALAPPDATA%\navpaky-app`) SHALL keep its folder, and a reinstall over it SHALL use that folder.

#### Scenario: Standard user installs
- **WHEN** a user without administrator rights runs the wizard and finishes with "Start Navpaky now" checked
- **THEN** Navpaky is installed, appears in the Start menu and Installed apps, and is running

#### Scenario: Installed under the product name
- **WHEN** the wizard finishes with the proposed folder
- **THEN** the app files are under `%LOCALAPPDATA%\Programs\Navpaky`
- **AND** the Start menu and Installed apps entries read "Navpaky"
- **AND** settings are kept under `%APPDATA%\Navpaky` and machine-local state under `%LOCALAPPDATA%\Navpaky`

#### Scenario: Chosen folder
- **WHEN** the user installs into `D:\Apps\Navpaky`
- **THEN** the Installed apps entry points to `D:\Apps\Navpaky`, and later updates are applied there without a UAC prompt

#### Scenario: Earlier install kept in place
- **WHEN** Navpaky 0.4 is installed in `%LOCALAPPDATA%\navpaky-app` and the user runs the wizard
- **THEN** Navpaky is installed again into `%LOCALAPPDATA%\navpaky-app` and keeps one Installed apps entry

### Requirement: Automatic update checks
When automatic checks are on (default), Navpaky SHALL check for updates at start and every 24 hours (design decision). The tray menu item "Check for updates" SHALL check immediately and report the result. An install for one user SHALL download a newer version. An all-users install SHALL only check (see "Updates of an all-users install").

#### Scenario: No update
- **WHEN** the user selects "Check for updates" and Navpaky is current
- **THEN** Navpaky says it is up to date

#### Scenario: Update available
- **WHEN** a newer version exists and Navpaky is installed for one user
- **THEN** Navpaky downloads it in the background and offers "Restart to update"

### Requirement: Only authentic updates are applied
Navpaky SHALL read update feeds only over HTTPS from the project's GitHub Releases, fixed in the app. An install that updates in the app SHALL download packages only from there in the same way, and SHALL apply a package only if its checksum matches the feed and its executables carry a valid Authenticode signature from the Navpaky publisher. Otherwise the update MUST be discarded and an Incident recorded. An all-users install downloads and applies no package.

#### Scenario: Tampered package
- **WHEN** a downloaded package's checksum does not match the feed
- **THEN** the package is discarded and the current version keeps running

#### Scenario: Wrong signer
- **WHEN** a package's checksum matches but its executable is unsigned or signed by another publisher
- **THEN** the package is discarded and an Incident records the signature failure

### Requirement: No downgrades
An install that updates in the app SHALL NOT apply a package whose version is lower than or equal to the running version. An all-users install SHALL NOT offer such a version.

#### Scenario: Older version in feed
- **WHEN** the feed lists a version lower than the running one as latest
- **THEN** Navpaky does not install it

#### Scenario: Same or older version for all users
- **WHEN** Navpaky is installed for all users and the feed lists the running version or a lower one as latest
- **THEN** Navpaky says it is up to date and offers no version

### Requirement: Update preserves user data
Applying an update in the app SHALL keep settings, word lists, statistics and launch-at-sign-in state. Updating an all-users install through the wizard SHALL keep all of these for every other user. For the user who runs the wizard, they follow the wizard's choices.

#### Scenario: After update
- **WHEN** Navpaky restarts into a new version
- **THEN** all settings and Protected Words are unchanged

#### Scenario: Other users after an all-users update
- **WHEN** a user updates an all-users install through the wizard
- **THEN** every other user's settings, word lists, statistics and launch at sign-in are unchanged

### Requirement: Clean uninstall
Uninstalling SHALL remove the app files, the Start menu entry, the desktop shortcut Navpaky created and the sign-in entry. It SHALL ask once whether to delete Navpaky's data (settings, word lists, statistics, logs, in both data folders): both folders are kept if the user declines and deleted only on an explicit yes.

The uninstaller SHALL wait for the answer before it reports the removal as complete, for at most 50 seconds (design decision: Velopack 1.2.161 ends its uninstall hook after 60 seconds). If the wait runs out, the question stays open and data is deleted only after an explicit yes.

Data SHALL be kept when Navpaky was installed again while the question was open. Every installation records a new install marker in `%LOCALAPPDATA%\Navpaky`, and a marker that changed since the question appeared shows the reinstall.

A yes given while the uninstall is still running SHALL delete the data at once (design decision of rename-to-navpaky: waiting for the install root to go deadlocked with the uninstall hook that waits for the answer).

#### Scenario: Uninstall with data removal
- **WHEN** the user uninstalls and chooses to delete data
- **THEN** neither `%APPDATA%\Navpaky` nor `%LOCALAPPDATA%\Navpaky` exists and Navpaky no longer starts at sign-in

#### Scenario: Uninstall keeping data
- **WHEN** the user uninstalls and declines to delete data
- **THEN** settings and word lists are still in `%APPDATA%\Navpaky`, statistics and logs in `%LOCALAPPDATA%\Navpaky`
- **AND** a later run of the wizard offers to use them (Welcome back)

#### Scenario: Desktop shortcut removed
- **WHEN** the user installed with a desktop shortcut and then uninstalls
- **THEN** the desktop has no Navpaky shortcut

#### Scenario: Delete while the uninstall is still running
- **WHEN** the user answers the data question with delete before the uninstaller has removed the app files, and Navpaky was not installed again
- **THEN** both data folders are deleted and no message says Navpaky was installed again

#### Scenario: Question before completion
- **WHEN** the user uninstalls Navpaky
- **THEN** the data question appears first, and the message that the removal is complete appears only after the user answers or 50 seconds pass

#### Scenario: Reinstalled while the question is open
- **WHEN** the user installs Navpaky again while the data question of an earlier uninstall is still open, then answers that question with delete
- **THEN** `%APPDATA%\Navpaky` and `%LOCALAPPDATA%\Navpaky` are kept for the new installation and a message says why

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
When the all-users install was made with launch at sign-in on, every user's first sign-in after the install SHALL turn on that user's own launch at sign-in, once. A user, standard or not, SHALL be able to turn it off in Navpaky's settings or in Windows startup apps without an administrator, and an update SHALL NOT turn it on again. The user who ran the wizard SHALL get the choice made in the wizard. With launch at sign-in off in the wizard, an all-users install that isn't registered yet turns on no user's launch at sign-in. Installing over a registered one follows "Sign-in setup kept".

#### Scenario: Second user signs in
- **WHEN** the all-users install was made with launch at sign-in on, and a user who has never signed in since then signs in
- **THEN** Navpaky starts and shows its Welcome window

#### Scenario: Standard user turns it off
- **WHEN** a standard user turns off "Start Navpaky when I sign in to Windows"
- **THEN** no administrator prompt appears, and Navpaky does not start at that user's next sign-in, also after an update

#### Scenario: Off in the wizard
- **WHEN** the all-users install was made with launch at sign-in off and a second user signs in
- **THEN** Navpaky does not start

### Requirement: Updates of an all-users install
An all-users install SHALL be updated only through the install wizard. Navpaky SHALL check for a newer version, SHALL NOT download a package and SHALL NOT start the updater. When a newer version exists, the tray menu SHALL offer to get it. The menu item SHALL open the project's releases page, fixed in the app, in the browser. No administrator prompt SHALL appear, and Navpaky SHALL keep running.

#### Scenario: Newer version offered
- **WHEN** Navpaky is installed for all users and a newer version exists
- **THEN** the tray menu offers "Get the new version", and no package is downloaded

#### Scenario: Getting the new version
- **WHEN** the user chooses "Get the new version"
- **THEN** the releases page opens, no administrator prompt appears, and Navpaky keeps running the current version and still offers the new one

#### Scenario: Browser cannot be opened
- **WHEN** the user chooses "Get the new version" and the browser can't be opened
- **THEN** Navpaky keeps running and still offers the new version

#### Scenario: Pending update at start
- **WHEN** an update package is already on the PC, and an all-users Navpaky starts at sign-in
- **THEN** no UAC or credential prompt appears and Navpaky runs the current version

### Requirement: All-users update through the wizard
Installing a newer version for all users through the wizard SHALL first close Navpaky in every session (spec `install-wizard`). After it finishes, Installed apps SHALL list Navpaky once, with the installed version, and the approving administrator's profile SHALL hold no entry of its own. When registering the install fails, the wizard SHALL NOT report success.

#### Scenario: Entry after an update
- **WHEN** an administrator approves an all-users update in the wizard, and it finishes
- **THEN** Installed apps lists Navpaky once, with the new version

#### Scenario: Registration fails
- **WHEN** the setup finishes but registering the install fails
- **THEN** the wizard says that the files were installed but the install didn't finish, and offers Retry (spec `install-wizard`)

### Requirement: Sign-in setup kept
Installing over an all-users install that is already registered SHALL leave the sign-in setup for users who haven't signed in yet exactly as it is, on or off. The choice in the wizard SHALL apply only to the user who runs it. When an earlier attempt didn't finish registering the install, installing again SHALL set up sign-in for every user as a first install does.

#### Scenario: Update with sign-in off
- **WHEN** the all-users install was made with launch at sign-in off, and it is updated with the wizard's sign-in option on
- **THEN** a user who signs in for the first time gets no Navpaky sign-in entry
- **AND** the user who ran the wizard gets launch at sign-in

#### Scenario: Update with sign-in on
- **WHEN** the all-users install was made with launch at sign-in on, and it is updated with the wizard's sign-in option off
- **THEN** a user who signs in for the first time still gets launch at sign-in

#### Scenario: Per-user entry not removed
- **WHEN** registering a first all-users install fails because the approving administrator's own entry can't be removed, and the user installs again
- **THEN** sign-in is set up for every user as a first install does

#### Scenario: Retry after an unfinished first install
- **WHEN** a first all-users install left files but was not registered, and the user installs again with launch at sign-in on
- **THEN** a user who signs in for the first time gets launch at sign-in

### Requirement: Uninstall of an all-users install
The Installed apps entry of an all-users install SHALL start an uninstall that asks for an administrator's approval through a prompt that names Navpaky. The uninstall SHALL remove the app files, the Installed apps entry, the shared Start-menu shortcut and the sign-in setup for new users, and SHALL close Navpaky in every session first, after it saved that user's settings, word lists and statistics.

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
Only an administrator or Windows itself SHALL be able to ask the Navpaky of an all-users install to close. A standard user SHALL NOT be able to make, change, remove or block that request. A request SHALL end when the uninstall or install step that made it is done with it, and by itself after at most 15 s of the time the PC is awake. Ending one step's request SHALL NOT end another step's. A Navpaky that cannot read the request SHALL keep running.

#### Scenario: Standard user tries to make a request
- **WHEN** a standard user tries to create, change or delete the request
- **THEN** Windows refuses, and no Navpaky closes

#### Scenario: The requester crashes
- **WHEN** the process that made the request ends without ending the request
- **THEN** a Navpaky started more than 15 s later, not counting sleep, keeps running

#### Scenario: Two requests
- **WHEN** two steps have each made a request, also at the same moment, and either of them ends its own
- **THEN** the other request still counts

#### Scenario: Request that cannot be trusted
- **WHEN** the request is missing, malformed, expired or too far ahead, cannot be read, or could have been written by a standard user
- **THEN** Navpaky keeps running

### Requirement: Data after an all-users uninstall
The uninstall of an all-users install SHALL ask the data question for the account that approved it. Other users' data and sign-in entries SHALL stay. A sign-in entry left in another user's profile points to a removed program, and Windows skips it.

#### Scenario: Other users' data
- **WHEN** an administrator uninstalls an all-users install and chooses to delete data
- **THEN** only that administrator's data is deleted, and other users' data and sign-in entries stay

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
