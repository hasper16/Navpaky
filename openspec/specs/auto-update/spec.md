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
Navpaky SHALL read update feeds only over HTTPS from the project's GitHub Releases, fixed in the app. An install that updates in the app SHALL download packages and their release signatures only from there in the same way. It SHALL apply a package only if its checksum matches the feed and its release signature verifies against the Navpaky release key built into the app (see "Release signature"). When the app also pins an Authenticode publisher, every executable and library in the package SHALL in addition carry a valid Authenticode signature: Navpaky's own executable, the updater `Squirrel.exe` and every file whose name starts with `Navpaky` signed by the Navpaky publisher, any other file signed by the Navpaky publisher or by a third-party publisher on a list fixed in the app (the publishers of the .NET runtime and of the libraries Navpaky ships). While no publisher is pinned, the Authenticode check is skipped and the release signature alone decides. Otherwise the update MUST be discarded and an Incident recorded. An all-users install downloads and applies no package.

#### Scenario: Tampered package
- **WHEN** a downloaded package's checksum does not match the feed
- **THEN** the package is discarded and the current version keeps running

#### Scenario: Unsigned release accepted by its release signature
- **WHEN** no Authenticode publisher is pinned, a package's checksum matches the feed and its release signature verifies against the built-in key
- **THEN** the package is applied, although its files carry no Authenticode signature

#### Scenario: Missing release signature
- **WHEN** a package's checksum matches but the release has no signature for it, or the signature cannot be downloaded
- **THEN** the package is discarded, an Incident records the signature failure, and the current version keeps running

#### Scenario: Release signature by another key
- **WHEN** a package's checksum matches but its release signature does not verify against the built-in key, for example because the feed and package were replaced together and signed with another key
- **THEN** the package is discarded and an Incident records the signature failure

#### Scenario: Wrong signer
- **WHEN** an Authenticode publisher is pinned, a package's checksum and release signature are valid, but its executable is unsigned or signed by another publisher
- **THEN** the package is discarded and an Incident records the signature failure

#### Scenario: Runtime library signed by its own publisher
- **WHEN** an Authenticode publisher is pinned, a package's checksum and release signature are valid, Navpaky's files carry the Navpaky signature, a .NET runtime library in it carries Microsoft's valid signature, and every other executable and library in the package passes its signer check
- **THEN** the package is applied

#### Scenario: Navpaky file signed by a third party
- **WHEN** an Authenticode publisher is pinned, a package's checksum and release signature are valid, and `Squirrel.exe` or a file whose name starts with `Navpaky` carries a valid signature from a listed third-party publisher instead of the Navpaky publisher
- **THEN** the package is discarded and an Incident records the signature failure

#### Scenario: Library signed by an unlisted publisher
- **WHEN** an Authenticode publisher is pinned, a package's checksum and release signature are valid, and a library in it carries a valid signature from a publisher that is neither Navpaky nor listed
- **THEN** the package is discarded and an Incident records the signature failure

### Requirement: No downgrades
An install that updates in the app SHALL NOT apply a package whose version is lower than or equal to the running version. The version compared is the one the release signature covers, so a package SHALL be applied only under the version it was signed for. An all-users install SHALL NOT offer such a version.

#### Scenario: Older version in feed
- **WHEN** the feed lists a version lower than the running one as latest
- **THEN** Navpaky does not install it

#### Scenario: Old package relabelled as newer
- **WHEN** a tampered feed lists a genuine older package, with its genuine signature, under a version higher than the running one
- **THEN** the release signature does not verify for that version, the package is discarded and an Incident records the signature failure

#### Scenario: Same or older version for all users
- **WHEN** Navpaky is installed for all users and the feed lists the running version or a lower one as latest
- **THEN** Navpaky says it is up to date and offers no version

### Requirement: Update preserves user data
Applying an update in the app SHALL keep settings, word lists, statistics and launch-at-sign-in state, except a report consent from before a server existed (spec `telemetry`). Updating an all-users install through the wizard SHALL keep all of these for every other user. For the user who runs the wizard, they follow the wizard's choices.

#### Scenario: After update
- **WHEN** Navpaky restarts into a new version
- **THEN** Protected Words and all settings but such a report consent are unchanged

#### Scenario: Other users after an all-users update
- **WHEN** a user updates an all-users install through the wizard
- **THEN** every other user's settings, word lists, statistics and launch at sign-in are unchanged

### Requirement: Clean uninstall
Uninstalling SHALL remove the app files, the Start menu entry, the desktop shortcut Navpaky created and the sign-in entry. For an uninstall of the per-user install, "Uninstall beside an all-users install" applies instead when an all-users install is left or Navpaky can't tell, and "Data stays during the removal" when it was started from the offer. Otherwise, it SHALL ask once whether to delete Navpaky's data (settings, word lists, statistics, logs, in both data folders): both folders are kept if the user declines and deleted only on an explicit yes.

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
- no Installed apps entry for the all-users install in the profile of the administrator who approved the install;
- one Start-menu shortcut shared by every user, and none per user for the all-users install.

An account with a per-user install also lists that one in Installed apps. The approving administrator's own entry can be missing after a setup; "Put back a lost per-user entry" says when it can come back. If that administrator's Start menu has a shortcut to their own per-user install, the shared one can replace it.

Each user's settings and data SHALL stay in that user's own `%APPDATA%\Navpaky` and `%LOCALAPPDATA%\Navpaky`.

#### Scenario: Entries after an all-users install
- **WHEN** an administrator installs Navpaky for all users
- **THEN** Installed apps lists the all-users entry once, for every user, with the installed version; a user's own per-user entry, if any, is listed separately
- **AND** every user's Start menu shows one Navpaky shortcut that starts Navpaky

#### Scenario: Second user's data
- **WHEN** a second user signs in after an all-users install and changes a setting
- **THEN** the change is saved in that user's own `%APPDATA%\Navpaky` only

