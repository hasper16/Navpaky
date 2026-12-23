## ADDED Requirements

### Requirement: Word lists shared with other versions
Navpaky SHALL save and export the word lists so that version 1.0.0 reads every Protected Word and every Learned Word of English, Russian and Ukrainian from them, whatever other Languages have Learned Words. When a stored list holds a Learned Word of a Language this version does not know, Navpaky SHALL leave out that word alone.

#### Scenario: Back to version 1.0.0
- **WHEN** the lists hold Protected Words, a Russian Learned Word and a Georgian Learned Word, and the user goes back to version 1.0.0
- **THEN** version 1.0.0 starts with the Protected Words and the Russian Learned Word, and its settings are unchanged

#### Scenario: Learned Word of a later version
- **WHEN** the stored lists hold a Learned Word of a Language this version does not know
- **THEN** every other word is loaded
