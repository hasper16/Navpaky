# Spec Delta

## MODIFIED Requirements

### Requirement: Remove data from this PC
In a portable run, Settings → General SHALL include a "Remove data from this PC" action. Upon confirmation, Navpaky SHALL stop saving files, remove this copy's autostart entry if present, delete the data in this copy's chosen location (with profile storage, folders an installed Navpaky of this user shares) while keeping the portable folder itself, and exit without re-creating any deleted files.

#### Scenario: Confirmed removal with profile storage
- **WHEN** a portable run stores data in the user profile, has its own autostart entry, and the user confirms "Remove data from this PC"
- **THEN** `%APPDATA%\Navpaky`, `%LOCALAPPDATA%\Navpaky` (including any data an installed Navpaky of this user keeps there), and this copy's startup entry are deleted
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

#### Scenario: Confirmation with profile storage warns about an installed copy
- **WHEN** a portable run stores data in the user profile and the user clicks "Remove data from this PC"
- **THEN** the confirmation says, in the interface language, that a Navpaky installed on this PC keeps its data in the same place and loses it too

#### Scenario: Confirmation with portable folder storage
- **WHEN** a portable run stores data next to Navpaky and the user clicks "Remove data from this PC"
- **THEN** the confirmation does not mention an installed copy, since its data is not touched

#### Scenario: Confirmation text is never cut off
- **WHEN** the confirmation, or the message about folders that could not be deleted, is shown in any interface language (spec localization) at any display scale
- **THEN** every line of its text is fully visible