### Requirement: Sign-in launch for every user
When the all-users install was made with launch at sign-in on, every user's first sign-in after the install SHALL turn on that user's own launch at sign-in, once. The only exception is a user who turned it off in their own per-user install, if that install recorded the choice and the record is still there: for them it SHALL stay off. Uninstalling the per-user install SHALL clear that record, and one left when the sign-in setup already ran for this user, only when no all-users install is left (see "When an all-users install is left"). Otherwise, or if Navpaky can't tell, the record SHALL stay. A user, standard or not, SHALL be able to turn it off in Navpaky's settings or in Windows startup apps without an administrator, and an update SHALL NOT turn it on again. The user who ran the wizard SHALL get the choice made in the wizard. With launch at sign-in off in the wizard, an all-users install that isn't registered yet turns on no user's launch at sign-in. Installing over a registered one follows "Sign-in setup kept".

#### Scenario: Second user signs in
- **WHEN** the all-users install was made with launch at sign-in on, and a user who has never signed in since then signs in
- **THEN** Navpaky starts and shows its Welcome window

#### Scenario: Standard user turns it off
- **WHEN** a standard user turns off "Start Navpaky when I sign in to Windows"
- **THEN** no administrator prompt appears, and Navpaky does not start at that user's next sign-in, also after an update

#### Scenario: Off in the wizard
- **WHEN** the all-users install was made with launch at sign-in off and a second user signs in
- **THEN** Navpaky does not start

#### Scenario: Off in the user's own install
- **WHEN** a user turned launch at sign-in off in the wizard or in Navpaky, or in Windows before their per-user Navpaky last started, then someone installs Navpaky for all users with it on, and the user signs in
- **THEN** it stays off for that user

#### Scenario: Own install removed before the all-users install
- **WHEN** a user turned launch at sign-in off in their per-user install, uninstalled it with no all-users install left, and Navpaky is then installed for all users with it on
- **THEN** that user's first sign-in turns it on

#### Scenario: Own install removed beside a damaged all-users install
- **WHEN** a user turned launch at sign-in off in their per-user install, uninstalls it while the all-users one is registered but damaged or didn't finish registering, and it is repaired or installed over
- **THEN** it stays off at that user's later sign-ins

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
Installing a newer version for all users through the wizard SHALL first close Navpaky in every session (spec `install-wizard`). After it finishes, Installed apps SHALL list the all-users install once, with the installed version, and the approving administrator's profile SHALL hold no entry for it. A per-user install in an account is listed separately, but the approver's own can be missing until it can be put back (see "Put back a lost per-user entry"). When registering the install fails, the wizard SHALL NOT report success.

#### Scenario: Entry after an update
- **WHEN** an administrator approves an all-users update in the wizard, and it finishes
- **THEN** Installed apps lists the all-users entry once, with the new version; a user's own per-user entry, if any, is listed separately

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
The uninstall of an all-users install SHALL ask the data question for the account that approved it, unless that account has a usable per-user install or it can't be told (see "All-users uninstall beside a per-user install"). Other users' data and sign-in entries SHALL stay. A sign-in entry left in another user's profile points to a removed program, and Windows skips it.

#### Scenario: Other users' data
- **WHEN** an administrator uninstalls an all-users install and chooses to delete data
- **THEN** only that administrator's data is deleted, and other users' data and sign-in entries stay

#### Scenario: Approver keeps a per-user install
- **WHEN** the approving administrator has a usable per-user install
- **THEN** no data question appears, and their data stays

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

### Requirement: Detect two installs
Navpaky SHALL detect two installs when its own install, the current user's per-user install and the all-users install are all usable (see the next two requirements), and it runs from one of these two. It SHALL read only the current user's and the machine-wide Installed apps entries and the folders they name, never another user's profile. A Navpaky that runs elevated SHALL NOT offer or start a removal.

#### Scenario: Both usable
- **WHEN** Navpaky starts unelevated from either install, and both are usable
- **THEN** it detects two installs

#### Scenario: Development, portable or unregistered run
- **WHEN** Navpaky runs from a folder that is neither of the two registered installs
- **THEN** it offers nothing

#### Scenario: Elevated run
- **WHEN** Navpaky runs elevated
- **THEN** it offers nothing and starts no uninstall

### Requirement: Usable all-users install
The all-users install SHALL count as usable only when its machine-wide entry names `%ProgramFiles%\Navpaky` and that folder holds the launcher, the updater, the app and a readable Navpaky manifest.

#### Scenario: Not registered yet
- **WHEN** the files are in `%ProgramFiles%\Navpaky`, but the machine-wide entry is missing or doesn't name that folder
- **THEN** the all-users install doesn't count, and nothing is offered

#### Scenario: Damaged
- **WHEN** the machine-wide entry is there, but the launcher, the updater, the app or a readable manifest is missing
- **THEN** the all-users install doesn't count, and nothing is offered

### Requirement: Usable per-user install
The per-user install SHALL count as usable only when the current user's entry names its full path, and that folder holds the launcher, the updater, the app and a readable Navpaky manifest, and isn't portable. The folder SHALL be inside the current user's profile, and neither it nor any folder between it and the profile may be a link to another place. A folder outside the profile may be another user's install too.

#### Scenario: Custom folder in the profile
- **WHEN** the user's entry names a complete install in a custom folder inside their profile
- **THEN** it counts as usable

#### Scenario: Folder outside the profile
- **WHEN** the user's entry names an install on another drive, or one reached through a folder link
- **THEN** it doesn't count, and Navpaky offers nothing and removes nothing

#### Scenario: Only the updater is left
- **WHEN** the user's entry names `%LOCALAPPDATA%\navpaky-app`, and the folder holds only the updater and packages that the all-users install put there
- **THEN** it doesn't count as a per-user install

#### Scenario: Stale or damaged entry
- **WHEN** the user's entry is missing, isn't a full path, or names a folder that is gone or incomplete
- **THEN** the per-user install doesn't count, and nothing is offered

