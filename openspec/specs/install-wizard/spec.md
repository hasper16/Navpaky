# install-wizard Specification

## Purpose
Defines Navpaky's own install wizard, `NavpakySetup.exe`: how a Windows user installs Navpaky for their account without administrator rights, chooses the language, folder and options, keeps or starts fresh from data an earlier install left, and how the wizard reports success and failure.

## Requirements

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

### Requirement: Wizard language
The Language page SHALL offer "Same as Windows" and every interface language (spec localization), each by its own name. The choice SHALL switch the wizard's texts at once, without restarting it, and SHALL become the app's interface language, except in the update mode of "Update the all-users install beside your own", where it affects only the wizard. "Same as Windows" SHALL be selected by default. When the wizard finds kept settings, their interface language SHALL be selected instead, so "Use previous settings" with every other default keeps it.

#### Scenario: Switch to English
- **WHEN** the wizard starts on a Ukrainian Windows and the user picks English on the first page
- **THEN** every text of the wizard is in English from then on
- **AND** after the install Navpaky's interface language is English, except in the update mode of "Update the all-users install beside your own", which leaves it as it was

#### Scenario: Keep the default
- **WHEN** the user leaves "Same as Windows" selected
- **THEN** Navpaky's interface language setting after the install is "Same as Windows"

#### Scenario: Language from kept settings
- **WHEN** kept settings from an earlier install chose English and the user runs the wizard on a Ukrainian Windows
- **THEN** English is selected on the Language page, and after the install Navpaky's interface language is English unless the user picked another

#### Scenario: Install in Polish
- **WHEN** the user picks Polski on the first page
- **THEN** every text of the wizard, its errors included, is in Polish from then on
- **AND** after the install Navpaky's interface language is Polish, except in the update mode of "Update the all-users install beside your own", which leaves it as it was

### Requirement: Licence acceptance
The Licence page SHALL show the licence text in a scrollable box and an "I accept the licence" check box, off by default. Next SHALL be disabled until the box is checked.

#### Scenario: Not accepted
- **WHEN** the user has not checked "I accept the licence"
- **THEN** Next on the Licence page is disabled

### Requirement: Install folder for the current user
The Folder page SHALL propose a folder and let the user pick another one through a folder picker. It proposes the folder kept settings remember from an earlier, since uninstalled install, and otherwise `%LOCALAPPDATA%\Programs\Navpaky` (design decision). The page SHALL say that Navpaky installs for the current account only, needs no administrator rights and updates quietly, and SHALL show the space needed and the space free on the chosen drive.

#### Scenario: Default folder
- **WHEN** a user with no earlier install reaches the Folder page
- **THEN** the proposed folder is `%LOCALAPPDATA%\Programs\Navpaky`

#### Scenario: Remembered folder after uninstall
- **WHEN** an earlier install in `D:\Apps\Navpaky` was uninstalled with its data kept, and the user runs the wizard
- **THEN** the proposed folder is `D:\Apps\Navpaky` and the user can pick another one

The space needed SHALL be what Velopack's setup itself requires: the package's compressed size plus its extracted size plus 50 MB, read from the package inside the embedded setup (about 298 MB for a build whose package is 74 MB). A smaller figure lets the page accept a drive the setup then refuses (observed in the 2026-11-25 VM run).

#### Scenario: Not enough space
- **WHEN** the chosen drive has less free space than the install needs
- **THEN** Next is disabled and the page says how much space is needed

#### Scenario: Space the setup checks
- **WHEN** the chosen drive has more free space than the package's compressed size but less than the setup's requirement
- **THEN** Next is disabled, and the space shown as needed is the setup's requirement

### Requirement: Install into a Navpaky folder
When Navpaky is not installed for the user, the wizard SHALL install only into a folder named `Navpaky`. When the user picks a folder with any other name, the wizard SHALL use a `Navpaky` subfolder of it and show the resulting path. An existing install's folder SHALL be used exactly as it is, whatever its name.

#### Scenario: Folder with another name
- **WHEN** the user picks `D:\Tools`
- **THEN** the wizard shows and uses `D:\Tools\Navpaky`

### Requirement: Refuse unsafe folders
The wizard SHALL refuse a target folder that exists, is not empty and does not hold a Navpaky install. Velopack's silent setup deletes the existing contents of its target (observed in the 2026-11-24 live run). The wizard SHALL also refuse a folder the user cannot write to, and a folder that is, lies inside, or contains either of Navpaky's data folders (`%APPDATA%\Navpaky`, `%LOCALAPPDATA%\Navpaky`).

