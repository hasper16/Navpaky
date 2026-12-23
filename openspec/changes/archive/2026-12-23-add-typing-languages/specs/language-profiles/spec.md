## MODIFIED Requirements

### Requirement: Bundled Language Profiles
The app SHALL ship a Language Profile for English, Russian, Ukrainian, Belarusian, Bulgarian, Kazakh, Georgian, Armenian and Hebrew. It SHALL read a Language Profile when its Language becomes active, without network access, and SHALL NOT read the profile of a Language that has not been active since Navpaky started.

#### Scenario: Start offline
- **WHEN** Navpaky starts on a machine with no network connection and English, Russian and Ukrainian Layouts
- **THEN** the English, Russian and Ukrainian Language Profiles are loaded

#### Scenario: Languages the user does not type
- **WHEN** the user has only English (US) and Kazakh Layouts installed
- **THEN** the English and Kazakh Language Profiles are read and no other

### Requirement: Layouts without a Language Profile are left alone
A Layout of a language without a Language Profile SHALL NOT be a source or target of a Correction. The same SHALL hold for a Layout that types fewer than half of the letters of its Language without AltGr or a dead key (design decision).

#### Scenario: Unsupported layout
- **WHEN** the active Layout is German and German has no Language Profile
- **THEN** Navpaky makes no Correction from or to the German Layout

#### Scenario: Latin Layout of a Cyrillic Language
- **WHEN** English (US) and Bulgarian (Latin) are installed and the user types "hello" in Bulgarian (Latin)
- **THEN** Navpaky makes no Correction

#### Scenario: Historical alphabets
- **WHEN** the active Layout is Georgian (Old Alphabets)
- **THEN** Navpaky makes no Correction from or to that Layout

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
