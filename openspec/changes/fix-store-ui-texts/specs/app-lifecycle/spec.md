## MODIFIED Requirements

### Requirement: Launch splash stays out of the way
The splash SHALL NOT take focus, SHALL let clicks pass through, SHALL have no taskbar button and SHALL NOT delay the tray icon or Auto Correction. When Windows animations are turned off, it SHALL show the greeting without motion and then disappear. The splash SHALL disappear on time even when its fade never finishes on screen, so it never stays on top of other windows.

#### Scenario: Typing during the splash
- **WHEN** the user is typing in another window while the splash is shown
- **THEN** the keystrokes reach that window and the splash does not take focus

#### Scenario: Animations off
- **WHEN** Windows animation effects are off and Navpaky starts
- **THEN** the splash shows "Hello" or "Привіт" without the typing motion and disappears

#### Scenario: Fade stalls
- **WHEN** the splash has started to fade and the fade never reaches its end, as when the window stops being drawn right after sign-in
- **THEN** the splash window still closes when the fade time is up
