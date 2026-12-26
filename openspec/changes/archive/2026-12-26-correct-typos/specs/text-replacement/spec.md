## MODIFIED Requirements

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