#### Scenario: Non-empty folder
- **WHEN** the resulting folder exists and holds files that are not a Navpaky install
- **THEN** Next is disabled and the page says the folder is not empty
- **AND** none of those files are changed

#### Scenario: Folder overlaps the data folder
- **WHEN** the user picks `%LOCALAPPDATA%\Navpaky\Tools`
- **THEN** Next is disabled and the page says the folder is Navpaky's data folder

#### Scenario: Folder not writable
- **WHEN** the user picks a folder under `C:\Program Files`
- **THEN** Next is disabled and the page says the folder needs administrator rights

### Requirement: Reuse the existing install folder
When Navpaky is already installed for the user, the wizard SHALL install into that same folder. Installing into a second folder leaves the first copy orphaned and takes over its Installed apps entry (observed in the 2026-11-24 live run).

#### Scenario: Existing install
- **WHEN** Navpaky is installed for the user in `%LOCALAPPDATA%\navpaky-app` and the user runs the wizard
- **THEN** the Folder page shows that folder, the folder cannot be changed, and the page says why

### Requirement: Install options
The Options page SHALL offer:
- "Start Navpaky when I sign in to Windows", on by default;
- "Create a desktop shortcut", off by default (owner decision). The hint says Navpaky is always in the Start menu and the tray.

After "Use previous settings", both SHALL be preset from the kept data and show what they were before.

#### Scenario: Defaults
- **WHEN** a new user reaches the Options page
- **THEN** launch at sign-in is on and the desktop shortcut is off

#### Scenario: Shortcut chosen
- **WHEN** the user turns the desktop shortcut on and finishes the install
- **THEN** the user's desktop has a Navpaky shortcut that starts Navpaky

#### Scenario: Sign-in applied without starting
- **WHEN** the user keeps launch at sign-in on and unchecks "Start Navpaky now" on the Done page
- **THEN** Navpaky starts at the user's next sign-in

### Requirement: Choices reach the app
The wizard's choices SHALL take effect even when Navpaky is not started after the install:
- the interface language;
- launch at sign-in;
- the desktop shortcut;
- keep or start fresh.

They SHALL be applied when the install completes, before the wizard reports Done. The choices contain no typed text.

#### Scenario: Not started after install
- **WHEN** the user unchecks "Start Navpaky now" and finishes
- **THEN** the chosen interface language, launch at sign-in and desktop shortcut are already in effect

### Requirement: Welcome back
When the wizard finds Navpaky data kept from an earlier install, it SHALL show a Welcome back page after the Licence. The page offers:
- "Use previous settings", selected by default, listing what is kept (hotkey, learned words, apps, statistics). It says the settings could not be read only when a settings file exists and cannot be read;
- "Start fresh", which deletes all kept data, as on a first install.

#### Scenario: Kept data found
- **WHEN** an earlier uninstall kept the data and the user runs the wizard
- **THEN** the Welcome back page appears with "Use previous settings" selected

#### Scenario: Use previous settings
- **WHEN** the user keeps "Use previous settings" and finishes the install
- **THEN** settings, word lists and statistics are those of the earlier install
- **AND** Navpaky's first start shows no Welcome window

### Requirement: Start fresh after a confirmation
Choosing "Start fresh" and pressing Next SHALL first ask for confirmation. The confirmation names what is deleted (settings, learned and protected words, the app list, statistics, logs) and says it cannot be undone. It offers Cancel, which returns to the choice, and "Delete and continue".

Navpaky's first start after Start fresh SHALL show the Welcome window.

#### Scenario: Cancel
- **WHEN** the user presses Cancel on the confirmation
- **THEN** the Welcome back page shows the choice again and nothing is deleted

#### Scenario: Confirmed
- **WHEN** the user confirms Start fresh and the install succeeds
- **THEN** no settings, word lists, statistics or logs of the earlier install remain
- **AND** Navpaky's first start opens the Welcome window at step 1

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

### Requirement: Done page
The Done page SHALL say that Navpaky is installed and where to find it (tray and Start menu), and SHALL offer "Start Navpaky now", on by default. Finish SHALL close the wizard and start Navpaky when that box is checked.

#### Scenario: Finish
- **WHEN** the user presses Finish with "Start Navpaky now" checked
- **THEN** Navpaky is running and the wizard has closed

