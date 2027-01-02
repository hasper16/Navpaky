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
The program SHALL check each permission before the step that needs it, name a missing one and the setting where the running version of macOS lists it, and ask macOS for it only after the user started that step. Without a permission it SHALL leave typing untouched, and SHALL still offer the steps that need none.

#### Scenario: Permission missing up to macOS 26
- **WHEN** the program starts on macOS 26 without the Accessibility permission
- **THEN** it names Accessibility, says that it cannot hold and retype keys without it, and typing in all applications works as before

#### Scenario: Permission missing from macOS 27.3
- **WHEN** the program starts on macOS 27.3 without the permission
- **THEN** it names System & App Protection Override and not Accessibility

#### Scenario: Permission taken away while running
- **WHEN** the user revokes the permission while the program runs
- **THEN** the program stops reading keys, says so, and the keyboard goes on working

### Requirement: Checks without administrator rights
The program SHALL start from a folder of the user without an installation and without administrator rights. It SHALL respect a refusal by macOS or by the device's administrator, and SHALL NOT offer a way around it.

#### Scenario: Standard user without permissions
- **WHEN** a standard user starts the program and grants nothing
- **THEN** it shows the state of each permission and lists and switches the Layouts

#### Scenario: Setting locked by an administrator
- **WHEN** the permission cannot be granted on a managed Mac
- **THEN** the program reports the steps that need it as not done

### Requirement: Passwords are not read
The program SHALL keep no Keystrokes while secure event input is on, while the focused control is a Password Field, or while it cannot tell which control is focused.

#### Scenario: Password Field
- **WHEN** the focus is in a secure text field
- **THEN** the program sends the engine no keys, and nothing in the field is changed

#### Scenario: Program falls behind the typing
- **WHEN** a later key or click has already reached an application while the program still asks for the focus of a key
- **THEN** the program does not read that key and nothing more of its Word, because the answer may be about another control

### Requirement: The keyboard never waits
The handler that macOS calls for each key SHALL only copy the event and decide from a value computed earlier whether to hold it. Its median SHALL be below 1 ms (design decision). When macOS turns the event tap off, the program SHALL turn it on again and report the keys as possibly missed. The program SHALL hold no key for longer than 300 ms (design decision); when an application answers too slowly for that, it SHALL give up the Word and not the keyboard.

#### Scenario: Tap turned off by macOS
- **WHEN** macOS reports that it disabled the event tap after a timeout
- **THEN** the program enables it again, and the current Word is not corrected

#### Scenario: Application that answers slowly or not at all
- **WHEN** the focused application needs longer than 0.1 seconds to say which control is focused, or does not answer
- **THEN** the program goes on running, the Word is not corrected, and every key reaches the application in its order, none held for longer than 300 ms

### Requirement: The keyboard survives the program
When the program ends or hangs, also while it holds a key, the user's keys SHALL reach applications again without any action: within 0.5 seconds after it ended and within 5 seconds after it hung (design decisions). Keys held at that moment MAY be lost; text already in the application SHALL stay.

#### Scenario: Killed while holding a key
- **WHEN** the program is killed while it holds a Space
- **THEN** a key pressed 0.5 seconds later reaches the application

#### Scenario: Hung while holding a key
- **WHEN** the part that replaces Words stops answering while a Space is held
- **THEN** the program ends itself, and a key pressed 5 seconds after the hang reaches the application

#### Scenario: Whole program stands still
- **WHEN** the process is stopped while it holds a Space and does not run on
- **THEN** a key pressed 5 seconds later reaches the application

### Requirement: No typed text outside memory
The program SHALL write no typed text, Words or window titles to its output, logs, files or the pasteboard.

#### Scenario: Run with output
- **WHEN** a Word is corrected
- **THEN** the output names the step and its duration, and no text
