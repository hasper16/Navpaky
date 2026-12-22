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

### Requirement: Launch splash stays out of the way
The splash SHALL NOT take focus, SHALL let clicks pass through, SHALL have no taskbar button and SHALL NOT delay the tray icon or Auto Correction. When Windows animations are turned off, it SHALL show the greeting without motion and then disappear. The splash SHALL disappear on time even when its fade never finishes on screen, so it never stays on top of other windows.

#### Scenario: Typing during the splash
- **WHEN** the user is typing in another window while the splash is shown
- **THEN** the keystrokes reach that window and the splash does not take focus

#### Scenario: Animations off
- **WHEN** Windows animation effects are off and Navpaky starts
- **THEN** the splash shows the greeting in the interface language without the typing motion and disappears

#### Scenario: Fade stalls
- **WHEN** the splash has started to fade and the fade never reaches its end, as when the window stops being drawn right after sign-in
- **THEN** the splash window still closes when the fade time is up