### Requirement: Installer downloads
Each release SHALL offer `NavpakySetup.exe` as the one-file installer download, with Velopack's setup inside it, and `NavpakySetup.zip`, which holds the same wizard as a folder with Velopack's setup as a file in it. When the release is made with an Authenticode certificate, both wizards and the setup SHALL carry a valid Authenticode signature from the Navpaky publisher, and a release whose wizard is unsigned or signed by another publisher MUST NOT be published. Without a certificate they ship unsigned, and the release notes list their SHA-256 hashes (spec `auto-update`, "Checksums and SmartScreen note in release notes").

#### Scenario: Release assets
- **WHEN** a version tag is released
- **THEN** the GitHub release lists `NavpakySetup.exe` and `NavpakySetup.zip` next to the update packages
- **AND** the release notes list the SHA-256 hash of each

#### Scenario: Signed release assets
- **WHEN** a version tag is released with a certificate configured
- **THEN** `NavpakySetup.exe`, the wizard in `NavpakySetup.zip` and the setup each of them runs are signed by the Navpaky publisher

#### Scenario: Same wizard in both downloads
- **WHEN** a user unpacks `NavpakySetup.zip` and runs the `NavpakySetup.exe` in it
- **THEN** the wizard shows the same pages and installs the same version as the one-file `NavpakySetup.exe` of that release, except that it installs only for the current user

### Requirement: Warn before a reinstall deletes extra files
When the target folder already holds a Navpaky install, the Folder page SHALL list the files and folders at that folder's top level that are not part of the install, and say that the reinstall deletes them. Velopack's setup replaces the whole folder (observed in the 2026-11-24 live run). The list SHALL show at most 8 entries, then how many more there are (design decision).

#### Scenario: Extra files in the existing install folder
- **WHEN** Navpaky is installed for the user and its folder also holds a file `notes.txt` and a folder `backup` the user put there
- **THEN** the Folder page names `notes.txt` and `backup` and says they will be deleted

#### Scenario: Many extra entries
- **WHEN** the folder holds 12 entries that are not part of the install
- **THEN** the page names 8 of them and says there are 4 more

#### Scenario: Only the install
- **WHEN** the folder holds only the Navpaky install
- **THEN** the Folder page shows no warning and no confirmation

### Requirement: Confirm before deleting extra files
When the Folder page lists entries a reinstall would delete, it SHALL offer a check box to delete them and reinstall, off by default, and Next SHALL stay disabled until it is checked. Until the install starts, nothing in the folder SHALL change: going back, leaving the box unchecked or closing the wizard keeps every entry.

#### Scenario: Not confirmed
- **WHEN** the page lists extra entries and the box is not checked
- **THEN** Next is disabled

#### Scenario: Confirmed
- **WHEN** the user checks the box
- **THEN** Next is enabled and the install proceeds into that folder

#### Scenario: Closed without confirming
- **WHEN** the user closes the wizard on the Folder page without checking the box
- **THEN** every listed entry is still in the folder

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
In `NavpakySetup.exe`, when Navpaky is installed for the current user, "For all users" SHALL be unavailable and the page SHALL say that Navpaky is already installed for this account, unless "Update the all-users install beside your own" applies. When Navpaky is installed for all users and not for the current user, "For all users" SHALL be selected and "Just for me" unavailable, and the page SHALL say that Navpaky is installed for all users. (For `NavpakySetup.zip`, "The folder wizard installs only for the current user" applies instead.) This keeps the wizard from adding a second install for the account that runs it. Two installs on one account share that user's data and launch at sign-in but update separately. Only one Navpaky runs in a session. Another account can still end up with both installs (spec `auto-update`).

#### Scenario: Per-user install exists
- **WHEN** Navpaky is installed for the user in `%LOCALAPPDATA%\Programs\Navpaky`, "Update the all-users install beside your own" does not apply, and the user runs the wizard
- **THEN** "Just for me" is selected, "For all users" is disabled, and the page says why

#### Scenario: All-users install exists
- **WHEN** Navpaky is installed for all users but not for the user who runs the wizard
- **THEN** "For all users" is selected, "Just for me" is disabled, and the folder is `%ProgramFiles%\Navpaky`

#### Scenario: Both installs exist
- **WHEN** Navpaky is installed both for all users and for the user who runs the wizard, and the all-users version is the same as or newer than the wizard's
- **THEN** "Just for me" is selected, "For all users" is disabled, and the page says that Navpaky is already installed for this account

