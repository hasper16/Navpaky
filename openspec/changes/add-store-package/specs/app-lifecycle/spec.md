## MODIFIED Requirements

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
