# linux-typing Specification Delta

## ADDED Requirements

### Requirement: Correction on Linux
When the user types a Word in the wrong Layout and presses a Trigger Key, the program SHALL replace the Word in the focused control with its Rendering in the other Layout, deliver the Trigger Key after it, and switch to that Layout. This SHALL work in the Wayland sessions of every supported desktop. GNOME and KDE Plasma are the candidates: a desktop is supported only when it meets every limit of this change there, and one that fails a limit SHALL be named as unsupported.

#### Scenario: Word and Space
- **WHEN** English (US) and Ukrainian are set up, English (US) is active, and the keys of an invented Ukrainian word and Space are pressed in a text field
- **THEN** the field holds that word in Ukrainian letters and a space, and the active Layout is Ukrainian

#### Scenario: Enter
- **WHEN** the same keys end with Enter in a field where Enter sends the text
- **THEN** the sent text is the corrected Word

#### Scenario: Desktop that fails a limit
- **WHEN** a limit is not met on one of the two desktops
- **THEN** the study and the ADR name that desktop as unsupported, with the limit that failed

#### Scenario: Terminal
- **WHEN** the same keys are typed in the terminal of the desktop
- **THEN** the line shows the corrected Word and the space

### Requirement: The Layout is switched before the text changes
The program SHALL change text only after the desktop has confirmed the Layout Switch. When the switch is refused or not confirmed within 500 ms (design decision, as on Windows), it SHALL leave the Word as typed and deliver the Trigger Key.

#### Scenario: Switch refused
- **WHEN** the desktop does not switch the Layout within 500 ms
- **THEN** the field holds what was typed, followed by the space

#### Scenario: Layout in another keymap
- **WHEN** GNOME has four Layouts and the target is the fourth
- **THEN** the Word is corrected in the target Layout

### Requirement: Keys keep their order on Linux
Keys that the user presses while a Word is being replaced SHALL reach the application after the replacement and its Trigger Key, in the order they were pressed, and none SHALL be lost.

#### Scenario: Typing during a Correction
- **WHEN** the user goes on typing during a Correction
- **THEN** the new letters stand after the corrected Word and the space, in order

#### Scenario: Overlapping keys
- **WHEN** each key of the Word is pressed before the previous one is released
- **THEN** the corrected Word is complete

### Requirement: Own keys are not read back on Linux
The program SHALL NOT treat the keys it presses itself as typing.

#### Scenario: After a Correction
- **WHEN** the program has replaced a Word
- **THEN** none of the keys it pressed is part of the current Word

### Requirement: Keystrokes stay in the privileged part
The part that reads the keyboards SHALL run as its own system user and SHALL pass no Keystroke, Word or Rendering to any other process, except as key presses on its virtual keyboard. It SHALL accept a connection only from the signed-in user it was set up for. No other program of that user SHALL gain access to the keyboards through the program's installation.

#### Scenario: Program of the same user
- **WHEN** another program of the signed-in user opens the keyboards or the virtual keyboard
- **THEN** the system refuses it

#### Scenario: Switch request
- **WHEN** the privileged part asks for a Layout Switch
- **THEN** the message carries the number and kind of the request and nothing about the keys

#### Scenario: Another user connects
- **WHEN** a process of another user connects
- **THEN** it is disconnected at once and the signed-in user's Corrections go on

### Requirement: Passwords are not kept on Linux
The program SHALL keep a Keystroke only after the desktop has confirmed that the focused control is not a Password Field. Until then it may hold the Keystroke in the privileged part's memory for at most 300 ms (design decision). When the control is a Password Field, or the desktop gives no clear answer in time, it SHALL drop the Keystrokes, keep none until the focus changes, and make no Correction. The keys themselves SHALL reach the control without waiting for the answer.

#### Scenario: Password Field
- **WHEN** the user types in a Password Field and presses Space
- **THEN** the text and the Layout stay, and 300 ms after the last key the privileged part holds no Keystroke of it

#### Scenario: Several controls claim the focus
- **WHEN** the desktop names several focused controls and one of them is a Password Field
- **THEN** it is treated as a Password Field

#### Scenario: Window of another application claims to be active
- **WHEN** the accessibility services name only windows of other applications as active, and not one of the application whose window has the keyboard
- **THEN** the privileged part keeps nothing that is typed there, and no Correction is made

#### Scenario: Application without accessibility
- **WHEN** an application does not describe its controls to the accessibility services
- **THEN** the privileged part keeps nothing that is typed there, and no Correction is made

#### Scenario: Focus moved inside the Word
- **WHEN** the desktop reports another focus inside a Word, or the focused control at the Trigger Key is not the one confirmed at the start of the Word
- **THEN** the Word is dropped without a Correction

#### Scenario: Known limit — focus moves in the middle of a Word
- **WHEN** the user clicks into a Password Field less than 2 seconds after typing elsewhere and goes on typing, or a page moves the focus there, and the desktop does not report it
- **THEN** the Keystrokes typed there may stay in memory until the Word ends, or for 2 seconds after the last key, and are then dropped (accepted by the owner on 2027-01-01 for the prototype only, which runs in the CI virtual machine)

#### Scenario: Known limit — field described without saying that it hides its text
- **WHEN** an application describes a control to the desktop but does not say that it hides its text, such as a password prompt in a terminal
- **THEN** the program treats it as ordinary text (accepted by the owner on 2027-01-01 for the prototype only, which runs in the CI virtual machine)

### Requirement: Two sources decide on GNOME
On GNOME the program SHALL keep a Keystroke only after both GNOME Shell and the accessibility services have confirmed that the focused control is not a Password Field. This SHALL hold in every application.

#### Scenario: The sources disagree
- **WHEN** one of GNOME Shell and the accessibility services calls the focused control a Password Field and the other calls it an ordinary one
- **THEN** it is treated as a Password Field

### Requirement: The keyboard survives the program
When the privileged part ends or stops answering, the user's keys SHALL reach applications again without any action: within 0.5 seconds after it ended and within 5 seconds after it stopped answering (design decisions).

#### Scenario: Killed
- **WHEN** the privileged part is killed
- **THEN** a key pressed 0.5 seconds later reaches the application

#### Scenario: Frozen
- **WHEN** the privileged part is stopped and does not run on
- **THEN** a key pressed 5 seconds later reaches the application

### Requirement: Typing is not slowed down
Outside a Correction the program SHALL pass each key on with a median delay below 1 ms and a delay below 5 ms for 99 of 100 keys (design decisions).

#### Scenario: Ordinary typing
- **WHEN** 1,000 keys are typed with no Correction
- **THEN** the median delay is below 1 ms and at most 10 keys took 5 ms or longer

### Requirement: No typed text outside memory on Linux
The program SHALL write no typed text, Words, Renderings or window titles to its output, logs, files or the clipboard. Counters, durations and codes are allowed.

#### Scenario: Log of a Correction
- **WHEN** a Word is corrected
- **THEN** the log names the result and the duration, and neither the keys nor the text
