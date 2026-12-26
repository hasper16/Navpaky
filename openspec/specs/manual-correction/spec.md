# manual-correction Specification

## Purpose
Lets the user ask Navpaky to correct the last Word, earlier Words or a selected text on demand with a Hotkey, including where Auto Correction is off, without clashing with system shortcuts.

## Requirements

### Requirement: Hotkey choices
The user SHALL be able to choose the Hotkey from: double tap of Shift (default), double tap of Ctrl, double tap of Alt, Ctrl+Space, Win+Space, or a custom combination of modifiers and one key. Ctrl+Space and Win+Space are the Windows counterparts of the original's ⌃Space, ⌘Space and ⌥⌘Space options.

#### Scenario: Default Hotkey
- **WHEN** Navpaky is freshly installed
- **THEN** the Hotkey is a double tap of Shift

### Requirement: Win+Space replaces the Windows Layout Switch shortcut
When the Hotkey is Win+Space, Windows SHALL NOT also switch Layout on that press, and when there is nothing to correct the Hotkey SHALL switch to the next installed Layout, as Windows would.

#### Scenario: Win+Space after a wrong-layout Word
- **WHEN** the Hotkey is Win+Space and the user types "ghbdtn" in English (US) and presses Win+Space
- **THEN** the text becomes "привет", the Layout is Russian, and Windows makes no second Layout Switch

#### Scenario: Win+Space with nothing to correct
- **WHEN** the Hotkey is Win+Space and the user presses it in an empty text field with English (US) active and Russian installed
- **THEN** the Layout becomes Russian and the Start menu does not open

### Requirement: Double tap recognition
A double tap SHALL count only when the chosen modifier is pressed and released twice with no other key in between, each press lasting at most 400 ms and the second release coming within 400 ms of the first (design decision), and the modifier taps SHALL still reach the application.

#### Scenario: Two quick taps
- **WHEN** the user taps Shift twice, the second release 300 ms after the first
- **THEN** the Hotkey is performed

#### Scenario: Shift used for a capital letter
- **WHEN** the user presses Shift, types "G", releases Shift, then taps Shift once
- **THEN** the Hotkey is not performed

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

### Requirement: Works where Auto Correction is off
The Hotkey SHALL work when Auto Correction is off, paused or excluded for the app, and MUST NOT work in Password Fields.

#### Scenario: Password Field
- **WHEN** the user performs the Hotkey in a Password Field
- **THEN** nothing happens

### Requirement: Conflict warning
When the chosen Hotkey matches the Windows Layout Switch shortcut or a hotkey another application has registered, Navpaky SHALL say which action it is taking over and offer to pick a different Hotkey. Navpaky SHALL NOT change Windows settings itself (as in the original, which asks the user to change the system shortcut).

#### Scenario: Same as Windows shortcut
- **WHEN** the user picks Win+Space as a custom Hotkey
- **THEN** Navpaky explains that the Hotkey will replace the Windows Layout Switch shortcut and keeps the previous Hotkey until the user confirms or picks another

#### Scenario: Taken by another app
- **WHEN** the user picks a custom Hotkey that another running application has registered
- **THEN** Navpaky shows that the combination is already in use and keeps the previous Hotkey until the user confirms or picks another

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
Statistics and word learning (spec `word-learning`, rare words included) SHALL treat each Correction of an earlier Word as a Manual Correction of that Word alone, and its Undo as an Undo of that Word alone.

#### Scenario: Two presses
- **WHEN** statistics are on and the user corrects "vbh" and then the earlier "ghbdtn"
- **THEN** two Manual Corrections are counted

#### Scenario: Earlier rare word
- **WHEN** the user corrects an earlier Word to a rare word that Auto Correction would only defer
- **THEN** that word becomes a Learned Word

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

### Requirement: Hotkey after a Typo Correction
Within the Undo Window and before any other key, the Hotkey SHALL undo a Typo Correction as it undoes an Auto Correction, with either choice of what a repeated Hotkey does, and SHALL leave the Layout as it is. When a repeated Hotkey goes back over earlier Words, it SHALL pass over a Word that a Typo Correction changed (design decisions).

#### Scenario: Hotkey reverts
- **WHEN** Navpaky changed "wrold " to "world " and the user performs the Hotkey
- **THEN** the text reads "wrold " and the Layout stays English (US)
