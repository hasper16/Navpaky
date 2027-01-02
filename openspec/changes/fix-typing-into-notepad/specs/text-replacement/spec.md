# text-replacement Delta

## ADDED Requirements

### Requirement: Typed text arrives complete and in order
The text Navpaky types for a Correction, an Undo or a converted selection SHALL arrive in the application complete and in order, also in an application that loses or changes text typed in one burst, such as Notepad. Navpaky SHALL type more slowly there where that is needed, and only there (design decision). When a click or a focus change stops the typing half-way, Navpaky SHALL type nothing more, and the text MAY stay incomplete.

#### Scenario: Going back over three Words in Notepad
- **WHEN** "Fix the previous word" is chosen, the user types "ghbdtn yt vbh" in Notepad with English (US) and presses the Hotkey three times
- **THEN** Notepad shows "ghbdtn yt мир", then "ghbdtn не мир", then "привет не мир"

#### Scenario: Undo in Notepad
- **WHEN** an Auto Correction changed a Word and its Space in Notepad and the user presses Ctrl+Z within the Undo Window
- **THEN** Notepad shows the Word as typed, its last letter included, followed by one space

#### Scenario: Undo in Notepad after a Correction triggered by Tab
- **WHEN** an Auto Correction triggered by Tab changed a Word in Notepad and the user presses Ctrl+Z within the Undo Window
- **THEN** Notepad shows the Word as typed, its last letter included, followed by one tab

#### Scenario: Undo in Notepad after the Hotkey on a Word without a space
- **WHEN** the user types "ghbdtn" in Notepad, presses the Hotkey and then Ctrl+Z within the Undo Window
- **THEN** Notepad shows "привет" after the Hotkey and "ghbdtn" after Ctrl+Z

#### Scenario: Converted selection in Notepad
- **WHEN** "ghbdtn yt vbh" is selected in Notepad and the user presses the Hotkey
- **THEN** Notepad shows "привет не мир"

#### Scenario: Layout Switch after the text
- **WHEN** Navpaky types a text into Notepad and then switches the Layout
- **THEN** every character of the text shows as Navpaky sent it, the last one included

#### Scenario: Keys typed during a slow replacement
- **WHEN** the user presses "f" while Navpaky types a text into Notepad
- **THEN** "f" appears after the whole text

#### Scenario: Click during a slow replacement
- **WHEN** the user clicks elsewhere while Navpaky types a text into Notepad
- **THEN** Navpaky types nothing more

#### Scenario: Long selection is not a freeze
- **WHEN** the user keeps typing while Navpaky types a converted selection of 500 characters into Notepad
- **THEN** Navpaky records no freeze and does not restart

## MODIFIED Requirements

### Requirement: Undo within 5 seconds
If the user presses Ctrl+Z within the Undo Window (5 seconds, as in the original) of a Correction not triggered by Enter, and before any other key, click or focus change, Navpaky SHALL restore the text as originally typed and, except after a Correction of an earlier Word or a Typo Correction, the previous Layout, and SHALL NOT pass that Ctrl+Z to the application. The Undo Window SHALL start when the corrected text is completely typed (design decision).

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

#### Scenario: Text that takes long to type
- **WHEN** Navpaky needs 8 seconds to type a converted selection and the user presses Ctrl+Z 2 seconds after its last letter
- **THEN** the selection reads as typed again and the previous Layout is current

### Requirement: Stopped Undo of a step
When a click or a focus change stops any Undo half-way, Navpaky SHALL type nothing more and SHALL NOT pass the Ctrl+Z on, because it could reach another window. The next Ctrl+Z SHALL go to the application.

#### Scenario: Another window during the Undo
- **WHEN** another window gets the focus while Navpaky types the text after the Word again
- **THEN** neither the rest of the text nor the Ctrl+Z reaches that window

#### Scenario: Another window during the Undo of one Word in Notepad
- **WHEN** Navpaky types "ghbdtn" again after Ctrl+Z in Notepad and another window comes to the front before the last letter
- **THEN** neither the rest of the Word nor the Ctrl+Z reaches that window
- **AND** the next Ctrl+Z goes to the window that is then in front