### Requirement: Versions that allow removal
Navpaky SHALL offer and start the removal only when the version in the all-users install's files is the same as or newer than the per-user install's. If either version can't be read, it SHALL offer nothing. This keeps an older version from taking over newer data through this flow. When the all-users install is older, Navpaky SHALL show the window in "Explain an older all-users install" instead of the offer.

#### Scenario: Same or newer
- **WHEN** both installs have version 0.2.0, or the per-user one has 0.2.0 and the all-users one 0.3.0
- **THEN** the removal can be offered

#### Scenario: Older all-users install
- **WHEN** the per-user install has version 0.3.0 and the all-users one 0.2.0
- **THEN** nothing is offered or removed until the all-users install has caught up, and the window that explains this can appear

#### Scenario: Version can't be read
- **WHEN** the version of either install can't be read
- **THEN** neither the offer nor the window appears

### Requirement: Offer to remove the per-user install
When it detects two installs and the versions allow removal, Navpaky SHALL offer to remove the per-user one or postpone, whichever install runs. The offer SHALL say what stays the same, that Navpaky will run from the all-users install, and that its updates need the install wizard and an administrator's approval. Nothing SHALL be removed unless the user chooses to remove it.

#### Scenario: Per-user install starts first
- **WHEN** Navpaky starts from the per-user install, and the conditions are met
- **THEN** it offers to remove that install

#### Scenario: All-users install starts first
- **WHEN** Navpaky starts from the all-users install, and the conditions are met
- **THEN** it makes the same offer

#### Scenario: One copy is already running
- **WHEN** a Navpaky is already running in this session, and the user starts the other install
- **THEN** the second one exits as today, and neither one makes an offer because of that start

### Requirement: When the offer appears
The offer SHALL appear 30 seconds after a start, also at sign-in (design decision). While the Welcome window is due or open, the offer SHALL wait and SHALL check its conditions again every 30 seconds (design decision), so that it appears in the same session after the Welcome window closes. It SHALL appear at most once per start. After "Not now", or after the window is closed, it SHALL stay away for 7 days (design decision), whichever install runs. It then appears at the next start that meets the conditions.

#### Scenario: Start at sign-in
- **WHEN** Navpaky starts at sign-in, the conditions are met and no Welcome window is due or open
- **THEN** the offer appears after 30 seconds

#### Scenario: Welcome window
- **WHEN** the Welcome window is due or open 30 seconds after the start, and the user closes it later
- **THEN** no offer appears while it is open, and the offer appears within 30 seconds after it closes, plus the time the check takes, without a restart

#### Scenario: Welcome window opens during the check
- **WHEN** the user opens the Welcome window from the tray while Navpaky checks for two installs
- **THEN** the offer waits until that window has closed, and the conditions are checked again before it appears

#### Scenario: Exit while waiting
- **WHEN** Navpaky exits while the offer waits for the Welcome window
- **THEN** no offer appears and no 7-day wait is set

#### Scenario: Not now
- **WHEN** the user chooses "Not now" or closes the window, and either install starts within 7 days
- **THEN** no offer appears, and both installs stay as they are

#### Scenario: Still two installs after 7 days
- **WHEN** Navpaky starts more than 7 days later, and the conditions are still met
- **THEN** the offer appears again

### Requirement: Offer stays out of the way
The offer and the messages about the removal's result SHALL NOT take focus or stay on top of other windows. The offer SHALL have a taskbar button and SHALL NOT block Navpaky's other windows or stop Corrections.

#### Scenario: Typing when the window appears
- **WHEN** the offer or a result message appears while the user types in another app
- **THEN** every Keystroke still goes to that app, and a Correction there still happens

#### Scenario: Other Navpaky windows
- **WHEN** the offer is open and the user opens Settings
- **THEN** Settings works, and the offer stays open

### Requirement: The all-users install takes over first
Only a running all-users Navpaky SHALL start the removal. If the user agrees in the per-user Navpaky, it SHALL check the conditions again, start the all-users one, save its data and exit. The all-users one SHALL wait for it to exit and start normally before it removes anything. If the user agrees in the all-users Navpaky, it keeps running. Neither SHALL use elevation.

#### Scenario: Agreed in the per-user install
- **WHEN** the user agrees in the per-user Navpaky
- **THEN** it saves its data and exits, and the all-users Navpaky is running before the removal starts
- **AND** no administrator prompt appears

#### Scenario: Agreed in the all-users install
- **WHEN** the user agrees in the all-users Navpaky
- **THEN** it keeps running and starts the removal itself, without an administrator prompt

#### Scenario: All-users install doesn't start
- **WHEN** Windows can't start the all-users Navpaky, for example because a policy blocks it
- **THEN** the per-user Navpaky keeps running, nothing is removed, and a message says so

#### Scenario: All-users Navpaky stops during startup
- **WHEN** the all-users Navpaky ends before it has started normally
- **THEN** the per-user install is unchanged and can be started again

### Requirement: Checks before removal
Right before it starts the per-user uninstall, the all-users Navpaky SHALL check every condition again and wait up to 10 seconds (design decision) for any Navpaky still running from the per-user install to exit. If a condition fails, one is still running, or a check fails, it SHALL change nothing and say so. It SHALL NOT stop a Navpaky itself.

#### Scenario: The all-users install is gone or older
- **WHEN** the all-users install is no longer usable, or is older, after the user agrees and before the uninstall starts
- **THEN** no uninstall starts, and a message says that the installed copies may have changed and nothing was removed

#### Scenario: A per-user Navpaky keeps running
- **WHEN** a Navpaky of the per-user install is still running after 10 seconds, also in another session of this user
- **THEN** no uninstall starts, and a message says that it is still running and nothing was removed

