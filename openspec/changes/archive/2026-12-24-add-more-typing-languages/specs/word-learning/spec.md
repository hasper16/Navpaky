## ADDED Requirements

### Requirement: Rare words learned from Manual Correction
When the user manually corrects a Word to a rare word of the target Language that Auto Correction would only defer for being rare (spec `wrong-layout-detection`, "Stricter rules between same-script Layouts"), Navpaky SHALL add that word as a Learned Word of that Language (owner decision).

#### Scenario: Rare word that would wait
- **WHEN** Russian, Ukrainian and Belarusian are active, a Word typed in the Russian Layout would be deferred because its Ukrainian Rendering is a rare word, and the user corrects it to that word with the Hotkey
- **THEN** the word becomes a Learned Word of Ukrainian
- **AND** the next time Auto Correction corrects it at once

#### Scenario: Common word
- **WHEN** the user manually corrects "ghbdtn" to "привет", which is a common word of Russian
- **THEN** no word is learned

#### Scenario: Undone
- **WHEN** the user undoes the Manual Correction that taught a rare word
- **THEN** it is no longer a Learned Word, and the next time it is deferred again unless the typed text is protected

## MODIFIED Requirements

### Requirement: Learned Words from Manual Correction
When the user manually corrects a Word whose new Rendering is not a word of the target Language, Navpaky SHALL add that Rendering as a Learned Word of that Language. A Correction to a Learned Word SHALL count as a use of it, also when the Language Profile has the word. A Learned Word SHALL count as a common word of its Language in later Decisions.

#### Scenario: New slang word
- **WHEN** the user manually corrects "rhby;" to "кринж" and "кринж" is not in the Russian Language Profile
- **THEN** "кринж" becomes a Learned Word of Russian
- **AND** the next time "rhby;" is typed in English (US), Auto Correction corrects it to "кринж"
