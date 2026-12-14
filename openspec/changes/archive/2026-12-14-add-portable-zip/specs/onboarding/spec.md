## ADDED Requirements

### Requirement: Portable first run creates no autostart or shortcut
On a portable run, Navpaky SHALL NOT turn on launch at sign-in by default and SHALL NOT offer launch at sign-in or a desktop shortcut in the welcome window; launch at sign-in remains available in Settings, off by default (owner decision, 2026-12-10). Step 1 of the welcome window SHALL still offer the interface language when not yet chosen.

#### Scenario: First portable start closes welcome without changes
- **WHEN** a portable build starts with fresh settings and the user closes the welcome window without changing anything
- **THEN** no Windows Run entry and no desktop shortcut are created
- **AND** Settings shows "Start Navpaky when I sign in to Windows" as off

#### Scenario: Portable welcome step 1 offers interface language
- **WHEN** a portable build opens the welcome window for the first time
- **THEN** step 1 offers the interface language choices, and step 3 omits launch at sign-in and the desktop shortcut

### Requirement: Unpacked portable folder is not temporary
A portable build running from its unpacked portable folder SHALL NOT trigger the temporary-location installation warning even when unpacked under Downloads, while moving or deleting its executable while running SHALL still trigger the missing-executable notice.

#### Scenario: Portable unpacked in Downloads
- **WHEN** the user extracts `Navpaky-Portable.zip` into `Downloads\Navpaky-Portable` and launches `Navpaky.exe`
- **THEN** Navpaky does not show the temporary-location installation warning