#### Scenario: Both installs, all-users version can't be read
- **WHEN** Navpaky is installed for the user, and an all-users install is registered but isn't usable or its version can't be read
- **THEN** the page behaves as in "Both installs exist"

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
The choices in the wizard (interface language, sign-in, desktop shortcut, keep or start fresh) SHALL apply to the user who ran it, also when an administrator approved with their own password. In the update mode of "Update the all-users install beside your own" they SHALL NOT apply (see "The all-users update leaves the user's own copy alone").

#### Scenario: Standard user with an administrator's password
- **WHEN** a standard user installs for all users and an administrator types their password at the prompt
- **THEN** Navpaky is installed for all users, and the standard user's interface language, sign-in and desktop shortcut follow the wizard's choices

### Requirement: An updater-only folder isn't an install
The wizard SHALL count the current user's Installed apps entry as an install only when the folder it names holds both Velopack's updater and the Navpaky app. A folder that holds only Velopack's leftovers (the updater as a file and, optionally, its packages folder), with no app and no launcher, SHALL be accepted as an empty install folder. Any other content SHALL keep today's "not empty" refusal. The rule for an all-users entry SHALL NOT change.

#### Scenario: Stale entry and the fallback folder
- **WHEN** the user's entry names `%LOCALAPPDATA%\navpaky-app`, which holds only the updater, and the user runs the wizard
- **THEN** "Just for me" and "For all users" are offered as for a user without an install, and the folder can be changed

#### Scenario: Install into the updater-only folder
- **WHEN** the user picks or is offered a folder that holds only the updater and its packages folder
- **THEN** Next is enabled when the folder is writable and has the space needed, and no extra files are listed for deletion

#### Scenario: Other files beside the updater
- **WHEN** the folder holds the updater and any other file or folder
- **THEN** Next is disabled and the page says the folder is not empty

#### Scenario: Complete per-user install
- **WHEN** the user's entry names a folder that holds the updater and the app
- **THEN** the wizard keeps that folder and mode, as before

### Requirement: Update the all-users install beside your own
In `NavpakySetup.exe`, when Navpaky is installed for the current user, a usable all-users install is registered, its version can be read, and the wizard's version is newer, the Folder page SHALL keep "Just for me" selected and SHALL also allow "For all users". The page SHALL say that "Just for me" reinstalls the user's copy, and that "For all users" updates only the copy for all users, needs an administrator's approval, and leaves the user's copy, data and sign-in choice as they are. (For `NavpakySetup.zip`, "The folder wizard installs only for the current user" applies instead.)

#### Scenario: Older all-users install
- **WHEN** the user has a per-user install of 0.3.0, the all-users install has 0.2.0, and the user runs the 0.4.0 wizard
- **THEN** the Folder page has "Just for me" selected, "For all users" enabled, and the text that explains both

### Requirement: Pages of the all-users update
In the update mode, "For all users" SHALL update the install in `%ProgramFiles%\Navpaky` and SHALL go from the Folder page straight to installing, without the Options page. "Just for me" SHALL behave as it does without this mode, including its choices.

#### Scenario: Update chosen
- **WHEN** the user selects "For all users" in this state and presses Next
- **THEN** the folder is `%ProgramFiles%\Navpaky`, the Options page is skipped, and installing starts after the UAC prompt

#### Scenario: Reinstall chosen
- **WHEN** the user keeps "Just for me" in this state
- **THEN** the wizard reinstalls the per-user copy with the Options page and its choices, as without this mode

### Requirement: Start fresh blocks the all-users update
When the user chose "Start fresh" on the Welcome back page, "For all users" SHALL be unavailable in the update mode, and the Folder page SHALL say that only the user's own copy can be reinstalled and that choosing "Use previous settings" allows the update. Both copies use the same data, so the update SHALL NOT follow a Start fresh choice.

#### Scenario: Start fresh then Folder page
- **WHEN** the update mode applies and the user confirmed "Start fresh"
- **THEN** "Just for me" is selected, "For all users" is disabled, and the page says to go back and choose "Use previous settings"

#### Scenario: Back to previous settings
- **WHEN** the user goes back and chooses "Use previous settings"
- **THEN** "For all users" is enabled again on the Folder page

### Requirement: The all-users update leaves the user's own copy alone
An update in this mode SHALL NOT apply the wizard's interface language, sign-in, desktop shortcut, or keep or Start fresh choices, and SHALL NOT write or delete the user's per-user install, settings, data, sign-in entry, Task Manager's sign-in choice or Active Setup mark. The wizard's interface language SHALL affect only the wizard.

