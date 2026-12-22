# app-lifecycle Specification

## Purpose
Defines how Navpaky runs as a per-user background process on Windows: start-up without a main window, single-instance guarantee, per-user settings storage, and clean shutdown.

## Requirements

### Requirement: Background start without a main window
The app SHALL start without opening a main window or a taskbar button and SHALL show a notification-area (tray) icon while running. The launch splash is not a main window; the welcome window opens automatically on the first start only, and the user can reopen it from the tray menu or the quick panel (onboarding).

#### Scenario: Normal start
- **WHEN** the user launches Navpaky after the first start
- **THEN** a Navpaky icon appears in the notification area
- **AND** no window other than the launch splash and no taskbar button are shown

### Requirement: Quit from the tray
The tray icon menu SHALL contain a Quit item that ends the process.

#### Scenario: User quits
- **WHEN** the user selects Quit in the tray menu
- **THEN** the tray icon disappears and the Navpaky process exits with code 0

### Requirement: Single instance per user session
Only one Navpaky process SHALL run per Windows user session. A second launch MUST exit without side effects and leave the running instance untouched. When the second launch carries command-line arguments, which the running instance does not receive, it SHALL tell the user that Navpaky is already running before it exits (design decision of add-final-acceptance). The exception is an all-users Navpaky started to take over from the per-user one (spec `auto-update`): if a Navpaky is still running after it has waited up to 10 seconds (design decision), it SHALL say that it couldn't switch and nothing was removed. It SHALL then exit and change nothing. The limit of 2 seconds below doesn't apply to a takeover.

#### Scenario: Second launch
- **WHEN** Navpaky is already running and the user launches it again
- **THEN** the second process exits within 2 seconds (design decision)
- **AND** only one tray icon remains

#### Scenario: Second launch with arguments
- **WHEN** Navpaky is already running and the user launches it again with arguments
- **THEN** a message says Navpaky is already running and must be quit first for the arguments to apply
- **AND** the second process exits once the message is closed and only one tray icon remains

#### Scenario: Another user session
- **WHEN** Navpaky runs in user session A and is launched in user session B
- **THEN** both instances run independently

#### Scenario: Takeover that can't start
- **WHEN** the all-users Navpaky is started to take over, and another Navpaky in this session is still running after the wait
- **THEN** a message says that it couldn't switch and nothing was removed, and to start Navpaky from the Start menu if it isn't running
- **AND** it exits without changing settings or either install

### Requirement: Per-user settings storage
The app SHALL persist settings per Windows user in a file under `%APPDATA%\Navpaky`, write it atomically, and keep settings across restarts. Settings and word lists SHALL live in `%APPDATA%\Navpaky` (the roaming profile, so they may follow the user to another PC); statistics, the word-analysis log, Incidents, restart state, telemetry records and check files SHALL live in `%LOCALAPPDATA%\Navpaky` (the local profile, so logs and statistics that can hold typed words never roam). Both folders SHALL lie outside the install root (design decision of rename-to-navpaky). A portable copy whose user chose "Next to Navpaky" keeps all of these files in the `data` folder inside its portable folder instead (requirement "Portable data location prompt"). The Microsoft Store copy keeps all of these files in its package data folder instead (spec `store-package`), so uninstalling it removes them.

#### Scenario: Settings and local state in separate folders
- **WHEN** an installed GitHub copy, or a portable copy that stores data in the user profile, has saved its settings, word lists and statistics
- **THEN** `settings.json` and `words.json` are in `%APPDATA%\Navpaky` and `stats.json` is in `%LOCALAPPDATA%\Navpaky`

#### Scenario: Settings survive restart
- **WHEN** a setting is changed and Navpaky is restarted
- **THEN** the changed value is in effect after restart

#### Scenario: Missing settings file
- **WHEN** Navpaky starts and no settings file exists
- **THEN** Navpaky starts with default settings and creates the file

#### Scenario: Store copy
- **WHEN** the Microsoft Store copy has saved its settings and statistics
- **THEN** they are in its package data folder, and `%APPDATA%\Navpaky` and `%LOCALAPPDATA%\Navpaky` are not created or changed

### Requirement: Recovery from a corrupt settings file
If the settings file cannot be parsed, the app MUST start with default settings and preserve the unreadable file as a backup instead of deleting it.

#### Scenario: Corrupt settings file
- **WHEN** Navpaky starts and the settings file cannot be parsed
- **THEN** Navpaky starts with default settings
- **AND** the original file is kept next to it with a `.bak` suffix

### Requirement: Clean shutdown
On Quit, Windows logoff, or shutdown, the app SHALL release every system hook and resource it installed and flush pending settings before exiting.

#### Scenario: Logoff while running
- **WHEN** the user signs out of Windows while Navpaky is running
- **THEN** pending settings are written to disk before the process exits

### Requirement: Launch splash
On every start that becomes the running instance, including the start at sign-in (owner decision), Navpaky SHALL show a splash; a second launch that hands over to the running instance and exits shows none. The splash is centred on the primary screen for about three seconds (design decision): a small card where a caret types "Navpaky" marked as wrong, the word turns into the greeting in the UI language (such as "Привіт" for Ukrainian and "Hello" for English) marked as corrected, a pill with the Language code appears in the card's corner, and the card fades out.

#### Scenario: Ukrainian interface
- **WHEN** the UI language is Ukrainian and Navpaky starts
- **THEN** the splash types "Navpaky", which turns into "Привіт" with a "UK" pill, and fades out after about three seconds

