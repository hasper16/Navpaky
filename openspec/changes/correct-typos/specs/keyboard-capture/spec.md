## ADDED Requirements

### Requirement: Only a yes or no is kept about the Word before
For Typo Corrections Navpaky SHALL keep one yes/no value about the Word before the current one: whether it was a common word. It SHALL keep no text for it, and SHALL NOT work it out while all kinds are off. The value SHALL be yes only right after a Space that ended such a Word where Auto Correction applies.

#### Scenario: Kinds off
- **WHEN** all kinds of Typo Correction are off
- **THEN** nothing is kept about the Word before

### Requirement: The value about the Word before is forgotten
The value SHALL become no at a click, a focus change or loss, a pause of more than 2 seconds between Keystrokes, lost or unconfirmed input, a Password Field, any Layout change, a caret key, Enter, Tab, a shortcut, a Backspace beyond the current Word, any Correction or Undo, a Hotkey press, a second Space, and a change of settings or installed Layouts.

#### Scenario: Click in between
- **WHEN** swapped letters are on and the user types "the ", clicks, and types "wrold" and Space
- **THEN** the Word stays as typed

#### Scenario: Password Field in between
- **WHEN** the user types "the ", moves to a password box and back, and types "wrold" and Space
- **THEN** the Word stays as typed