#### Scenario: Data and sign-in unchanged
- **WHEN** the user updates the all-users copy in this mode, with launch at sign-in on, off, or off in Task Manager
- **THEN** after the update the user's settings, word lists, statistics, sign-in entry and Task Manager's choice are the same as before, and the per-user copy still starts

### Requirement: No hand-off in the all-users update
In the update mode with "For all users", the wizard SHALL write no hand-off of choices, and SHALL first delete one left in the user's account by an earlier attempt; if it can't delete it, it SHALL start nothing and report the install as failed. The install hook SHALL NOT be run again after the update.

#### Scenario: Leftover hand-off file
- **WHEN** a hand-off of choices from an earlier attempt is in the user's account and can't be deleted
- **THEN** no UAC prompt appears, the wizard says the install failed, and nothing is installed

### Requirement: The elevated step checks the update mode
In the update mode, the elevated part of the wizard SHALL install only when the all-users install is still registered and its version is still older than the wizard's, checked right before the setup starts. Otherwise it SHALL change nothing and the wizard SHALL say that the install failed. The elevated part SHALL set up no launch at sign-in for other users in this mode. A wizard SHALL NOT downgrade the all-users install through this mode.

#### Scenario: Updated in the meantime
- **WHEN** another administrator updates the all-users install to the wizard's version after the Folder page, and the user then approves this update
- **THEN** nothing is installed and the wizard says the install failed, with Retry and Close

#### Scenario: Uninstalled in the meantime
- **WHEN** the all-users install is uninstalled after the Folder page, and the user then approves this update
- **THEN** nothing is installed, and no all-users install or sign-in setup is created

### Requirement: Start-menu shortcut after the all-users update
When the user's own Start-menu shortcut pointed into their per-user install before an update in this mode, the wizard SHALL put it back without elevation after the elevated part has stopped, also after a failed update, if it no longer points there. If putting it back fails, the Done page SHALL say so; after a failed update the failure SHALL stay the main message.

#### Scenario: Same person approves
- **WHEN** the user is an administrator, approves the update themself, and had a Start-menu shortcut to their per-user copy
- **THEN** after the update their Start-menu shortcut still starts their per-user copy, and the shared shortcut for all users exists

#### Scenario: Shortcut can't be put back
- **WHEN** the update succeeds but the shortcut can't be written
- **THEN** the Done page says that the copy for all users was updated but the Start-menu shortcut couldn't be put back

### Requirement: Done page after the all-users update
After a successful update in this mode, the Done page SHALL say that the copy for all users was updated and that the user's copy, data and sign-in choice stayed the same. "Start Navpaky now" SHALL be off by default and, when checked, SHALL start the all-users launcher.

#### Scenario: Finish without starting
- **WHEN** the update succeeds and the user presses Finish without checking "Start Navpaky now"
- **THEN** the wizard closes and no Navpaky is started by it

#### Scenario: Finish and start
- **WHEN** the user checks "Start Navpaky now" and presses Finish, and the per-user copy is already running
- **THEN** the all-users copy starts, finds the running one and exits, and the per-user copy keeps running

### Requirement: The folder wizard runs nothing from the temporary folder
The wizard from `NavpakySetup.zip` SHALL run Velopack's setup from its own folder. It SHALL NOT write an executable or library to `%TEMP%` and SHALL NOT load or run one from there. Its log files may still go to `%TEMP%`.

#### Scenario: Install for the current user from the zip
- **WHEN** a user unpacks `NavpakySetup.zip` to a folder outside `%TEMP%` and installs Navpaky just for themselves with its wizard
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

### Requirement: No install beside the Store copy
Before it installs, the wizard SHALL check whether the current user has the Microsoft Store copy of Navpaky. When it finds one, the wizard SHALL NOT install, SHALL say that Navpaky can't have two installed copies, and SHALL tell the user to remove the Microsoft Store copy in Windows Settings first, warning that removing it deletes its settings, word lists and statistics. It SHALL offer "Keep my settings and word lists", selected by default, and buttons to open that page and to close. The window SHALL show its check box label and its buttons whole in every UI language.

#### Scenario: Store copy present
- **WHEN** the user has the Store copy and runs the wizard
- **THEN** the wizard shows the explanation before any install page, and installs nothing

#### Scenario: Store copy removed later
- **WHEN** the user closes the page and runs the wizard after removing the Store copy
- **THEN** the wizard installs as usual

