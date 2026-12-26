## ADDED Requirements

### Requirement: Typo switches in Settings
The Correction section SHALL offer a switch for each kind of Typo Correction in a card of its own under the Auto Correction card, all off by default. The neighbouring key and "е/и" SHALL be marked experimental. Each switch SHALL be usable with the keyboard and SHALL have its name for screen readers. A settings file with any choice SHALL stay readable by version 1.0.0.

#### Scenario: Turn a kind on
- **WHEN** the user turns on "Swapped letters"
- **THEN** the next such typo is corrected, without a restart

#### Scenario: Back to version 1.0.0
- **WHEN** the user turned all kinds on and then starts version 1.0.0 with the same settings
- **THEN** version 1.0.0 keeps every setting it knows and corrects no typos

### Requirement: Honest text beside the typo switches
The card SHALL say that typos are corrected only after Space or Tab, after a common word and while Auto Correction is on, that "е/и" is not corrected in the last two letters, that a typo of another sort can become another word, and that Ctrl+Z brings the typed word back and makes it a Protected Word.

#### Scenario: Read before turning on
- **WHEN** the user opens the Correction section in any interface language
- **THEN** all of this can be read in full, before any switch is turned on
