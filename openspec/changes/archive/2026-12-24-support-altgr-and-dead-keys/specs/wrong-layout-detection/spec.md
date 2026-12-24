# wrong-layout-detection

## MODIFIED Requirements

### Requirement: Render the Word in every active Layout
For a finished Word, Navpaky SHALL compute its Rendering in each Layout of an active Language (except as stated under "Layouts without a Rendering of a Word") from the recorded Keystrokes and their Shift, AltGr and Caps Lock state.

#### Scenario: Cyrillic from Latin keystrokes
- **WHEN** the user types the keys for "ghbdtn" in English (US) and Russian is active
- **THEN** the Russian Rendering is "привет"

#### Scenario: Punctuation keys that are letters elsewhere
- **WHEN** the user types ",tp" in English (US) and Russian is active
- **THEN** the Russian Rendering is "без"

#### Scenario: Caps Lock text
- **WHEN** the user types the key "2" with Caps Lock on
- **THEN** the Czech Rendering is "Ě"

## ADDED Requirements

### Requirement: Dead keys in a Rendering
A dead key SHALL be combined with the character after it as that Layout does; when the two do not combine, the Rendering has the accent and the character, also when that character is the accent of another dead key. A dead key at the end of the Word SHALL be rendered as the character it gives with Space, usually its accent, except in the current Layout, where it is not on screen yet: that Word SHALL be kept.

#### Scenario: Dead key of the other Layout
- **WHEN** the user types "caf'e" in English (US)
- **THEN** the Spanish Rendering is "café"

#### Scenario: Dead key of the current Layout
- **WHEN** the user types the keys d, o, n, apostrophe, t in the Spanish Layout, which shows "don´t"
- **THEN** the English (US) Rendering is "don't"

### Requirement: Layouts without a Rendering of a Word
A Word SHALL have no Rendering in a Layout where one of its Keystrokes types nothing with AltGr, types a combining or invisible mark with AltGr, or is a dead key whose combinations Navpaky does not know.

#### Scenario: Word with AltGr
- **WHEN** the user types "są" in Polish (Programmers)
- **THEN** the Word has no English (US) Rendering and is not corrected to English

### Requirement: Words joined by a dead key
When a Space completed a dead key in the current Layout, the Word goes on, and its Rendering in another Layout can hold several words separated by spaces. Navpaky SHALL score such a Rendering word by word: it SHALL count as a word only when every part is one, and as plausible only when every part is (design decision).

#### Scenario: Ukrainian typed in the Spanish Layout
- **WHEN** the current Layout is Spanish, Ukrainian is active, and the user types the keys of "всіх привіт" and Space, where the Space after "всіх" only completes a dead key
- **THEN** the Decision is to correct the text to "всіх привіт"

### Requirement: The look of code is compared key by key
Where a character of the typed text looks like code, Navpaky SHALL compare it with what the same Keystroke types in the other Layout, also when dead keys make the two Renderings differ in length.

#### Scenario: Digit key and dead key in one Word
- **WHEN** the current Layout is English (US) and a Word has a digit key and a dead key of the other Layout, whose Rendering there is a common word with letters in both places
- **THEN** the digit does not make Navpaky keep the Word
