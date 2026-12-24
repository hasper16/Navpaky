## ADDED Requirements

### Requirement: Letters compared by their Language
Word lookup SHALL follow the letters of the Language: in Turkish "I" is the capital of "ı" and "İ" of "i"; in Greek "ς" is "σ" and the accents (tonos, dialytika) are ignored; in German "ß" is "ss"; in French "œ" and "æ" are "oe" and "ae"; in Romanian "ş" and "ţ" are "ș" and "ț". Every other accent, beyond the rules of "Normalised word lookup", SHALL make a different letter, and Navpaky SHALL NOT add an accent the user did not type.

#### Scenario: Turkish capitals
- **WHEN** the Word "IŞIK" is looked up in the Turkish Language Profile
- **THEN** it matches "ışık"

#### Scenario: Greek capitals
- **WHEN** the Word "ΛΟΓΟΣ" is looked up in the Greek Language Profile
- **THEN** it matches "λόγος"

#### Scenario: Swiss spelling
- **WHEN** the Word "strasse" is looked up in the German Language Profile
- **THEN** it matches "Straße"

#### Scenario: Old Romanian Layout
- **WHEN** the Word "mulţumesc", typed in Romanian (Legacy), is looked up in the Romanian Language Profile
- **THEN** it matches "mulțumesc"

#### Scenario: Accent left out
- **WHEN** the user types "manana" in the Spanish Layout, meaning "mañana"
- **THEN** Navpaky keeps it as typed

### Requirement: English profile beside Latin letters
Navpaky SHALL read the English Language Profile as soon as a Language with Latin letters is active, whether or not an English Layout is installed (owner decision: English words are typed in every Latin Layout).

#### Scenario: No English Layout
- **WHEN** the user has only Polish (Programmers) and Ukrainian Layouts installed
- **THEN** the Polish, Ukrainian and English Language Profiles are read, and English is no target of a Correction

## MODIFIED Requirements

### Requirement: Bundled Language Profiles
The app SHALL ship a Language Profile for English, Russian, Ukrainian, Belarusian, Bulgarian, Kazakh, Georgian, Armenian, Hebrew, Polish, Czech, Greek, German, Spanish, French, Italian, Portuguese, Turkish, Slovak, Hungarian, Romanian and Lithuanian. It SHALL read a profile when its Language becomes active, without network access, and SHALL NOT read the profile of a Language not active since Navpaky started, except as "English profile beside Latin letters" says.

#### Scenario: Start offline
- **WHEN** Navpaky starts on a machine with no network connection and English, Russian and Ukrainian Layouts
- **THEN** the English, Russian and Ukrainian Language Profiles are loaded

#### Scenario: Languages the user does not type
- **WHEN** the user has only English (US) and Kazakh Layouts installed
- **THEN** the English and Kazakh Language Profiles are read and no other

### Requirement: Layouts without a Language Profile are left alone
A Layout of a language without a Language Profile SHALL NOT be a source or target of a Correction. The same SHALL hold for a Layout that types fewer than half of the letters of its Language, letters typed with AltGr or a dead key included (design decision).

#### Scenario: Unsupported layout
- **WHEN** the active Layout is Icelandic and Icelandic has no Language Profile
- **THEN** Navpaky makes no Correction from or to the Icelandic Layout

#### Scenario: Latin Layout of a Cyrillic Language
- **WHEN** English (US) and Bulgarian (Latin) are installed and the user types "hello" in Bulgarian (Latin)
- **THEN** Navpaky makes no Correction

#### Scenario: Historical alphabets
- **WHEN** the active Layout is Georgian (Old Alphabets)
- **THEN** Navpaky makes no Correction from or to that Layout

#### Scenario: Letters on dead keys
- **WHEN** English (US) and Russian - Mnemonic, which types many letters with dead keys, are installed
- **THEN** Russian - Mnemonic can be a source and a target of a Correction
