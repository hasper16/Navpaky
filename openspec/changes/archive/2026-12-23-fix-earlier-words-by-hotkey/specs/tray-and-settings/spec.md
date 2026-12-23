## ADDED Requirements

### Requirement: Choice of what a repeated Hotkey does
The Hotkey section of Settings SHALL let the user choose what pressing the Hotkey again after a Manual Correction does: "Undo the correction" (default) or "Fix the previous word" (owner decision), and SHALL say that Ctrl+Z undoes with either choice. The choice SHALL be usable with the keyboard, and a screen reader SHALL get the name of each option and what it is about. The welcome window SHALL NOT show this choice. A settings file with either choice SHALL stay readable by version 1.0.0.

#### Scenario: Choose the previous word
- **WHEN** the user selects "Fix the previous word"
- **THEN** the next repeated Hotkey fixes the previous Word, without a restart

#### Scenario: Back to version 1.0.0
- **WHEN** the user chose "Fix the previous word" and then starts version 1.0.0 with the same settings
- **THEN** version 1.0.0 keeps every setting it knows, and a repeated Hotkey undoes the Correction