### Requirement: Removal of the per-user install
After the checks, the all-users Navpaky SHALL pass on launch at sign-in and the desktop shortcut. If that succeeds, it SHALL start the per-user install's own updater unelevated to uninstall it, with no windows from the updater. It SHALL use a fixed command, never a command read from the registry. It SHALL only report success once the user's entry no longer names that folder and the app and the launcher are gone, whatever the updater's exit code.

#### Scenario: Removed
- **WHEN** the uninstall ends, the user's entry no longer names that folder, and the app and launcher are gone
- **THEN** Navpaky says that the copy was removed, and the all-users Navpaky keeps running

#### Scenario: Updater left behind
- **WHEN** the same is true, but the folder still holds an updater or packages
- **THEN** the removal counts as complete

#### Scenario: Success code but files are left
- **WHEN** the updater exits with 0, but the app or the launcher is still there
- **THEN** Navpaky doesn't say that the copy was removed

### Requirement: Exit during a removal
If the all-users Navpaky has begun to exit when it is about to start the per-user updater, it SHALL NOT start it and SHALL show no result. It SHALL NOT undo choices that were already passed on.

#### Scenario: Exit before the updater starts
- **WHEN** the all-users Navpaky begins to exit after it passed on the choices, and before its last check before starting the updater
- **THEN** the updater doesn't start, the per-user install stays, and no result is shown
- **AND** launch at sign-in and the desktop shortcut stay passed on

#### Scenario: Later start
- **WHEN** Navpaky starts again after such an exit, and the conditions for the offer are met
- **THEN** it can offer the removal again

### Requirement: Failed or unconfirmed removal
After an error, Navpaky SHALL only say that the per-user install is still installed when it is still usable and no uninstall may be running. After 2 minutes (design decision), or when the result is neither complete nor unchanged, it SHALL say that the removal can't be confirmed. It SHALL NOT stop the updater. The all-users Navpaky SHALL keep running. The 7 days don't apply: the next start that still meets the conditions offers it again.

#### Scenario: Updater missing or blocked
- **WHEN** the updater is missing after the checks, or Windows can't start it
- **THEN** a message says that the copy couldn't be removed, and the all-users Navpaky keeps running

#### Scenario: Uninstall fails and changes nothing
- **WHEN** the updater exits and the per-user install is still usable
- **THEN** a message says that the copy is still installed, and the next start that meets the conditions offers it again

#### Scenario: Partial removal or no result in time
- **WHEN** only some of the copy is gone, or the updater is still running after 2 minutes
- **THEN** a message says that the removal can't be confirmed and files may be left, and Navpaky doesn't stop the updater

#### Scenario: Interrupted
- **WHEN** Navpaky or Windows stops during the removal, and Navpaky starts later
- **THEN** it checks both installs again, and offers the removal only if the conditions are still met

### Requirement: Data stays during the removal
Removing the per-user install from the offer SHALL NOT ask the data question or delete this user's settings, word lists, statistics or logs. This also holds when the removal fails or is interrupted, or the all-users install disappears while the uninstall runs.

#### Scenario: Removal or failure
- **WHEN** the removal succeeds or fails at any step
- **THEN** no data question appears, and all data in both data folders is kept

#### Scenario: All-users install removed meanwhile
- **WHEN** the all-users install is removed while the per-user uninstall runs
- **THEN** the per-user uninstall still asks no data question and deletes no data

### Requirement: When an all-users install is left
For a per-user uninstall, an all-users install SHALL count as left when its machine-wide entry names `%ProgramFiles%\Navpaky` or names no folder yet, or its sign-in setup for every user is still registered on the PC. This holds even if files are missing. If either check fails with an error and neither shows an install, Navpaky can't tell.

#### Scenario: Damaged but registered
- **WHEN** the machine-wide entry names `%ProgramFiles%\Navpaky`, but files there are missing
- **THEN** the all-users install counts as left, but isn't usable for the offer

#### Scenario: Only the sign-in setup
- **WHEN** an all-users install didn't finish registering, and only its sign-in setup is still registered
- **THEN** it counts as left

#### Scenario: Entry without a folder
- **WHEN** an all-users install stopped registering after its machine-wide entry was created but before the entry named its folder, and its sign-in setup isn't registered
- **THEN** it counts as left

#### Scenario: Nothing registered
- **WHEN** both checks work and neither finds a registration, even if files are left in `%ProgramFiles%\Navpaky`
- **THEN** no all-users install counts as left

### Requirement: Uninstall beside an all-users install
Uninstalling the per-user install in any way while an all-users install is left SHALL NOT delete the user's data or ask the data question. It SHALL pass on launch at sign-in, and a desktop shortcut if the all-users launcher exists. It SHALL leave the all-users install and its shared Start-menu shortcut alone. If Navpaky can't tell, it SHALL keep the data, the sign-in entry and its record, and ask nothing. If none is left, "Clean uninstall" applies.

#### Scenario: Uninstall from Installed apps
- **WHEN** the user uninstalls the per-user install from Installed apps while the all-users one stays usable
- **THEN** no data question appears, and settings, word lists, statistics and logs are kept
- **AND** launch at sign-in stays on or off, as it was

#### Scenario: Damaged all-users install repaired later
- **WHEN** the user uninstalls the per-user install while the all-users one is registered but damaged, and the all-users one is repaired later
- **THEN** no data question appears, and the data and the sign-in choice are still there after the repair

#### Scenario: All-users launcher missing
- **WHEN** the user uninstalls the per-user install while the all-users one is left but its launcher is missing
- **THEN** no desktop shortcut to the missing launcher is created

#### Scenario: No all-users install left
- **WHEN** the user uninstalls the per-user install from Installed apps, and no all-users install is left
- **THEN** the sign-in entry is removed, and the data question appears as before

#### Scenario: The check fails
- **WHEN** the per-user install is uninstalled, and Navpaky can't tell whether an all-users install is left
- **THEN** no data question appears, and the data, the sign-in entry and the record of the sign-in choice are unchanged

