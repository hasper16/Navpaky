## ADDED Requirements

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
