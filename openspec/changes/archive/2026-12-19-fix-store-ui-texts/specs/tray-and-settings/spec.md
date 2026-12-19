## MODIFIED Requirements

### Requirement: Quick panel controls
The quick panel SHALL show the Language of the app the user typed in before opening the panel, that app's name alone with no prefix, and the state, and SHALL offer: switching that app's Layout by clicking the Language key while the panel stays open (owner decision), Auto Correction on/off, turning Navpaky off or on in that app (owner decision), Sensitivity, Pause with the tray menu's presets (the active preset resumes when clicked again), switch sound on/off, cursor indicator on/off, Settings, First steps, Quit, and a hint naming the current Hotkey. Settings, First steps and Quit SHALL each carry the same icon as in the tray menu (owner decision). While the panel is in front, the tray icon SHALL keep showing the app's Language.

#### Scenario: Switch Layout from the panel
- **WHEN** the user typed in Notepad with English (US), opens the quick panel and clicks the Language key
- **THEN** the panel stays open and its Language key and the tray icon show the next installed Language
- **AND** typing in Notepad after closing the panel uses that Layout

#### Scenario: Turn off in the current app
- **WHEN** the user was typing in Telegram, opens the quick panel and turns Navpaky off for Telegram
- **THEN** Telegram becomes an Excluded App
- **AND** the panel shows the switch for Telegram as off

#### Scenario: Pause from the panel
- **WHEN** the user clicks 30 min in the quick panel
- **THEN** Auto Correction pauses for 30 minutes and the panel's state line says so

#### Scenario: Current app row
- **WHEN** the user typed in Notepad and opens the quick panel
- **THEN** the current-app row shows "Notepad" with no word before it, in every UI language
