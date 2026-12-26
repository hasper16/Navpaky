# text-replacement Specification

## Purpose
Defines how a Correction changes the text on screen, keeps the user's keys in order, avoids damaging text Navpaky has lost track of, and can be undone.

## Requirements

### Requirement: Replace the Word with its Rendering
A Correction SHALL replace exactly the characters of the corrected Word(s) with the target Rendering and then switch to the target Layout, except for an earlier Word (spec `manual-correction`, "Layout while going back") and a Typo Correction (spec `typo-correction`). In a window where typed text is not known to arrive, a Correction MUST leave the Word untouched rather than erase it.

#### Scenario: Single Word
- **WHEN** a Correction changes "ghbdtn" to "привет" in Notepad
- **THEN** Notepad shows "привет" where "ghbdtn" was
- **AND** the current Layout is Russian

#### Scenario: Deferred run
- **WHEN** a Correction covers "yt pyf." with target "не знаю"
- **THEN** the text shows "не знаю" where "yt pyf." was

#### Scenario: Console
- **WHEN** a Correction changes "ghbdtn" to "привет" at a command prompt in Windows Terminal or a classic console window
- **THEN** the prompt line shows "привет" where "ghbdtn" was, followed by the Space

#### Scenario: Window that does not take typed text
- **WHEN** a Correction would apply in a window where typed text is not known to arrive
- **THEN** Navpaky erases nothing and leaves the Word as typed

### Requirement: Key order is preserved
The Trigger Key that caused a Correction, and any keys the user presses while the Correction is being applied, SHALL reach the application after the corrected text and in the order they were pressed. This holds for a replacement typed in several parts too: keys pressed between the parts are held until the last part is typed (owner decision in add-final-acceptance).

#### Scenario: Space after correction
- **WHEN** the user types "ghbdtn" followed by Space
- **THEN** the text reads "привет " with the space after the corrected word

#### Scenario: Enter in a chat box
- **WHEN** the user types "ghbdtn" followed by Enter in a chat box where Enter sends the message
- **THEN** the sent message reads "привет"

#### Scenario: Fast typing during a Correction
- **WHEN** the user keeps typing "rfr" while a Correction is being applied
- **THEN** "rfr" appears after the corrected text, in order

#### Scenario: Typing during a replacement in several parts
- **WHEN** a replacement that contains spaces is typed in parts and the user presses "f" while it pauses between two parts
- **THEN** "f" appears after the whole replacement, not inside it

### Requirement: Clipboard is never used
A Correction or Undo MUST NOT read or change the clipboard.

#### Scenario: Clipboard preserved
- **WHEN** the clipboard holds "secret" and a Correction happens
- **THEN** the clipboard still holds "secret"

### Requirement: Verified replacement
When the focused control exposes its text, Navpaky SHALL check that the text immediately before the caret equals the Word's current Rendering before changing it. When the text shows the Word changed (the Word sits just before the caret with other characters attached after it, as an autocomplete leaves it), the Correction MUST be cancelled, the text left untouched, and the cancellation recorded. Verified replacement SHALL be on by default and can be turned off in settings.

#### Scenario: Matching text
- **WHEN** the focused editor exposes its text and it ends with "ghbdtn" before the caret
- **THEN** the Correction proceeds

#### Scenario: Autocomplete changed the text
- **WHEN** an editor auto-completed "ghbdtn" to "ghbdtnxyz" before the caret
- **THEN** Navpaky makes no change and records a cancelled Correction

#### Scenario: Control does not expose text
- **WHEN** the focused control does not expose its text and the Word is right before the caret
- **THEN** Navpaky replaces the Word by erasing and retyping it

### Requirement: Unreliable text readback
When the text a control returns before the caret ends with the Word but is longer than asked, Navpaky SHALL replace a Word right before the caret by retyping, never by selecting. When an app twice returns text that shows no Word at the caret, Navpaky SHALL cancel those Corrections and then retype such a Word without the check in that app until Navpaky restarts (design decision; the original also falls back to retyping where its in-place path does not work).

#### Scenario: Control returns more than the Word
- **WHEN** the focused control returns "x ghbdtn" when asked for the text just before the caret, which ends with "ghbdtn"
- **THEN** Navpaky replaces the Word by erasing and retyping it, never by selecting

#### Scenario: App whose text readback is unreliable
- **WHEN** an editor twice returns text before the caret that shows no Word at the caret
- **THEN** those two Corrections are cancelled
- **AND** later Corrections in that app replace a Word right before the caret by erasing and retyping it, without the check, until Navpaky restarts

#### Scenario: Same Word earlier on the line
- **WHEN** "ghbdtn" was typed earlier on the line and the editor returns text before the caret in which that earlier copy is the only "ghbdtn"
- **THEN** the read counts as showing no Word at the caret

### Requirement: Undo within 5 seconds
If the user presses Ctrl+Z within the Undo Window (5 seconds, as in the original) of a Correction not triggered by Enter, and before any other key, click or focus change, Navpaky SHALL restore the text as originally typed and, except after a Correction of an earlier Word or a Typo Correction, the previous Layout, and SHALL NOT pass that Ctrl+Z to the application.

