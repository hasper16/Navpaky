## MODIFIED Requirements

### Requirement: Nothing to correct
When there is no current Word, no recent Word and no readable selection, the Hotkey SHALL perform a Layout Switch to the next installed Layout, except as stated under "Repeated Hotkey fixes earlier Words".

#### Scenario: Empty field
- **WHEN** the user performs the Hotkey in an empty text field with English (US) active and Russian installed
- **THEN** the Layout becomes Russian and no text changes

### Requirement: Hotkey after a Correction reverts it
When the Hotkey is performed after a Correction under the same conditions as an Undo with Ctrl+Z (within the Undo Window, before any other key, not after an Enter-triggered Correction), Navpaky SHALL revert that Correction as an Undo. After a Manual Correction of a Word this SHALL NOT apply while the user has chosen "Fix the previous word". Otherwise the Hotkey acts as described above.

#### Scenario: Hotkey reverts
- **WHEN** Auto Correction changed "ghbdtn " to "привет " and the user performs the Hotkey
- **THEN** the text reads "ghbdtn " and the Layout is English (US)
- **AND** an Undo is recorded

#### Scenario: After an Enter-triggered Correction
- **WHEN** a Correction was triggered by Enter and the user performs the Hotkey within 5 seconds
- **THEN** the Correction is not reverted

#### Scenario: Hotkey twice by default
- **WHEN** the user has not changed what a repeated Hotkey does, types "ghbdtn vbh" and performs the Hotkey twice
- **THEN** the text reads "ghbdtn vbh" again and the Layout is English (US)

#### Scenario: Converted selection with the other choice
- **WHEN** the user has chosen "Fix the previous word", converted a selected "ghbdtn vbh" with the Hotkey and performs the Hotkey again
- **THEN** the text reads "ghbdtn vbh" again

#### Scenario: Auto Correction with the other choice
- **WHEN** the user has chosen "Fix the previous word", Auto Correction changed "ghbdtn " to "привет " and the user performs the Hotkey
- **THEN** the text reads "ghbdtn " and the Layout is English (US)

## ADDED Requirements

### Requirement: Repeated Hotkey fixes earlier Words
The user SHALL be able to choose what a Hotkey repeated after a Manual Correction of a Word does: undo the Correction (default) or fix the previous Word (owner decision). With "Fix the previous word", Navpaky SHALL correct the nearest earlier Word still remembered (spec `keyboard-capture`), and each further press SHALL go one Word further back. A click, a focus change, 10 seconds without a Correction (design decision) or any key except the Hotkey and an Undo SHALL end the sequence.

#### Scenario: Three Words
- **WHEN** the user has chosen "Fix the previous word", types "ghbdtn yt vbh" in English (US) and performs the Hotkey three times
- **THEN** the text reads "ghbdtn yt мир", then "ghbdtn не мир", then "привет не мир"

### Requirement: Words passed over while going back
While going back, Navpaky SHALL pass over a Word that a Correction or an Undo already touched, a Protected Word, and a Word whose best Rendering reads the same (design decisions).

#### Scenario: Word corrected automatically in between
- **WHEN** the earlier text is "yt привет vbh", where Auto Correction typed "привет", and the user performs the Hotkey twice
- **THEN** the text reads "не привет мир"

#### Scenario: Undone Word
- **WHEN** the user types "ghbdtn hello vbh", performs the Hotkey twice, presses Ctrl+Z and performs the Hotkey again
- **THEN** the text reads "привет hello мир"

### Requirement: Nothing left to go back to
During the sequence, when no earlier Word is left, or the text before the caret is not what Navpaky expects or cannot be read, the press SHALL change neither the text nor the Layout.

#### Scenario: Nothing left
- **WHEN** the user performs the Hotkey once more after the first Word of the line was corrected
- **THEN** neither the text nor the Layout changes

#### Scenario: Start of the line
- **WHEN** the user types "ghbdtn", Enter, "vbh" and performs the Hotkey twice
- **THEN** only "vbh" is corrected

#### Scenario: App that does not show its text
- **WHEN** the focused control does not expose its text and the user performs the Hotkey a second time
- **THEN** the last Word stays corrected and nothing else changes

### Requirement: Layout while going back
A Correction of an earlier Word SHALL leave the current Layout as it is, because the user goes on typing after the last Word (design decision). An Undo of it SHALL leave the Layout too.

#### Scenario: Earlier Word of another Layout
- **WHEN** English, Russian and Ukrainian are active, and the user corrects the last Word to Russian and then an earlier one to Ukrainian
- **THEN** the Layout is Russian

#### Scenario: First Correction undone
- **WHEN** the user types "ghbdtn vbh" in English (US), performs the Hotkey, presses Ctrl+Z and performs the Hotkey again
- **THEN** the text reads "привет vbh" and the Layout stays English (US)

### Requirement: Each earlier Word counts as one Manual Correction
Statistics and word learning SHALL treat each Correction of an earlier Word as a Manual Correction of that Word alone, and its Undo as an Undo of that Word alone.

#### Scenario: Two presses
- **WHEN** statistics are on and the user corrects "vbh" and then the earlier "ghbdtn"
- **THEN** two Manual Corrections are counted
