# layout-management Specification

## Purpose
Defines how Navpaky knows which Layouts the user has, which Layout is active in the window being typed into, how each Layout maps keys to characters, and how Navpaky switches Layouts reliably.

## Requirements

### Requirement: Installed Layouts are known and kept current
Navpaky SHALL know the list of Layouts installed for the user and SHALL update it within 5 seconds (design decision) when the user adds or removes a Layout.

#### Scenario: Layout added
- **WHEN** the user adds the Ukrainian Layout in Windows Settings while Navpaky runs
- **THEN** within 5 seconds Navpaky includes Ukrainian in its Layout list

### Requirement: Active Layout of the foreground window
Navpaky SHALL treat the Layout of the foreground window's input thread as the current Layout and SHALL update it when the user switches Layout or focus moves.

#### Scenario: User switches with the system shortcut
- **WHEN** the user presses the Windows Layout Switch shortcut
- **THEN** Navpaky's current Layout becomes the newly selected Layout

#### Scenario: Per-window layouts
- **WHEN** Windows is set to keep a separate Layout per app window and the user moves focus to a window using Russian
- **THEN** Navpaky's current Layout becomes Russian

### Requirement: Key-to-character map per Layout
For every installed Layout, Navpaky SHALL know which character each printable key produces without and with Shift, with AltGr and with Shift+AltGr, and with Caps Lock on, and, unless its Layout file is rejected, what each dead key produces with the character after it. The printable keys are the 47 keys of a standard ANSI keyboard plus the ISO key between Left Shift and Z (scan code 0x56), which ISO keyboards have and many European Layouts use for characters such as "<" and ">".

#### Scenario: Russian map
- **WHEN** Navpaky builds the map for the Russian Layout
- **THEN** the key that gives "f" in English (US) gives "а", and with Shift gives "А"

#### Scenario: ISO key
- **WHEN** Navpaky builds the map for the United Kingdom Layout
- **THEN** the ISO key gives "\", and with Shift gives "|"

#### Scenario: AltGr letter
- **WHEN** Navpaky builds the map for Polish (Programmers)
- **THEN** the "a" key gives "ą" with AltGr and "Ą" with Shift+AltGr, and with Caps Lock on the two are swapped

#### Scenario: Caps Lock differs from Shift
- **WHEN** Navpaky builds the map for the Czech Layout
- **THEN** the "2" key gives "ě", "2" with Shift, and "Ě" with Caps Lock on

#### Scenario: Dead key
- **WHEN** Navpaky builds the map for the Spanish Layout
- **THEN** the acute dead key gives "á" before "a", "Á" before "A" and "´" before Space

### Requirement: Verified Layout Switch
When Navpaky switches the Layout of the foreground window, it SHALL confirm that the switch took effect within 500 ms (design decision). If it did not, Navpaky SHALL adopt the Layout actually active and record an Incident.

#### Scenario: Switch succeeds
- **WHEN** Navpaky switches the foreground window from English (US) to Russian
- **THEN** within 500 ms the window's Layout is Russian and Navpaky's current Layout is Russian

#### Scenario: Switch does not land
- **WHEN** Navpaky requests a Layout Switch and the window's Layout is unchanged after 500 ms
- **THEN** Navpaky's current Layout is set to the window's real Layout
- **AND** an Incident records the failed switch

### Requirement: Switch a window to a chosen Layout
On request Navpaky SHALL switch the window the user typed in, which need not be in front, to any installed Layout the user names. When that Layout is no longer installed or Windows refuses the request, Navpaky SHALL keep showing the window's real Layout.

#### Scenario: Chosen Layout
- **WHEN** English (US), Russian and Ukrainian are installed, Notepad uses English (US), and the user asks for Ukrainian
- **THEN** Notepad's Layout becomes Ukrainian without passing through Russian

#### Scenario: Layout removed meanwhile
- **WHEN** the user asks for a Layout that was just removed in Windows Settings
- **THEN** the window keeps its Layout and Navpaky shows that one

### Requirement: Reading a Layout leaves the user's typing alone
Building a key-to-character map MUST NOT change the user's keyboard state: a dead key the user has pressed still combines with the next character, and no key appears pressed or released.

#### Scenario: Layout read while a dead key waits
- **WHEN** the user presses the acute dead key, Navpaky builds a key-to-character map, and the user presses "a"
- **THEN** the application receives "á"

### Requirement: Layout files are read as data
Where Navpaky reads a Layout's own file, it SHALL open only a file of the system folder named by that Layout's registry entry, SHALL run none of its code, and SHALL check every position and length in it.

#### Scenario: File name with a path
- **WHEN** the registry entry of a Layout names a file with a folder in it
- **THEN** Navpaky does not open the file

#### Scenario: Endless list
- **WHEN** a list in a Layout file has no end mark
- **THEN** reading stops at a fixed limit and the file is rejected

### Requirement: Rejected Layout file
If a Layout file is missing, damaged, of an unsupported kind, or disagrees with what Windows reports for the same keys, Navpaky SHALL use no dead-key data for that Layout and SHALL record an Incident with the cause and no text. Words without that Layout's dead keys SHALL work as usual.

#### Scenario: Damaged file
- **WHEN** a Layout file is cut short or has wrong positions in it
- **THEN** Navpaky keeps running, Words with that Layout's dead keys get no Correction, and an Incident records the cause

#### Scenario: File disagrees with Windows
- **WHEN** the file gives another character for a key than Windows does
- **THEN** Navpaky uses no dead-key data from it

#### Scenario: Windows on Arm
- **WHEN** the Layout file is built for Arm64
- **THEN** Navpaky uses no dead-key data from it, and all other Words are corrected as usual
