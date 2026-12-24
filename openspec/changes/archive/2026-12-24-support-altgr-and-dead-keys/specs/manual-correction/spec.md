# manual-correction

## MODIFIED Requirements

### Requirement: Correct the last Word
When the Hotkey is performed after a Word (with at most one Space or Tab typed after it), Navpaky SHALL correct that Word to its best Rendering in another active Layout and switch to that Layout, except while a dead key waits for the next character (spec `text-replacement`). A Word followed by Enter is not corrected, because the line may already have been submitted (as for Undo).

#### Scenario: Doubtful word
- **WHEN** the user types "yt" followed by Space in English (US) and performs the Hotkey
- **THEN** the text becomes "не " and the Layout is Russian

#### Scenario: More than two Layouts
- **WHEN** English, Russian and Ukrainian are active and the user performs the Hotkey after "ghbdsn" typed in English (US)
- **THEN** the Word becomes its best-scoring Rendering, "привіт" in Ukrainian

#### Scenario: Word followed by Enter
- **WHEN** the user types "yt" followed by Enter in English (US) and performs the Hotkey
- **THEN** no text changes and the Layout becomes Russian

#### Scenario: Pause before the Hotkey
- **WHEN** the user types "ghbdtn", waits 5 seconds and performs the Hotkey
- **THEN** the text becomes "привет" and the Layout is Russian

### Requirement: Correct the selected text
When text is selected and the focused control exposes the selection, the Hotkey SHALL replace the selection with its Rendering in the best other active Layout and switch to that Layout. A selection with a line break or longer than 500 characters (design decision) SHALL NOT be replaced; the Hotkey then performs only a Layout Switch.

#### Scenario: Selected sentence
- **WHEN** the user selects "ghbdtn vbh" and performs the Hotkey
- **THEN** the selection is replaced with "привет мир"

#### Scenario: Selection not readable
- **WHEN** text is selected but the control does not expose the selection
- **THEN** Navpaky performs only a Layout Switch and leaves the text unchanged

#### Scenario: Selection with a line break
- **WHEN** the user selects two lines of text and performs the Hotkey
- **THEN** Navpaky performs only a Layout Switch and leaves the text unchanged

## ADDED Requirements

### Requirement: A selection is converted as the keys that type it
The characters between two spaces of a selection SHALL be converted together, as the keys that type them, so a dead key combines with the next letter. Spaces, and characters without a key, SHALL stay as they are.

#### Scenario: Dead key in the target Layout
- **WHEN** the user selects "caf'e", typed in English (US), and Spanish is the best other Layout
- **THEN** the selection is replaced with "café"

### Requirement: A custom Hotkey leaves AltGr letters alone
A custom Hotkey SHALL NOT be performed by AltGr with a key that types text with AltGr in an installed Layout, although Windows reports AltGr as Ctrl+Alt.

#### Scenario: Ctrl+Alt+Z beside Polish
- **WHEN** the Hotkey is Ctrl+Alt+Z, Polish (Programmers) is installed and the user presses AltGr+Z
- **THEN** the application receives "ż" and the Hotkey is not performed