#### Scenario: Second launch
- **WHEN** Navpaky is running and the user starts it again
- **THEN** the second process exits as the single-instance requirement says and shows no splash

#### Scenario: Greek interface
- **WHEN** the UI language is Greek and Navpaky starts
- **THEN** the word turns into the Greek greeting, whole and in one typeface, with an "EL" pill

### Requirement: Launch splash stays out of the way
The splash SHALL NOT take focus, SHALL let clicks pass through, SHALL have no taskbar button and SHALL NOT delay the tray icon or Auto Correction. When Windows animations are turned off, it SHALL show the greeting without motion and then disappear. The splash SHALL disappear on time even when its fade never finishes on screen, so it never stays on top of other windows.

#### Scenario: Typing during the splash
- **WHEN** the user is typing in another window while the splash is shown
- **THEN** the keystrokes reach that window and the splash does not take focus

#### Scenario: Animations off
- **WHEN** Windows animation effects are off and Navpaky starts
- **THEN** the splash shows the greeting in the interface language without the typing motion and disappears

#### Scenario: Fade stalls
- **WHEN** the splash has started to fade and the fade never reaches its end, as when the window stops being drawn right after sign-in
- **THEN** the splash window still closes when the fade time is up

### Requirement: Runs from its install folder
Navpaky SHALL run its code only from the folder it was installed or published to. At start it SHALL NOT extract code to the temporary folder (`%TEMP%`) to load or run it, and SHALL NOT load or run an executable or library from there (temporary extraction of downloaded update files solely for signature inspection without loading or executing them is permitted). Application-control policies often block `%TEMP%` (owner decision, roadmap V2).

#### Scenario: First start after install
- **WHEN** Navpaky starts for the first time after an install for the current user
- **THEN** every module the Navpaky process has loaded comes from the install folder or the Windows folder
- **AND** the start creates no `.net\Navpaky.App` folder under `%TEMP%`

#### Scenario: Start after an update
- **WHEN** Navpaky restarts after an in-app update
- **THEN** every module the Navpaky process has loaded comes from the install folder or the Windows folder

### Requirement: Portable data location prompt
On first start of a portable build when the portable folder is writable, Navpaky SHALL ask the user whether to keep data "In my profile" (`%APPDATA%\Navpaky` and `%LOCALAPPDATA%\Navpaky`) or "Next to Navpaky" (a `data` folder inside the portable folder) and SHALL remember that choice in the portable folder so later starts do not ask again (owner decision, 2026-12-10). Closing the prompt without choosing SHALL exit without creating data folders or a marker.

#### Scenario: User chooses profile storage
- **WHEN** a portable build starts for the first time from a writable folder and the user chooses "In my profile"
- **THEN** settings and word lists are saved under `%APPDATA%\Navpaky` and local state under `%LOCALAPPDATA%\Navpaky`
- **AND** the choice is remembered in the portable folder

#### Scenario: User chooses portable folder storage
- **WHEN** a portable build starts for the first time from a writable folder and the user chooses "Next to Navpaky"
- **THEN** settings, word lists, statistics, and logs are saved in a `data` subfolder of the portable folder
- **AND** the choice is remembered in the portable folder

#### Scenario: Later starts do not ask again
- **WHEN** the user starts that portable copy again after choosing a data location
- **THEN** Navpaky uses the remembered location without showing the prompt

#### Scenario: Prompt closed without choosing
- **WHEN** the user closes the data-location prompt without choosing an option
- **THEN** Navpaky exits without creating data folders or writing a location marker

### Requirement: Read-only portable fallback
When a portable build starts for the first time from a portable folder that is not writable, Navpaky SHALL NOT ask where to keep data; it SHALL automatically store data in the Windows user profile (`%APPDATA%\Navpaky` and `%LOCALAPPDATA%\Navpaky`) and SHALL inform the user once (owner decision, 2026-12-10).

#### Scenario: First start from a read-only portable folder
- **WHEN** a portable build starts with no remembered choice from a folder the user cannot write to
- **THEN** no data-location prompt appears
- **AND** Navpaky stores data in the user profile and informs the user once

#### Scenario: Second start from a read-only portable folder
- **WHEN** the user starts that read-only portable copy again
- **THEN** Navpaky uses the user profile without repeating the notice

#### Scenario: Unwritable data folder in a writable portable folder
- **WHEN** "Next to Navpaky" is chosen or remembered but the portable folder's `data` folder cannot be written (or a file takes its place) while the portable folder itself can
- **THEN** Navpaky decides before opening any data file to store data in the user profile for this run
- **AND** once the tray starts, it informs the user once that the data folder cannot be written, without saying updates are disabled, even if the read-only folder notice was shown before
- **AND** a fresh choice is not remembered, and updates stay enabled because the portable folder is writable

### Requirement: Portable runs from its folder
A portable build SHALL run from its unpacked folder without extracting executables or libraries to `%TEMP%` and SHALL create no Installed apps entry. Coexistence with an installed Navpaky SHALL follow the existing single-instance rule (owner decision).

#### Scenario: Portable modules and registration
- **WHEN** a user unpacks `Navpaky-Portable.zip` and runs `Navpaky.exe`
- **THEN** every loaded module comes from the portable folder or the Windows folder, no `.net\Navpaky.App` folder is created under `%TEMP%`, and no Installed apps entry is created

#### Scenario: Portable launched while installed Navpaky runs
- **WHEN** an installed Navpaky is already running in the user session and the user launches portable Navpaky
- **THEN** the portable launch exits per the single-instance requirement and leaves the running instance untouched
