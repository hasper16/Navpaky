## ADDED Requirements

### Requirement: Text after an earlier Word stays
When Navpaky corrects a Word that has text between it and the caret, or undoes that Correction, the text after the Word, spaces included, SHALL read exactly as before, and the caret SHALL be after it.

#### Scenario: Two spaces after the Word
- **WHEN** the text before the caret is "ghbdtn  мир" and Navpaky corrects "ghbdtn"
- **THEN** the text reads "привет  мир" with the caret at its end

### Requirement: Earlier Words need a matching read
Navpaky SHALL correct a Word that has text after it, or undo that Correction, only after reading the text before the caret and finding it as expected, also when Verified replacement is turned off and in an app whose text readback was found unreliable. When it cannot read the text, nothing SHALL change. When the text differs, nothing SHALL change, the cancellation SHALL be recorded, and it SHALL NOT count towards treating the app's readback as unreliable.

#### Scenario: The app changed a Word in between
- **WHEN** Navpaky expects "ghbdtn abc мир" before the caret and the editor turned it into "ghbdtn Abc мир"
- **THEN** nothing changes and later Corrections in that app are still checked

#### Scenario: Check turned off
- **WHEN** Verified replacement is off and the user goes back to an earlier Word
- **THEN** the text is read all the same, and changed only when it matches

### Requirement: Undo of the latest step
After the Hotkey corrected several Words one after the other, Ctrl+Z SHALL undo the latest of these Corrections only, under the conditions of "Undo within 5 seconds". A Hotkey press that changed nothing counts as another key. Navpaky SHALL forget how to undo a Correction of an earlier Word together with the earlier Words, so also when the user switches Layout.

#### Scenario: Two steps, one Ctrl+Z
- **WHEN** the user corrected "vbh" and then the earlier "ghbdtn", and presses Ctrl+Z within 5 seconds
- **THEN** the text reads "ghbdtn мир" and the Layout is Russian