#### Scenario: Immediate undo
- **WHEN** a Correction changed "ghbdtn " to "привет " and the user presses Ctrl+Z 2 seconds later
- **THEN** the text reads "ghbdtn " again and the Layout is English (US)

#### Scenario: Undo window passed
- **WHEN** the user presses Ctrl+Z 6 seconds after a Correction
- **THEN** Ctrl+Z goes to the application unchanged

#### Scenario: Correction triggered by Enter
- **WHEN** a Correction was triggered by Enter and the user presses Ctrl+Z within 5 seconds
- **THEN** Ctrl+Z goes to the application unchanged, because the line may already have been submitted

#### Scenario: Other typing in between
- **WHEN** after a Correction the user types another letter and then presses Ctrl+Z
- **THEN** Ctrl+Z goes to the application unchanged

#### Scenario: Typo Correction
- **WHEN** a Typo Correction changed "wrold " to "world " and the user presses Ctrl+Z 2 seconds later
- **THEN** the text reads "wrold " again and the Layout does not change

### Requirement: Undo is reported
Each Undo SHALL be reported to the learning and statistics features with the original Word and the Rendering it was corrected to.

#### Scenario: Undo recorded
- **WHEN** the user undoes the Correction "ghbdtn" → "привет"
- **THEN** an Undo of "ghbdtn"/"привет" is recorded

### Requirement: Text after an earlier Word stays
When Navpaky corrects a Word that has text between it and the caret, or undoes that Correction, the text after the Word, spaces included, SHALL read exactly as before, and the caret SHALL be after it.

#### Scenario: Two spaces after the Word
- **WHEN** the text before the caret is "ghbdtn  мир" and Navpaky corrects "ghbdtn"
- **THEN** the text reads "привет  мир" with the caret at its end

### Requirement: Earlier Words need a matching read
Navpaky SHALL correct a Word that has text after it, or undo that Correction, only after reading the text before the caret and finding it as expected, also when Verified replacement is turned off and in an app whose text readback was found unreliable. When it cannot read exactly that much text, nothing SHALL change. When the text differs, nothing SHALL change, the cancellation SHALL be recorded, and it SHALL NOT count towards treating the app's readback as unreliable.

#### Scenario: The app changed a Word in between
- **WHEN** Navpaky expects "ghbdtn abc мир" before the caret and the editor turned it into "ghbdtn Abc мир"
- **THEN** nothing changes and later Corrections in that app are still checked

#### Scenario: Check turned off
- **WHEN** Verified replacement is off and the user goes back to an earlier Word
- **THEN** the text is read all the same, and changed only when it matches

### Requirement: Undo of the latest step
After the Hotkey corrected several Words one after the other, Ctrl+Z SHALL undo the latest of these Corrections only, under the conditions of "Undo within 5 seconds". A Hotkey press that changed nothing counts as another key. Navpaky SHALL forget how to undo a Correction of an earlier Word together with the earlier Words, so also when the user switches Layout.

#### Scenario: Two steps, one Ctrl+Z
- **WHEN** the user corrected "vbh" and then the earlier "ghbdtn", and presses Ctrl+Z within 5 seconds
- **THEN** the text reads "ghbdtn мир" and the Layout is Russian

### Requirement: Stopped Undo of a step
When a click or a focus change stops the Undo of a Correction of an earlier Word half-way, Navpaky SHALL type nothing more and SHALL NOT pass the Ctrl+Z on, because it could reach another window.

#### Scenario: Another window during the Undo
- **WHEN** another window gets the focus while Navpaky types the text after the Word again
- **THEN** neither the rest of the text nor the Ctrl+Z reaches that window

### Requirement: Text read for a check is forgotten
Navpaky SHALL forget the text it read from an application to check a replacement, and the text it expected there, once the replacement is done and a difference, if any, is recorded without either text.

#### Scenario: Step back that matched
- **WHEN** Navpaky read the text before the caret and corrected an earlier Word
- **THEN** it keeps no copy of the text it read

### Requirement: No replacement while a dead key waits
Navpaky SHALL NOT change text by an Auto Correction or by a Manual Correction of a Word while the last Keystroke of the current Word is a dead key that still waits for the next character. Enter or Tab SHALL then end the Word without a Correction, and the Hotkey SHALL only perform a Layout Switch. A Space completes the accent and goes to the application as usual.

#### Scenario: Enter after a dead key
- **WHEN** the current Layout is Spanish, a wrong-layout Word ends with a dead key and the user presses Enter
- **THEN** no text changes, and the application receives the Enter

#### Scenario: Space after a dead key
- **WHEN** the current Layout is Spanish, a wrong-layout Word ends with a dead key and the user presses Space twice
- **THEN** the first Space shows the accent, and the second ends the Word without an Auto Correction

#### Scenario: Hotkey after the accent is complete
- **WHEN** the current Layout is Spanish, a wrong-layout Word ends with a dead key and the user presses Space once and then the Hotkey
- **THEN** Navpaky corrects the Word, accent included

### Requirement: Erasing counts characters, not keys
A replacement SHALL erase as many characters as the Word shows on screen, also where two Keystrokes typed one character. An Undo SHALL restore the text as it was shown.

#### Scenario: Word with a combined character
- **WHEN** a Correction replaces a Word of five Keystrokes that shows four characters
- **THEN** four characters are erased, and Undo brings the same four back
