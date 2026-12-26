## ADDED Requirements

### Requirement: Hotkey after a Typo Correction
Within the Undo Window and before any other key, the Hotkey SHALL undo a Typo Correction as it undoes an Auto Correction, with either choice of what a repeated Hotkey does, and SHALL leave the Layout as it is. When a repeated Hotkey goes back over earlier Words, it SHALL pass over a Word that a Typo Correction changed (design decisions).

#### Scenario: Hotkey reverts
- **WHEN** Navpaky changed "wrold " to "world " and the user performs the Hotkey
- **THEN** the text reads "wrold " and the Layout stays English (US)
