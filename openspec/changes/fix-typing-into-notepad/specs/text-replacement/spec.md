# text-replacement Delta

## ADDED Requirements

### Requirement: Typed text arrives complete and in order
The text Navpaky types for a Correction, an Undo or a converted selection SHALL arrive in the application complete and in order, also in an application that loses or changes text typed in one burst, such as Notepad. Navpaky SHALL type more slowly there where that is needed, and only there (design decision). A single Word without a space SHALL NOT be typed more slowly. When a click or a focus change stops the typing half-way, Navpaky SHALL type nothing more, and the text MAY stay incomplete.

#### Scenario: Going back over three Words in Notepad
- **WHEN** "Fix the previous word" is chosen, the user types "ghbdtn yt vbh" in Notepad with English (US) and presses the Hotkey three times
- **THEN** Notepad shows "ghbdtn yt мир", then "ghbdtn не мир", then "привет не мир"

#### Scenario: Undo in Notepad
- **WHEN** an Auto Correction changed a Word and its Space in Notepad and the user presses Ctrl+Z within the Undo Window
- **THEN** Notepad shows the Word as typed, its last letter included, followed by one space

#### Scenario: Converted selection in Notepad
- **WHEN** "ghbdtn yt vbh" is selected in Notepad and the user presses the Hotkey
- **THEN** Notepad shows "привет не мир"

#### Scenario: Layout Switch after the text
- **WHEN** Navpaky types a text with a space into Notepad and then switches the Layout
- **THEN** every character of the text shows as Navpaky sent it, the last one included

#### Scenario: Keys typed during a slow replacement
- **WHEN** the user presses "f" while Navpaky types a text with spaces into Notepad
- **THEN** "f" appears after the whole text

#### Scenario: Click during a slow replacement
- **WHEN** the user clicks elsewhere while Navpaky types a text with spaces into Notepad
- **THEN** Navpaky types nothing more

#### Scenario: Long selection is not a freeze
- **WHEN** the user keeps typing while Navpaky types a converted selection of 500 characters into Notepad
- **THEN** Navpaky records no freeze and does not restart
