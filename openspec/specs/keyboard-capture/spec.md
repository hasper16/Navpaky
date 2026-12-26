# keyboard-capture Specification

## Purpose
Defines how Navpaky observes the user's typing across all applications, where Words begin and end, which input it must never record, and how it stays attached to the keyboard when Windows interferes.

## Requirements

### Requirement: Observe typing without disturbing it
While running, Navpaky SHALL observe every Keystroke in the user's session and SHALL pass each one on to the focused application unchanged, unless another requirement explicitly holds it.

#### Scenario: Normal typing
- **WHEN** the user types "hello" in any application
- **THEN** the application receives "hello" exactly as typed
- **AND** Navpaky's current Word is "hello"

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

### Requirement: Typing gap ends the Word
A pause of more than 2 seconds between Keystrokes SHALL end the current Word and drop any Deferred Words.

#### Scenario: Pause mid-word
- **WHEN** the user types "ghb", waits 3 seconds, then types "dtn"
- **THEN** the current Word is "dtn" and no Deferred Word remains

### Requirement: Password Fields are never recorded
Navpaky MUST NOT record Keystrokes, keep a Word, or make any Correction while the focused control is a Password Field, except for the known limit stated under "Each Keystroke is confirmed outside a Password Field" (a page script moving focus there and back within milliseconds).

#### Scenario: Typing a password
- **WHEN** the user types in a password box
- **THEN** Navpaky keeps no Keystrokes from that typing and makes no Correction

### Requirement: Each Keystroke is confirmed outside a Password Field
Navpaky SHALL keep a Keystroke only after confirming that the focused control is not a Password Field while nothing typed or clicked after that Keystroke is waiting to be processed (design decision), so a focus move inside one window (Tab, Shift+Tab, a click, the page itself) is covered before Windows reports it. When Navpaky cannot confirm this, it SHALL keep nothing more of that Word, which then gets no Correction.

#### Scenario: Focus moves to a password box inside the same window
- **WHEN** the user presses Tab from a user-name box into a password box on the same web page and types at once
- **THEN** Navpaky keeps none of the Keystrokes typed in the password box, even before Windows reports the focus change

#### Scenario: Navpaky falls behind the typing
- **WHEN** more input is already waiting while Navpaky processes a Keystroke
- **THEN** Navpaky keeps nothing more of that Word and makes no Correction of it

#### Scenario: Known limit — a script moves focus there and back at once
- **WHEN** a page script moves focus into a Password Field and back to the same control within milliseconds of a Keystroke, before Windows reports either move
- **THEN** that Keystroke may reach the Word until the next focus notice clears it (accepted by the owner: Navpaky sees focus only after the Keystroke)

### Requirement: Own input is ignored
Input that Navpaky injects itself SHALL NOT be recorded as user typing.

#### Scenario: After a Correction
- **WHEN** Navpaky retypes a Word as part of a Correction
- **THEN** the retyped characters do not appear in the current Word or in statistics as user typing

### Requirement: Keyboard observation recovers automatically
While the keyboard watchdog is on (default, as in the original), when Windows stops delivering Keystrokes to Navpaky while the user is typing, Navpaky SHALL detect it within 2 seconds (design decision) of the next user input, reattach, and record an Incident. The user SHALL be able to turn the keyboard watchdog off; then Navpaky does not check for a dropped hook.

#### Scenario: Hook dropped by Windows
- **WHEN** Windows stops delivering Keystrokes to Navpaky and the user keeps typing
- **THEN** Navpaky reattaches within 2 seconds of detecting missing input
- **AND** an Incident records the drop and the recovery

#### Scenario: Secure desktop
- **WHEN** a UAC prompt, the lock screen or the Ctrl+Alt+Del screen takes the input and the user types or clicks there
- **THEN** Navpaky does not treat that input as a dropped hook and records no Incident

#### Scenario: Watchdog turned off
- **WHEN** the keyboard watchdog is off and Windows stops delivering Keystrokes to Navpaky
- **THEN** Navpaky does not reattach on its own and records no Incident

### Requirement: Self-pause after repeated failures
If keyboard observation fails twice within 10 minutes, Navpaky SHALL pause Auto Correction, tell the user through the tray, and retry automatically after 10 minutes (both periods are design decisions; the original shows the same self-pause message). The user SHALL be able to resume manually at any time.

