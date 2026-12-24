## MODIFIED Requirements

### Requirement: A waiting dead key makes the next Word uncertain
When a Word ends by anything but Space, Enter or Tab while a dead key waits for the next character, Navpaky SHALL keep nothing of the next Word, because the application may still combine its first letter with that dead key. This SHALL also hold when the Word that ends is itself one Navpaky keeps nothing of.

#### Scenario: Pause after a dead key
- **WHEN** the current Layout is Spanish, the user presses the acute dead key, waits 3 seconds and types "este" and Space
- **THEN** Navpaky makes no Correction of that Word

#### Scenario: Two dead keys in a row left waiting
- **WHEN** the current Layout is Spanish and the user presses the acute dead key, clicks, types "x" and the acute dead key, clicks again, and types a Word
- **THEN** Navpaky keeps nothing of that Word
