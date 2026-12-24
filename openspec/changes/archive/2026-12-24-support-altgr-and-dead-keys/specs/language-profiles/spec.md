# language-profiles

## MODIFIED Requirements

### Requirement: Layouts without a Language Profile are left alone
A Layout of a language without a Language Profile SHALL NOT be a source or target of a Correction. The same SHALL hold for a Layout that types fewer than half of the letters of its Language, letters typed with AltGr or a dead key included (design decision).

#### Scenario: Unsupported layout
- **WHEN** the active Layout is German and German has no Language Profile
- **THEN** Navpaky makes no Correction from or to the German Layout

#### Scenario: Latin Layout of a Cyrillic Language
- **WHEN** English (US) and Bulgarian (Latin) are installed and the user types "hello" in Bulgarian (Latin)
- **THEN** Navpaky makes no Correction

#### Scenario: Historical alphabets
- **WHEN** the active Layout is Georgian (Old Alphabets)
- **THEN** Navpaky makes no Correction from or to that Layout

#### Scenario: Letters on dead keys
- **WHEN** English (US) and Russian - Mnemonic, which types many letters with dead keys, are installed
- **THEN** Russian - Mnemonic can be a source and a target of a Correction