#### Scenario: Two failures in a row
- **WHEN** keyboard observation fails twice within 10 minutes
- **THEN** Auto Correction is paused and the tray shows that it paused itself
- **AND** Navpaky retries after 10 minutes

#### Scenario: Manual resume
- **WHEN** Auto Correction paused itself and the user chooses Resume in the tray
- **THEN** Navpaky reattaches immediately and Auto Correction resumes

### Requirement: Restart after a repeated freeze
When Navpaky's own processing of input stops responding for more than 5 seconds a second time within one hour (design decisions), Navpaky SHALL record an Incident and, while "Restart after a repeated freeze" is on (default, as in the original), restart itself, at most once per 10 minutes (as in the original).

#### Scenario: Second freeze
- **WHEN** input processing froze once and freezes again for more than 5 seconds 20 minutes later
- **THEN** Navpaky restarts, its tray icon is back, and an Incident records the restart

#### Scenario: Restart limit
- **WHEN** Navpaky restarted itself 4 minutes ago and input processing freezes twice more
- **THEN** Navpaky does not restart again before 10 minutes have passed since the last restart

#### Scenario: Restart turned off
- **WHEN** "Restart after a repeated freeze" is off and input processing freezes a second time within one hour
- **THEN** Navpaky records an Incident and keeps running without restarting

### Requirement: Elevated windows
When the foreground window belongs to a process with higher privileges than Navpaky, Navpaky SHALL make no Correction there and SHALL NOT treat the missing input as a failure.

#### Scenario: Administrator console
- **WHEN** the user types in a console running as administrator while Navpaky runs as a normal user
- **THEN** Navpaky makes no Correction and records no Incident

### Requirement: Suggestion list focus keeps the Word
While the user types the Keystrokes of a Word into a text control, a focus move inside the same window to an element that takes no text and is not a menu bar, menu, menu item, button or Password Field (such as a row of an autocomplete suggestion list) SHALL NOT end the Word, and the text control stays the Word's control (owner decision). Such a move that follows any other key or a click SHALL end the Word.

#### Scenario: Suggestion list opens while typing
- **WHEN** Space is a Trigger Key, the user types "ghbdtn" into an editor, its suggestion list takes focus after "g" while keys still reach the editor, and the user presses Space
- **THEN** the Word "ghbdtn" is evaluated, and focus coming back to the editor is not a focus change

#### Scenario: Navigation key, then a list
- **WHEN** the user types "ghb", presses Tab, and focus moves to a list row in the same window
- **THEN** the current Word is empty, and the keys typed next belong to the list row, not the editor

#### Scenario: Menu or another text control
- **WHEN** the user types "ghb" and focus moves to a menu item or to another text control in the same window
- **THEN** the current Word is empty

### Requirement: Input timing survives sleep
Navpaky SHALL measure the times of Keystrokes, clicks, focus changes and the session's last input on one clock that counts the same way as the times Windows reports for them, including the time the PC spent asleep or hibernated (design decision: the .NET 11 runtime clock leaves sleep out, Windows' input times do not).

#### Scenario: Hook watchdog after wake
- **WHEN** the PC wakes from sleep, the keyboard watchdog is on, and Windows stops delivering Keystrokes to Navpaky while the user keeps typing
- **THEN** Navpaky detects the drop and reattaches as it does before any sleep

#### Scenario: No false drop after wake
- **WHEN** the PC wakes from sleep and the hook keeps delivering Keystrokes
- **THEN** Navpaky does not report a dropped hook and records no Incident

#### Scenario: Focus change after wake
- **WHEN** the PC wakes from sleep and focus moves to another window just before a Keystroke
- **THEN** Navpaky handles them as it does before any sleep: a focus change Windows reported before the Keystroke counts at its own time, and a Keystroke whose focus change is reported later is not kept, since its focus is uncertain