### Requirement: Launch at sign-in passes on
Passing on launch at sign-in SHALL only change which program the user's sign-in entry starts. A missing entry SHALL stay missing, and one turned off in Windows SHALL stay off. Passing it on SHALL also keep the all-users setup from changing this choice at a later sign-in. If the entry changed outside Navpaky and the earlier choice isn't known, what Windows shows now SHALL stay.

#### Scenario: On
- **WHEN** launch at sign-in starts the per-user install, and the choice is passed on
- **THEN** the next sign-in starts the all-users install

#### Scenario: Turned off in Navpaky
- **WHEN** the user has no sign-in entry, and the choice is passed on
- **THEN** there is still no entry, also after the next sign-in

#### Scenario: Turned off in Windows startup apps
- **WHEN** the entry is turned off in Task Manager, and the choice is passed on
- **THEN** the entry names the all-users install and is still turned off

#### Scenario: The all-users setup ran first
- **WHEN** the all-users setup has already pointed the entry at the all-users install, and the choice is passed on
- **THEN** the entry stays on or turned off in Windows, as it was before passing on

#### Scenario: Earlier choice not known
- **WHEN** another program deleted the entry, the per-user Navpaky hasn't started since, and the all-users setup turned sign-in on
- **THEN** it stays on, and the user can turn it off in Navpaky or Windows

### Requirement: Shortcuts pass on
When the user's desktop Navpaky shortcut starts the per-user install, passing it on SHALL make it start the all-users install. No new desktop shortcut SHALL be created, and one that starts something else SHALL stay unchanged. Removing the per-user install also removes its Start-menu shortcut and its pins.

#### Scenario: Desktop shortcut
- **WHEN** the desktop shortcut starts the per-user install, and that install is removed
- **THEN** the desktop shortcut starts the all-users install

#### Scenario: No desktop shortcut
- **WHEN** the user has no Navpaky desktop shortcut, and the per-user install is removed
- **THEN** there is still none

#### Scenario: Start menu
- **WHEN** the per-user install is removed
- **THEN** its own Start-menu shortcut is gone, and the shared one still starts the all-users install

### Requirement: Privacy of the removal
The offer, its messages and its logs SHALL NOT contain user names, paths, Words or window titles. Logs SHALL carry only counts, types and codes. This limits only what Navpaky writes, not Velopack's own log on this PC.

#### Scenario: Removal fails
- **WHEN** a step fails with an error whose text contains a path in the user's profile
- **THEN** the message and Navpaky's log don't contain that path or the user's name

### Requirement: Save the per-user Installed apps entry
At each start, an unelevated Navpaky running from the registered, usable per-user install SHALL save that install's Installed apps entry for the current user, with every value and its type. It SHALL save only an entry that names its own folder and has the expected uninstall commands and icon. An interrupted or failed save SHALL keep the last complete copy. A save SHALL NOT use elevation.

#### Scenario: First start
- **WHEN** the usable per-user Navpaky starts unelevated, and its entry names its own folder
- **THEN** a copy of the whole entry is saved for that user

#### Scenario: Save fails or is interrupted
- **WHEN** a complete copy exists and a later save fails or stops partway
- **THEN** the last complete copy can still be used

#### Scenario: Mixed or changed entry
- **WHEN** the entry names this folder, but its uninstall commands or icon are for another folder or aren't the expected ones
- **THEN** nothing is saved, and the last complete copy stays

#### Scenario: Two sessions
- **WHEN** Navpaky saves the entry in two sessions of one user at the same time
- **THEN** the saved copy is one complete copy, never a mix of both

### Requirement: Put back a lost per-user entry
Before it looks for two installs, an unelevated Navpaky started from a usable per-user install or the all-users folder SHALL try to put back a lost entry. It SHALL do so only if the current entry is missing, incomplete or names the all-users folder, and the saved copy is valid and names a full path to an install that passes the other checks in "Usable per-user install". It SHALL check both again right before writing. It SHALL NOT use elevation.

#### Scenario: After an all-users setup
- **WHEN** an all-users install or update removed the approver's entry, their per-user install is still usable and was saved, and they start either Navpaky unelevated after the setup
- **THEN** the per-user install is listed again, and Navpaky can detect both installs

#### Scenario: After a failed setup
- **WHEN** a failed all-users setup left the entry missing or naming the all-users folder, and the other conditions are met
- **THEN** the next unelevated start puts it back, even if the all-users install isn't registered

#### Scenario: Newer entry
- **WHEN** the entry names any other folder and nothing in it names the all-users folder, including when it changes to this right before the write
- **THEN** it isn't changed

#### Scenario: Mixed entry
- **WHEN** the entry's folder, uninstall commands or icon name the all-users folder, and the saved per-user copy passes the checks
- **THEN** the saved entry is put back

#### Scenario: Start during a setup
- **WHEN** Navpaky puts the entry back during an all-users setup, and the setup removes it again
- **THEN** the saved copy stays, and an unelevated start after the setup can put the entry back

#### Scenario: Never saved
- **WHEN** this version of Navpaky never saved the entry before it was lost
- **THEN** nothing is put back, and no removal is offered unless a new valid entry is written

#### Scenario: Elevated or unchecked install
- **WHEN** Navpaky runs elevated, or the saved install is outside the profile or fails another check
- **THEN** nothing is put back

### Requirement: Putting an entry back can be repeated
A failed or interrupted put-back SHALL leave an entry that the next start still treats as lost, and SHALL keep the saved copy. Navpaky SHALL never run a command from that copy. If the saved install has gone by the time the entry is back, Navpaky SHALL remove the entry if it's unchanged and can be removed. After a successful uninstall, no later start SHALL put the uninstalled install's entry back.

#### Scenario: Write stops partway
- **WHEN** putting the entry back stops or fails before it's complete, and nothing else changes it
- **THEN** the next start under the same conditions tries again and can complete it

