# text-replacement

## ADDED Requirements

### Requirement: No replacement while a dead key waits
Navpaky SHALL NOT change text by an Auto Correction or by a Manual Correction of a Word while the last Keystroke of the current Word is a dead key that still waits for the next character. Enter or Tab SHALL then end the Word without a Correction, and the Hotkey SHALL only perform a Layout Switch. A Space completes the accent and goes to the application as usual.

#### Scenario: Enter after a dead key
- **WHEN** the current Layout is Spanish, a wrong-layout Word ends with a dead key and the user presses Enter
- **THEN** no text changes, and the application receives the Enter

#### Scenario: Space after a dead key
- **WHEN** the current Layout is Spanish, a wrong-layout Word ends with a dead key and the user presses Space twice
- **THEN** the first Space shows the accent, and the second ends the Word without an Auto Correction

#### Scenario: Hotkey after the accent is complete
- **WHEN** the current Layout is Spanish, a wrong-layout Word ends with a dead key and the user presses Space once and then the Hotkey
- **THEN** Navpaky corrects the Word, accent included

### Requirement: Erasing counts characters, not keys
A replacement SHALL erase as many characters as the Word shows on screen, also where two Keystrokes typed one character. An Undo SHALL restore the text as it was shown.

#### Scenario: Word with a combined character
- **WHEN** a Correction replaces a Word of five Keystrokes that shows four characters
- **THEN** four characters are erased, and Undo brings the same four back
