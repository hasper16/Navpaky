## ADDED Requirements

### Requirement: Typo Corrections follow Auto Correction
A Typo Correction (spec `typo-correction`) SHALL happen only where and when an Auto Correction could: not while Auto Correction is off or paused, in an Excluded App, in a Password Field, in a window with higher privileges, after Navpaky paused itself, or in a Word during which the user switched Layout while "Don't correct after I switch Layout" is on (owner decision).

#### Scenario: Auto Correction off
- **WHEN** Auto Correction is off, swapped letters are on and the user types "the wrold" and Space
- **THEN** the text stays "the wrold "

#### Scenario: Excluded App
- **WHEN** swapped letters are on and the user types "the wrold" and Space in an Excluded App
- **THEN** the text stays "the wrold "
