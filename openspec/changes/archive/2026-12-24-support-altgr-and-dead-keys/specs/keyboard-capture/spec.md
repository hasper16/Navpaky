# keyboard-capture

## MODIFIED Requirements

### Requirement: Keys that build a Word
Keys that produce a character in any active Layout (letters, digits, punctuation) SHALL extend the current Word, except Space, Enter and Tab. A key pressed with AltGr SHALL extend it when the key types text or is a dead key with AltGr in the current Layout. A dead key SHALL extend the Word, and a Space that only completes a waiting dead key SHALL extend it too instead of ending it. Backspace SHALL remove its last character, as stated under "Backspace removes the last character".

#### Scenario: Backspace
- **WHEN** the user types "ghbdtnn" and presses Backspace once
- **THEN** the current Word is "ghbdtn"

#### Scenario: Punctuation inside a Word
- **WHEN** the user types "ghbdtn!" in English (US)
- **THEN** the current Word is "ghbdtn!"

#### Scenario: AltGr letter
- **WHEN** the current Layout is Polish (Programmers) and the user types "s" and AltGr+"a"
- **THEN** the current Word is "są"

#### Scenario: Space completes a dead key
- **WHEN** the current Layout is US-International and the user types "dogs", the apostrophe dead key and Space
- **THEN** the current Word is "dogs'", and the next Space ends it

### Requirement: Keys and events that end a Word
Space, Enter (main or numeric keypad) and Tab SHALL end the Word whatever character they produce, as in the original, except a Space that only completes a waiting dead key; only a Trigger Key makes Navpaky evaluate it (spec `auto-correction`). Arrow keys, Home, End, Page Up, Page Down, Delete, Escape, any shortcut (a key with Ctrl, Alt or Win), a mouse click, or a focus change SHALL end it without evaluation, except as stated under "Suggestion list focus keeps the Word".

#### Scenario: Space that is not a Trigger Key
- **WHEN** Space is not a Trigger Key and the user types "ghb", Space, then "dtn"
- **THEN** the current Word is "dtn" and "ghb" was not evaluated

#### Scenario: Caret moved
- **WHEN** the user types "ghb", presses Left Arrow, then types "dtn"
- **THEN** the current Word is "dtn"

#### Scenario: Mouse click
- **WHEN** the user types "ghb" and clicks elsewhere in the text
- **THEN** the current Word is empty

## ADDED Requirements

### Requirement: Backspace removes the last character
Backspace SHALL remove the Keystrokes that typed the last character: one Keystroke, a waiting dead key alone, or a dead key together with the key it combined with. When those Keystrokes typed more characters than Backspace removes, Navpaky SHALL keep nothing more of that Word until it ends.

#### Scenario: Backspace after a combined character
- **WHEN** the current Layout is Spanish and the user types "t", the acute dead key, "a" and Backspace
- **THEN** the current Word is "t"

#### Scenario: Backspace after a waiting dead key
- **WHEN** the current Layout is Spanish and the user types "t", the acute dead key and Backspace
- **THEN** the current Word is "t"

#### Scenario: Backspace after an accent that did not combine
- **WHEN** the current Layout is Spanish and the user types the acute dead key, "x" and Backspace
- **THEN** Navpaky keeps nothing more of that Word

### Requirement: AltGr is told from a shortcut
AltGr with a key that types text or is a dead key with it in the current Layout SHALL NOT count as a shortcut. AltGr with any other key, or with Space, Enter, Tab or Backspace, SHALL count as Ctrl+Alt. Left Ctrl+left Alt SHALL count as a shortcut also where it types a character (design decision: an application may use it either way).

#### Scenario: Right Alt in a Layout without AltGr
- **WHEN** the current Layout is English (US) and the user types "s", then right Alt+"a"
- **THEN** the current Word is empty, because right Alt+"a" types nothing there

#### Scenario: AltGr shortcut
- **WHEN** the current Layout is Polish (Programmers), the user types "s" and presses AltGr with a key that types nothing with AltGr
- **THEN** the current Word is empty

### Requirement: A waiting dead key makes the next Word uncertain
When a Word ends by anything but Space, Enter or Tab while a dead key waits for the next character, Navpaky SHALL keep nothing of the next Word, because the application may still combine its first letter with that dead key.

#### Scenario: Pause after a dead key
- **WHEN** the current Layout is Spanish, the user presses the acute dead key, waits 3 seconds and types "este" and Space
- **THEN** Navpaky makes no Correction of that Word

### Requirement: The Ctrl that Windows adds to AltGr is not a shortcut
The left Ctrl that Windows reports together with AltGr SHALL NOT end a Word, start one, or turn a letter into a shortcut, also when it is reported again because Navpaky sent held keys on.

#### Scenario: AltGr letter right after a Correction
- **WHEN** the user types a wrong-layout Word and Space, and at once a Word that begins with an AltGr letter
- **THEN** the next Word has all its Keystrokes