#### Scenario: Ukrainian labels fit
- **WHEN** the wizard's UI language is Ukrainian and it shows this window
- **THEN** the check box label and the "Відкрити «Установлені програми»" button show their whole text

### Requirement: All-users install and other users' Store copies
An elevated all-users install SHALL also look for the Store copy of every user whose packages it can read, and refuse in the same way.

#### Scenario: Another user has the Store copy
- **WHEN** an administrator installs for all users and another user of the PC has the Store copy
- **THEN** the wizard names that a user of this PC has the Store copy, and installs nothing

### Requirement: Keep the Store copy's settings
With "Keep my settings and word lists" selected, the wizard SHALL copy the Store copy's settings and word list files, unchanged, into `%APPDATA%\Navpaky` when it opens the Windows page, so that a later install finds them as kept data (requirement "Welcome back"). It SHALL NOT overwrite a file that already exists there, and SHALL say which files it didn't copy. A file SHALL appear under its final name only once its copy is whole, so an interrupted copy isn't taken for existing data. Statistics and logs SHALL NOT be copied. It SHALL do this only for the current user's Store copy.

#### Scenario: Keep and reinstall
- **WHEN** the user keeps the box selected, removes the Store copy in Windows and runs the wizard again
- **THEN** the Welcome back page appears with "Use previous settings", and the install uses the Store copy's settings and word lists

#### Scenario: Data already there
- **WHEN** `%APPDATA%\Navpaky\settings.json` already exists
- **THEN** the wizard leaves it unchanged and says the Store copy's settings weren't copied

#### Scenario: Backup left by a crashed run
- **WHEN** a Start-fresh backup that a crashed wizard run left is in place and the user keeps the Store copy's settings
- **THEN** the wizard puts the backup back first, then copies only the files it doesn't hold; when the backup can't be put back, it copies nothing and says the settings weren't kept

#### Scenario: Interrupted copy
- **WHEN** copying a file is cut short, and the user runs the wizard again and keeps the settings
- **THEN** no partial file is left under the final name, and the second run copies the whole file

### Requirement: Store copy check limits
Updates applied by an installed GitHub copy SHALL NOT look for the Store copy. When the wizard's check fails, the wizard SHALL install as before and record the error code in its log. For an all-users install or update, that log is the elevated step's log of the attempt; during an all-users update, which doesn't look again, the code of the wizard's own check SHALL be recorded there.

#### Scenario: Update of a GitHub copy
- **WHEN** an installed GitHub copy applies an update while the user also has the Store copy
- **THEN** the update runs without the check

#### Scenario: Check fails
- **WHEN** Windows returns an error while the wizard looks for the Store copy
- **THEN** the wizard installs as usual and its log has the error code

#### Scenario: Check fails before an all-users update
- **WHEN** Windows returns an error while the wizard looks for the Store copy, and the user then updates the older all-users install
- **THEN** the update runs as usual and the elevated step's log of that attempt has the error code

### Requirement: Navpaky runs again after a failed install
When an install or update fails after the run stopped this user's Navpaky of the target install, the wizard SHALL start it again from its `current\Navpaky.App.exe`, unelevated, as this user, and the failure page SHALL say so. It counts as stopped when it ran in this session just before the run and not after it (design decision). If it can't start it, the page SHALL say how to start it. While the setup may still run or kept data isn't back, it SHALL start nothing and add nothing to that page.

#### Scenario: Setup fails after it stopped Navpaky
- **WHEN** a "Just for me" install over a running Navpaky fails after Velopack's setup stopped that Navpaky
- **THEN** the wizard starts the install's `current\Navpaky.App.exe` again and the failure page says that Navpaky was started again

#### Scenario: All-users install fails after closing Navpaky
- **WHEN** an all-users install fails after the elevated step closed this user's Navpaky of the all-users install
- **THEN** the unelevated wizard starts it again as this user, and no other user's Navpaky is started

#### Scenario: Elevated wizard
- **WHEN** the wizard itself runs elevated and the install fails after Navpaky was stopped
- **THEN** it starts nothing, and the failure page says that Navpaky was closed and to start it from the Start menu

#### Scenario: Navpaky was not running
- **WHEN** the install fails and no Navpaky of the target install ran right before the run
- **THEN** the wizard starts nothing and the failure page says nothing about Navpaky running again

#### Scenario: Setup may still run
- **WHEN** the install fails and the setup may still be running, or the kept data could not be put back
- **THEN** the wizard starts nothing, and the page shows only that failure's own text
