## ADDED Requirements

### Requirement: Store badge in release notes
The release notes of every tag release SHALL begin with Microsoft's official "Get it from Microsoft" badge image, with the alt text `Get it from Microsoft`, linked to the Navpaky Store listing `https://apps.microsoft.com/detail/9PNPWHJKJ4CT`, above the downloads list. The badge SHALL NOT change the rest of the notes (owner request, 2026-12-21).

#### Scenario: Badge on top of the notes
- **WHEN** a version tag is released
- **THEN** the first lines of the release notes show the badge linked to `https://apps.microsoft.com/detail/9PNPWHJKJ4CT`
- **AND** the downloads list, the SmartScreen note and the SHA-256 table follow as before