#### Scenario: Uninstall finishes during the write
- **WHEN** the per-user uninstall finishes while the entry is being put back
- **THEN** Navpaky removes the entry if it is still exactly what it wrote and can be removed

#### Scenario: Successful uninstall
- **WHEN** the per-user install was uninstalled successfully, also from the offer, and its saved copy couldn't be deleted
- **THEN** no later start puts the entry back

#### Scenario: Reinstall
- **WHEN** Navpaky is installed again just for this user, in the same folder or another one
- **THEN** its new entry isn't replaced, and its first unelevated start that passes the save checks replaces the saved copy

### Requirement: Delete the saved entry on uninstall
When the per-user install is uninstalled unelevated, its uninstall SHALL try to delete a saved copy that names its own folder, and no other copy. If that fails, or it runs elevated, the uninstall SHALL go on.

#### Scenario: Own copy
- **WHEN** the saved copy names the folder being uninstalled
- **THEN** the unelevated uninstall deletes it

#### Scenario: Another folder
- **WHEN** the saved copy names a different folder
- **THEN** the uninstall leaves it alone

#### Scenario: Delete fails
- **WHEN** the copy can't be deleted
- **THEN** the rest of the uninstall goes on

### Requirement: Fixed details in the all-users entry
The all-users Installed apps entry SHALL show Navpaky's own name, publisher and icon. The icon SHALL come from `%ProgramFiles%\Navpaky`. These details SHALL NOT be taken from any user's entry, whatever changes during the setup.

#### Scenario: Entry put back during a setup
- **WHEN** the approver's per-user entry has another name, publisher or icon when the all-users install is registered
- **THEN** the all-users entry shows `Navpaky`, the project's publisher and an icon from `%ProgramFiles%\Navpaky`

#### Scenario: Update
- **WHEN** an all-users install with other details is updated
- **THEN** its entry shows the same fixed details

### Requirement: Remove an orphan per-user entry
At each start, before it puts back a lost entry, an unelevated Navpaky started from the all-users folder or a usable per-user install SHALL remove the current user's per-user Installed apps entry when it has the expected uninstall commands and icon and its folder is gone. It SHALL check again right before removing and remove the entry only if it is unchanged. It SHALL also delete a saved copy whose folder is gone. It SHALL NOT delete files or use elevation.

#### Scenario: Power loss during the removal
- **WHEN** a removal of the per-user install stopped after its files were deleted, leaving the entry, the saved copy and only the updater in its folder, and the all-users Navpaky starts unelevated
- **THEN** the per-user row is no longer listed in Installed apps, and the saved copy is gone

#### Scenario: Working install
- **WHEN** the entry names a folder that holds the launcher or the app folder
- **THEN** neither the entry nor the saved copy is removed

#### Scenario: Folder outside the profile or behind a link
- **WHEN** the entry names a missing folder on another drive, or a folder reached through a link or junction
- **THEN** the entry stays

#### Scenario: Entry changes before the removal
- **WHEN** the entry changes between the check and the removal
- **THEN** it isn't removed

#### Scenario: Mixed or incomplete entry
- **WHEN** the entry has no install folder, or its commands or icon don't match its folder
- **THEN** this step leaves it, and the rules for putting back a lost entry apply

#### Scenario: Elevated start
- **WHEN** Navpaky runs elevated
- **THEN** nothing is removed

### Requirement: When a per-user folder is gone
A per-user folder SHALL count as gone only when it is inside the user profile, is not reached through a link, and holds neither the Navpaky launcher nor the app folder. The updater and its packages folder alone SHALL NOT keep it. Any error while checking SHALL count as not gone. (Design decision: these rules are ours, not observed in the original.)

#### Scenario: Only the updater is left
- **WHEN** the folder holds only the updater and its packages folder
- **THEN** it counts as gone

#### Scenario: Update in progress
- **WHEN** the app folder is briefly missing during an update, but the launcher is there
- **THEN** the folder doesn't count as gone

#### Scenario: Check fails
- **WHEN** reading the folder or its parents fails
- **THEN** the folder doesn't count as gone

### Requirement: All-users uninstall beside a per-user install
When the all-users uninstall runs in an account that has a usable per-user install, found from its Installed apps entry or else from its saved copy, it SHALL pass that account's launch at sign-in and desktop shortcut on to the per-user install, keeping the user's choice, and SHALL NOT ask the data question. Only when the entry and the copy each name nothing or a gone folder SHALL it clean up and ask as before. Otherwise, or on an error, it SHALL change nothing of these and SHALL NOT ask.

#### Scenario: Same account has both installs
- **WHEN** an administrator who also has a usable per-user install uninstalls the all-users install and approves the prompt
- **THEN** their launch at sign-in starts the per-user install if it was on, stays off if it was off or turned off in Task Manager, their desktop shortcut starts the per-user install, and no data question appears

#### Scenario: Per-user entry lost after an all-users setup
- **WHEN** the approver's per-user entry is missing but its saved copy names a usable per-user install
- **THEN** the uninstall treats that install as found

#### Scenario: No per-user install
- **WHEN** the account has no usable per-user install
- **THEN** the sign-in entry and desktop shortcut are removed and the data question appears, as before

#### Scenario: Check fails
- **WHEN** looking for the per-user install fails with an error
- **THEN** the sign-in entry, the shortcut and the data stay, and no data question appears

#### Scenario: Damaged per-user install
- **WHEN** the entry or the saved copy names a per-user folder that is neither usable nor gone, such as one whose manifest can't be read, or the saved copy is there but damaged
- **THEN** the sign-in entry, the shortcut and the data stay, and no data question appears

### Requirement: Repair launch at sign-in after the all-users install is gone
At each start, an unelevated Navpaky running from a usable per-user install SHALL point the current user's launch at sign-in to its own launcher when the entry names a program of the all-users install (its launcher, or its app as Navpaky's settings write it) and that program no longer exists. It SHALL NOT create a missing entry, SHALL NOT change a choice made in Task Manager, and SHALL NOT change an entry while the program it names exists.

