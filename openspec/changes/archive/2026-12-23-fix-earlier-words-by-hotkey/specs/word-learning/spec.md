## MODIFIED Requirements

### Requirement: Manual Correction ignores protection
The Hotkey SHALL correct a Protected Word when the user asks for it explicitly, right after typing it. When a repeated Hotkey goes back over earlier Words, it SHALL pass over Protected Words (design decision), because the press is aimed at the Words around them.

#### Scenario: User insists
- **WHEN** "ntcn" is a Protected Word and the user performs the Hotkey after typing it
- **THEN** the Word is corrected

#### Scenario: Protected Word on the way back
- **WHEN** a repeated Hotkey fixes the previous Word, "ntcn" is a Protected Word, and the user types "ghbdtn ntcn vbh" and performs the Hotkey twice
- **THEN** the text reads "привет ntcn мир"
