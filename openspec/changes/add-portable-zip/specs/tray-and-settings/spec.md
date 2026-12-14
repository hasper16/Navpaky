## ADDED Requirements

### Requirement: Portable autostart setting
In a portable run, "Start Navpaky when I sign in to Windows" SHALL remain available in Settings, off by default, and SHALL read as on only when the user's Windows startup entry points into this portable folder and is enabled in Task Manager.

#### Scenario: Installed copy has autostart on
- **WHEN** an installed Navpaky has a Windows startup entry in its install folder and the user runs portable Navpaky from another folder
- **THEN** portable Settings shows "Start Navpaky when I sign in to Windows" as off

#### Scenario: User turns on autostart in portable Settings
- **WHEN** the user turns on "Start Navpaky when I sign in to Windows" in portable Settings
- **THEN** the Windows startup entry is set to this portable folder's launcher

### Requirement: Read-only portable update explanation in Settings
When running as a portable build from a folder that is not writable, Settings → General SHALL disable "Check for updates automatically" and SHALL show a hint explaining that updates are disabled because the portable folder is not writable.

#### Scenario: Read-only portable Settings
- **WHEN** the user opens Settings → General in a portable build running from a read-only folder
- **THEN** the "Check for updates automatically" switch is disabled
- **AND** a hint explains that updates are disabled because the portable folder is not writable

### Requirement: Remove data from this PC
In a portable run, Settings → General SHALL include a "Remove data from this PC" action. Upon confirmation, Navpaky SHALL stop saving files, remove this copy's autostart entry if present, delete this copy's data in the chosen location while keeping the portable folder itself, and exit without re-creating any deleted files.

#### Scenario: Confirmed removal with profile storage
- **WHEN** a portable run stores data in the user profile, has its own autostart entry, and the user confirms "Remove data from this PC"
- **THEN** `%APPDATA%\Navpaky`, `%LOCALAPPDATA%\Navpaky`, and this copy's startup entry are deleted
- **AND** the portable folder stays intact and Navpaky exits without re-creating those folders

#### Scenario: Confirmed removal with portable folder storage
- **WHEN** a portable run stores data next to Navpaky and the user confirms "Remove data from this PC"
- **THEN** `<portable root>\data` and this copy's startup entry are deleted
- **AND** the portable folder and its executable stay intact and Navpaky exits without re-creating `data`

#### Scenario: Confirmed removal leaves another install's autostart intact
- **WHEN** the user's Windows startup entry points to a separate installed Navpaky and the user confirms "Remove data from this PC" in portable mode
- **THEN** the installed copy's Windows startup entry is left untouched

#### Scenario: Cancelled removal
- **WHEN** the user clicks "Remove data from this PC" and cancels the confirmation dialog
- **THEN** no data or startup entry is deleted and Navpaky keeps running

#### Scenario: Locked file during removal
- **WHEN** the user confirms "Remove data from this PC" while a file in the data folder is locked by another process
- **THEN** Navpaky informs the user which folder could not be deleted before exiting