#### Scenario: Another administrator approved the uninstall
- **WHEN** the all-users install was uninstalled with another administrator's approval, this user's sign-in entry names the removed all-users launcher, and this user starts the per-user Navpaky
- **THEN** at the next sign-in the per-user Navpaky starts

#### Scenario: Turned on in Navpaky's settings
- **WHEN** this user turned launch at sign-in on in the all-users Navpaky's settings, so the entry names the all-users app, the all-users install was uninstalled with another administrator's approval, and this user starts the per-user Navpaky
- **THEN** the entry names the per-user launcher and at the next sign-in the per-user Navpaky starts

#### Scenario: Off in Task Manager
- **WHEN** the entry names the removed all-users launcher and is turned off in Task Manager
- **THEN** it names the per-user launcher afterwards and stays off

#### Scenario: No entry
- **WHEN** there is no sign-in entry
- **THEN** none is created

#### Scenario: All-users install still there
- **WHEN** the entry names the all-users launcher and that launcher exists
- **THEN** the entry isn't changed

### Requirement: Explain an older all-users install
When Navpaky detects two installs under the same conditions as for the offer, but the all-users install is older, it SHALL show a window instead of the offer, at the same time and with the same 7-day wait as the offer (see "When the offer appears"), and it SHALL stay out of the way as the offer does (see "Offer stays out of the way"). Nothing SHALL be removed from this window.

#### Scenario: Per-user copy newer
- **WHEN** Navpaky starts from the per-user install of 0.3.0 beside an all-users install of 0.2.0, the other conditions for the offer are met and no wait is set
- **THEN** after 30 seconds the window appears without taking focus, and no removal is offered

### Requirement: Text of the older-install window
The window for an older all-users install SHALL say that the copy for all users is older, so removal can't be offered yet; that updating it needs the new version, the install wizard with "For all users", "Use previous settings" if the wizard offers it, and an administrator's approval; and that after the update and the next start Navpaky can offer to remove the user's copy.

#### Scenario: What the window says
- **WHEN** the window for an older all-users install appears
- **THEN** it names "For all users", "Use previous settings" and the administrator's approval, and says that the removal can be offered after the update and the next start

### Requirement: Buttons of the older-install window
The window for an older all-users install SHALL have "Get the new version" and "Not now". "Get the new version" SHALL open the fixed releases page and SHALL start no update and set no wait. "Not now", or closing the window, SHALL set the same 7-day wait as the offer.

#### Scenario: Get the new version
- **WHEN** the user presses "Get the new version"
- **THEN** the releases page opens in the browser, and no wait is set

#### Scenario: Page can't be opened
- **WHEN** the user presses "Get the new version" and the page can't be opened
- **THEN** the window stays open

#### Scenario: Not now
- **WHEN** the user chooses "Not now" or closes the window, and either install starts within 7 days
- **THEN** neither the window nor the offer appears

#### Scenario: After the update
- **WHEN** the all-users install has been updated to the per-user version or a newer one, and Navpaky starts with no wait set, no Welcome window due or open, and the other conditions for the offer met
- **THEN** the removal offer appears instead of the window

### Requirement: Releases carry only listed signers
A tag release made with an Authenticode certificate SHALL fail before it publishes anything when an executable or library in its update package is unsigned, or signed by a publisher that is neither the Navpaky publisher nor on the app's third-party list. A dependency signed by a new publisher therefore fails the release, not the users' updates. A tag release without a certificate skips this check.

#### Scenario: New dependency with its own publisher
- **WHEN** a version tag is pushed with a certificate configured and the package holds a library signed by a publisher missing from the list
- **THEN** the release workflow fails and no release is created

#### Scenario: Release without a certificate
- **WHEN** a version tag is pushed and no certificate is configured
- **THEN** the signer check is skipped and the release continues to the release-signature check

### Requirement: Portable release asset
Each release SHALL include `Navpaky-Portable.zip`, Velopack's portable package built from the self-contained folder layout. On a tag release made with an Authenticode certificate, its launcher `Navpaky.exe`, updater `Update.exe`, and `Navpaky*` binaries SHALL carry valid Authenticode signatures from the Navpaky publisher, and every other executable and library in it SHALL pass the same signer rules as the update package. Without a certificate, the zip ships unsigned and its SHA-256 hash is published in the release notes.

#### Scenario: Release includes portable zip
- **WHEN** a version tag is released
- **THEN** the GitHub release includes `Navpaky-Portable.zip` next to `NavpakySetup.exe` and `NavpakySetup.zip`
- **AND** `Navpaky-Portable.zip` contains `.portable`, `Navpaky.exe`, `Update.exe`, and the `current` folder

#### Scenario: Unsigned or unlisted file in portable zip
- **WHEN** a tag build with a certificate configured produces a `Navpaky-Portable.zip` whose `Navpaky.exe`, `Update.exe`, or `current` binary is unsigned or signed by an unlisted publisher
- **THEN** the release workflow fails before publishing

### Requirement: Portable updates in place
When running as a portable build and the portable folder is writable, Navpaky SHALL check the release feed, enforce the same checksum, version, release-signature and Authenticode rules as an installed build, and apply verified updates in place while keeping portable data and the remembered location choice.

#### Scenario: Writable portable update applied
- **WHEN** a writable portable Navpaky downloads a verified newer package and the user chooses "Restart to update"
- **THEN** the portable folder updates to the new version in place
- **AND** portable data and the remembered data-location choice stay intact

#### Scenario: Wrong signer in portable update
- **WHEN** a writable portable Navpaky downloads a package whose release signature or, with a pinned publisher, Authenticode signature fails its check
- **THEN** the package is discarded, an Incident records the signature failure, and the current version keeps running

