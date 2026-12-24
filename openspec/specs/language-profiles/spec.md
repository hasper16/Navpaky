# language-profiles Specification

## Purpose
Defines the recognition data Navpaky holds for each Language, how that data is loaded and normalised, and which Languages are active given the user's installed Layouts.

## Requirements

### Requirement: Bundled Language Profiles
The app SHALL ship a Language Profile for English, Russian, Ukrainian, Belarusian, Bulgarian, Kazakh, Georgian, Armenian, Hebrew, Polish, Czech, Greek, German, Spanish, French, Italian, Portuguese, Turkish, Slovak, Hungarian, Romanian and Lithuanian. It SHALL read a profile when its Language becomes active, without network access, and SHALL NOT read the profile of a Language not active since Navpaky started, except as "English profile beside Latin letters" says.

#### Scenario: Start offline
- **WHEN** Navpaky starts on a machine with no network connection and English, Russian and Ukrainian Layouts
- **THEN** the English, Russian and Ukrainian Language Profiles are loaded

#### Scenario: Languages the user does not type
- **WHEN** the user has only English (US) and Kazakh Layouts installed
- **THEN** the English and Kazakh Language Profiles are read and no other

### Requirement: English profile beside Latin letters
Navpaky SHALL read the English Language Profile as soon as a Language with Latin letters is active, whether or not an English Layout is installed (owner decision: English words are typed in every Latin Layout).

#### Scenario: No English Layout
- **WHEN** the user has only Polish (Programmers) and Ukrainian Layouts installed
- **THEN** the Polish, Ukrainian and English Language Profiles are read, and English is no target of a Correction

### Requirement: Language Profile content
Each Language Profile SHALL contain: a Language code and display name, a list of common words ordered by frequency, the complete set of valid one-letter and two-letter words, relative frequencies of letter pairs and letter triples, and the Windows Layout ids that type the Language.

#### Scenario: Short-word lists
- **WHEN** the Russian Language Profile is loaded
- **THEN** "я" is a valid one-letter word and "не" is a valid two-letter word

#### Scenario: Layout ids
- **WHEN** the Ukrainian Language Profile is loaded
- **THEN** it lists the Layout ids for "Ukrainian" and "Ukrainian (Enhanced)"

### Requirement: Active Languages follow installed Layouts
A Language SHALL be active only while at least one of its Layouts is installed for the current user. Words SHALL only be evaluated between active Languages.

#### Scenario: Ukrainian layout not installed
- **WHEN** the user has only English (US) and Russian Layouts installed
- **THEN** English and Russian are active and Ukrainian is inactive

#### Scenario: Layout added while running
- **WHEN** the user installs a Ukrainian Layout while Navpaky is running
- **THEN** Ukrainian becomes active without restarting Navpaky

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

### Requirement: Normalised word lookup
Word lookup SHALL ignore letter case, SHALL treat "ё" as "е" and Bulgarian "ѝ" as "и", SHALL treat the apostrophe variants `'`, `’`, `ʼ` and Hebrew `׳` as the same character, SHALL treat Armenian "և", "եւ" and "եվ" as the same, and SHALL ignore the Armenian marks `՞`, `՛` and `՜` inside a word.

#### Scenario: Case and ё
- **WHEN** the Word "ЕЩЁ" is looked up in the Russian Language Profile
- **THEN** it matches the common word "еще"

#### Scenario: Ukrainian apostrophe
- **WHEN** the Word "п’ять" (typographic apostrophe) is looked up in the Ukrainian Language Profile
- **THEN** it matches "п'ять"

#### Scenario: Armenian question mark inside a word
- **WHEN** the Word "ինչո՞ւ" is looked up in the Armenian Language Profile
- **THEN** it matches "ինչու"

#### Scenario: Armenian capitals
- **WHEN** the Word "ԵՐԵՎԱՆ" is looked up in the Armenian Language Profile
- **THEN** it matches "Երևան"

### Requirement: Invalid profile does not stop the app
If a Language Profile cannot be read or fails validation when its Language becomes active, the app MUST record an Incident, skip that Language, and continue with the remaining Languages.

#### Scenario: Corrupt profile
- **WHEN** the user has English, Russian and Ukrainian Layouts installed
- **AND** the Ukrainian Language Profile is corrupt
- **THEN** Navpaky starts with English and Russian active
- **AND** an Incident names the Ukrainian Language Profile

### Requirement: Reproducible profile generation
The profile generator SHALL produce byte-identical Language Profiles from the same source lists and settings. Contributors SHALL record each source file with its origin and licence in a sources record, and the generator SHALL check that the record names every source file.

#### Scenario: Rebuild
- **WHEN** the generator runs twice on the same inputs
- **THEN** both outputs are byte-identical

#### Scenario: Source record
- **WHEN** the generator finishes
- **THEN** the sources record names every input file it read

#### Scenario: Unlisted source
- **WHEN** a file in the sources folder, other than the sources record itself, is missing from the sources record
- **THEN** the generator stops without writing any Language Profile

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