### Requirement: The last Word is remembered briefly
So that the user can protect it on request (spec `word-learning`), Navpaky SHALL remember the last Word that ended, as it was typed, in the engine's memory only, for at most 2 minutes after it was typed (design decision). A mouse click or a focus change SHALL NOT forget it, because opening the quick panel causes both. Remembering it MUST NOT write it to a file, a log, the clipboard or a window; the opt-in word-analysis log (spec `statistics-and-diagnostics`) keeps its own rules.

#### Scenario: Opening the quick panel
- **WHEN** the user types "ntcn" and clicks the tray icon
- **THEN** the current Word is empty and "ntcn" is still the last Word

#### Scenario: Two minutes
- **WHEN** more than 2 minutes have passed since the user typed the last Word
- **THEN** no last Word is remembered

#### Scenario: Keys in the quick panel
- **WHEN** the user types "ntcn", opens the quick panel and moves through it with Tab and Space
- **THEN** "ntcn" is still the last Word

### Requirement: An uncertain last Word is forgotten
Navpaky SHALL forget the last Word as soon as it can no longer know that it is the last one: focus moved to a Password Field or to a window with higher privileges, a key was typed that Navpaky does not keep because the focus was unknown or not confirmed, input was lost, or a newer Word ended that cannot be read in one Layout.

#### Scenario: Password Field
- **WHEN** the user types "ntcn" and then moves to a password box
- **THEN** no last Word is remembered

#### Scenario: Newer Word in two Layouts
- **WHEN** the user types "ntcn" and Space, then a Word during which the Layout changes, and Space
- **THEN** no last Word is remembered, and "ntcn" is not offered in its place

### Requirement: Earlier Words are remembered only for the Hotkey
Only while the user has chosen "Fix the previous word", Navpaky SHALL remember the Words right before the caret on the current line: at most 10 including the last one, and for at most 10 seconds after the last key or the last press that corrected a Word (design decisions). They SHALL exist in the engine's memory only and MUST NOT be written to a file, a log or telemetry; the opt-in word-analysis log keeps its own rules.

#### Scenario: Default choice
- **WHEN** a repeated Hotkey undoes the Correction (default) and the user types several Words
- **THEN** no earlier Words are remembered

#### Scenario: Ten seconds
- **WHEN** 10 seconds have passed since the last key
- **THEN** no earlier Words are remembered, and the last Word can still be corrected

### Requirement: Earlier Words are forgotten when the text is uncertain
Navpaky SHALL forget all earlier Words when they may no longer stand right before the caret: a mouse click, a focus change or loss, a pause of more than 2 seconds between Keystrokes, Enter, Tab, a caret key, Delete, a Backspace beyond the current Word, a shortcut (except the Hotkey and an Undo), a Layout Switch by the user, input it lost, cannot keep or cannot read, a third Space in a row, and a replacement that was not applied. It MUST NOT keep any in a Password Field or an elevated window.

#### Scenario: Click
- **WHEN** the user types "ghbdtn vbh", clicks, types "yt" and performs the Hotkey twice
- **THEN** only "yt" is corrected

#### Scenario: Password Field
- **WHEN** the user types "ghbdtn " and moves to a password box
- **THEN** no earlier Words are remembered, and none are added there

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
When a Word ends by anything but Space, Enter or Tab while a dead key waits for the next character, Navpaky SHALL keep nothing of the next Word, because the application may still combine its first letter with that dead key. This SHALL also hold when the Word that ends is itself one Navpaky keeps nothing of.

#### Scenario: Pause after a dead key
- **WHEN** the current Layout is Spanish, the user presses the acute dead key, waits 3 seconds and types "este" and Space
- **THEN** Navpaky makes no Correction of that Word

#### Scenario: Two dead keys in a row left waiting
- **WHEN** the current Layout is Spanish and the user presses the acute dead key, clicks, types "x" and the acute dead key, clicks again, and types a Word
- **THEN** Navpaky keeps nothing of that Word

### Requirement: The Ctrl that Windows adds to AltGr is not a shortcut
The left Ctrl that Windows reports together with AltGr SHALL NOT end a Word, start one, or turn a letter into a shortcut, also when it is reported again because Navpaky sent held keys on.

#### Scenario: AltGr letter right after a Correction
- **WHEN** the user types a wrong-layout Word and Space, and at once a Word that begins with an AltGr letter
- **THEN** the next Word has all its Keystrokes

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
