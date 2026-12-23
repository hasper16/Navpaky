## ADDED Requirements

### Requirement: Earlier Words are remembered only for the Hotkey
Only while the user has chosen "Fix the previous word", Navpaky SHALL remember the Words right before the caret on the current line: at most 10 including the last one, and for at most 10 seconds after the last key or the last press that corrected a Word (design decisions). They SHALL exist in the engine's memory only and MUST NOT be written to a file, a log or telemetry; the opt-in word-analysis log keeps its own rules.

#### Scenario: Default choice
- **WHEN** a repeated Hotkey undoes the Correction (default) and the user types several Words
- **THEN** no earlier Words are remembered

#### Scenario: Ten seconds
- **WHEN** 10 seconds have passed since the last key
- **THEN** no earlier Words are remembered, and the last Word can still be corrected

### Requirement: Earlier Words are forgotten when the text is uncertain
Navpaky SHALL forget all earlier Words when it can no longer be sure that they stand right before the caret: a mouse click, a focus change or loss, a pause of more than 2 seconds between Keystrokes, Enter, Tab, a key that moves the caret, Delete, a Backspace beyond the current Word, a shortcut, a Layout Switch by the user, input it lost, cannot keep or cannot read, a third Space in a row, and a replacement that was not applied. It MUST NOT remember any in a Password Field or an elevated window.

#### Scenario: Click
- **WHEN** the user types "ghbdtn vbh", clicks, types "yt" and performs the Hotkey twice
- **THEN** only "yt" is corrected

#### Scenario: Password Field
- **WHEN** the user types "ghbdtn " and moves to a password box
- **THEN** no earlier Words are remembered, and none are added there
