# Spec Delta

## MODIFIED Requirements

### Requirement: Launch splash
On every start that becomes the running instance, including the start at sign-in (owner decision), Navpaky SHALL show a splash; a second launch that hands over to the running instance and exits shows none. The splash is centred on the primary screen for about three seconds (design decision): a small card where a caret types "Navpaky" marked as wrong, the word turns into the greeting in the UI language (such as "Привіт" for Ukrainian and "Hello" for English) marked as corrected, a pill with the Language code appears in the card's corner, and the card fades out.

#### Scenario: Ukrainian interface
- **WHEN** the UI language is Ukrainian and Navpaky starts
- **THEN** the splash types "Navpaky", which turns into "Привіт" with a "UK" pill, and fades out after about three seconds

#### Scenario: Second launch
- **WHEN** Navpaky is running and the user starts it again
- **THEN** the second process exits as the single-instance requirement says and shows no splash

#### Scenario: Greek interface
- **WHEN** the UI language is Greek and Navpaky starts
- **THEN** the word turns into the Greek greeting, whole and in one typeface, with an "EL" pill