### Requirement: Updates disabled on read-only portable folder
When running as a portable build and the portable folder is not writable, automatic and manual update checks and update application SHALL be disabled, and Settings SHALL explain why (owner decision).

#### Scenario: Read-only portable folder
- **WHEN** a portable build starts from a folder the user cannot write to
- **THEN** no update check runs automatically, the tray update item is disabled, and Settings shows why updates are disabled

### Requirement: Release signature
Each tag release SHALL publish, beside its full update package, a release signature file made with the Navpaky release key. Each line of the file SHALL be a signature that covers the package's SHA-256 hash, package id and version. The release key SHALL be ECDSA on NIST P-384; A Release build of Navpaky v0.2.3 and later SHALL accept a signature only from the P-384 release key built into the app; a Debug build MAY instead take a P-384 test key from a `--update-key` file for the local-feed checks (`docs/release.md`). Either build SHALL refuse a key on any other curve. From v1.0.0 the file SHALL carry only the P-384 signature; the legacy P-256 line that v0.2.3–v0.2.x carried for copies v0.1.0–v0.2.2 is dropped (owner decision, 2026-12-21). The private key SHALL exist only as a secret of the release environment, never in the repository, logs or artifacts. The P-384 public key SHALL be committed in the repository and built into the app; until it is committed, Navpaky applies no update.

#### Scenario: Signature published with the package
- **WHEN** version `0.2.0` is released
- **THEN** the release lists `navpaky-app-0.2.0-full.nupkg.sig` next to `navpaky-app-0.2.0-full.nupkg`

#### Scenario: Only the P-384 line from v1.0.0
- **WHEN** version `1.0.0` is released
- **THEN** `navpaky-app-1.0.0-full.nupkg.sig` holds exactly one line, the P-384 signature

#### Scenario: No public key built in
- **WHEN** a build without a committed release public key downloads a package
- **THEN** the package is discarded and an Incident records the signature failure

#### Scenario: Older copy updates through the legacy line
- **WHEN** Navpaky v0.2.2, which trusts only the P-256 key, downloads v0.2.3, whose signature file carries the legacy P-256 line and the P-384 line
- **THEN** the legacy line verifies and the update is applied

#### Scenario: Older copy refuses v1.0.0
- **WHEN** Navpaky v0.2.2 downloads v1.0.0, whose signature file carries only the P-384 line
- **THEN** the package is discarded, and the copy updates only after a reinstall

#### Scenario: P-256-only signature refused
- **WHEN** Navpaky v0.2.3 or later downloads a package whose signature file carries only a P-256 signature
- **THEN** the package is discarded and an Incident records the signature failure

#### Scenario: P-256 key refused
- **WHEN** a build or a `--update-key` file offers a P-256 public key as the release key
- **THEN** Navpaky treats it as no release key and applies no update

### Requirement: Release key checked before publishing
A tag release SHALL fail before it publishes anything when the P-384 release key secret is missing or holds a key on another curve, when no P-384 public key is committed, or when the signature does not verify against the committed P-384 public key. A dry run SHALL sign with a throwaway key it creates and discards, so the signing path runs without the secret.

#### Scenario: Secret missing
- **WHEN** a version tag is pushed and the release environment lacks the P-384 release key secret
- **THEN** the release workflow fails and no release is created

#### Scenario: Secret and committed key differ
- **WHEN** a version tag is pushed and the secret's key does not match the committed public key
- **THEN** the release workflow fails and no release is created

### Requirement: Release published complete
A tag release SHALL stay unpublished (a draft) until every asset, the release signature and the release notes are uploaded. Installed copies SHALL therefore never see a release without its signature.

#### Scenario: Upload fails midway
- **WHEN** uploading the signature or a wizard fails
- **THEN** the release stays a draft, the feed installed copies read is unchanged, and the workflow fails

### Requirement: Checksums and SmartScreen note in release notes
The release notes SHALL list the SHA-256 hash of every downloadable asset of the release. While the downloads carry no Authenticode signature, the notes SHALL also explain that Windows SmartScreen may warn about an unrecognized app, that "More info" then "Run anyway" starts it, and how to compare a download's hash with the listed one.

#### Scenario: Hashes listed
- **WHEN** a version tag is released
- **THEN** the release notes list a SHA-256 hash for `NavpakySetup.exe`, `NavpakySetup.zip`, `Navpaky-Portable.zip`, the full package and its signature, and each hash matches the uploaded file

#### Scenario: Unsigned release explains SmartScreen
- **WHEN** a version tag is released without a certificate
- **THEN** the release notes explain the "More info → Run anyway" step and how to check a hash with `Get-FileHash`

### Requirement: Release downloads
A tag release SHALL offer as downloads only the install wizard (`NavpakySetup.exe`, `NavpakySetup.zip`) and `Navpaky-Portable.zip`, beside the files automatic updates read (`releases.win.json`, the full package and its signature). It SHALL NOT upload Velopack's standalone `navpaky-app-win-Setup.exe`, which installs without the wizard's checks (owner decision). The wizard SHALL still carry that release's Velopack setup as its payload.

#### Scenario: Release assets
- **WHEN** a version tag is released
- **THEN** the release has no `navpaky-app-win-Setup.exe` asset
- **AND** `releases.win.json` and the full package with its signature are assets, so installed copies still update

### Requirement: Store badge in release notes
The release notes of every tag release SHALL begin with Microsoft's official "Get it from Microsoft" badge image, with the alt text `Get it from Microsoft`, linked to the Navpaky Store listing `https://apps.microsoft.com/detail/9PNPWHJKJ4CT`, above the downloads list. The badge SHALL NOT change the rest of the notes (owner request, 2026-12-21).

#### Scenario: Badge on top of the notes
- **WHEN** a version tag is released
- **THEN** the first lines of the release notes show the badge linked to `https://apps.microsoft.com/detail/9PNPWHJKJ4CT`
- **AND** the downloads list, the SmartScreen note and the SHA-256 table follow as before
