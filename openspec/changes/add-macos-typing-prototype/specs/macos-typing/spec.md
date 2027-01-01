# macos-typing Specification Delta

## ADDED Requirements

### Requirement: Correction on macOS
When the user types a Word in the wrong Layout and presses Space, the program SHALL replace the Word in the focused control with its Correction, keep the Space after it, and switch to the Layout of the Correction.

#### Scenario: Russian word typed in the US Layout
- **WHEN** US and Russian are enabled, US is active, and the keys of "ghbdtn" and Space are pressed in a text field
- **THEN** the field holds "привет " and the active Layout is Russian

#### Scenario: Word that is right
- **WHEN** an English word and Space are typed in the US Layout
- **THEN** the field holds what was typed and the Layout stays

### Requirement: Own events are not read back
The program SHALL tell the key events it posts from the user's and SHALL NOT treat them as typing.

#### Scenario: Retyped Word
- **WHEN** the program has retyped a Word
- **THEN** the engine has received none of the posted keys

### Requirement: Keys keep their order
Keys that the user presses while a Word is being replaced SHALL reach the application after the replacement, in the order they were pressed.

#### Scenario: Fast typing
- **WHEN** the user goes on typing during a replacement
- **THEN** the new letters stand after the corrected Word and its Space

### Requirement: Permissions
The program SHALL check each permission before the step that needs it, name a missing one and the setting where the user grants it, and ask macOS for it only after the user started that step. Without a permission it SHALL leave typing untouched.

#### Scenario: Accessibility not granted
- **WHEN** the program starts without the Accessibility permission
- **THEN** it says that it cannot hold and retype keys without it, and typing in all applications works as before

#### Scenario: Permission taken away while running
- **WHEN** the user revokes the permission while the program runs
- **THEN** the program stops reading keys, says so, and the keyboard goes on working

### Requirement: Passwords are not read
The program SHALL keep no Keystrokes while secure event input is on, while the focused control is a Password Field, or while it cannot tell which control is focused.

#### Scenario: Password Field
- **WHEN** the focus is in a secure text field
- **THEN** the program sends the engine no keys, and nothing in the field is changed

### Requirement: The keyboard never waits
The handler that macOS calls for each key SHALL only copy the event and decide from a value computed earlier whether to hold it. Its median SHALL be below 1 ms (design decision). When macOS turns the event tap off, the program SHALL turn it on again and report the keys as possibly missed.

#### Scenario: Tap turned off by macOS
- **WHEN** macOS reports that it disabled the event tap after a timeout
- **THEN** the program enables it again, and the current Word is not corrected

### Requirement: No typed text outside memory
The program SHALL write no typed text, Words or window titles to its output, logs, files or the pasteboard.

#### Scenario: Run with output
- **WHEN** a Word is corrected
- **THEN** the output names the step and its duration, and no text
