## ADDED Requirements

### Requirement: Launch at sign-in in the Store copy
In the Store copy, the launch-at-sign-in setting SHALL use the package's startup task, not the Run key. When the user or a policy turned the startup task off in a way only Windows can undo, the setting SHALL show as off, be disabled, and say where to turn it back on. Welcome's default for launch at sign-in SHALL be the same as an installed GitHub copy's. Changes SHALL reach the startup task one at a time, and the last one the user made SHALL win.

#### Scenario: Turn on
- **WHEN** the user turns launch at sign-in on in the Store copy and signs in again
- **THEN** Navpaky is running and its tray icon is visible

#### Scenario: Turned off in Task Manager
- **WHEN** the user turned Navpaky off under Startup apps in Task Manager
- **THEN** Settings shows launch at sign-in as off and disabled, with a hint to turn it on in Windows Settings

#### Scenario: Turned off by policy
- **WHEN** a group policy turned off startup tasks
- **THEN** Settings shows launch at sign-in as off and disabled, with a hint that the PC's administrator controls it

#### Scenario: Quick changes
- **WHEN** the user turns launch at sign-in on and off again before Windows answers the first change
- **THEN** the startup task ends off, and the setting shows off

#### Scenario: Windows refuses the change
- **WHEN** Windows returns an error while Navpaky changes the startup task
- **THEN** the setting shows the startup task's state as Windows holds it, or goes back to its previous value with a message to try again when that state can't be read

## MODIFIED Requirements

### Requirement: Tray menu
A right click on the tray icon SHALL open a menu with: Auto Correction on/off, Pause (15 minutes, 30 minutes, 1 hour, 3 hours, until restart; presets are a design decision) or Resume, an item to exclude or include the current app by name, Settings, Statistics, Check for updates (not in the Microsoft Store copy, whose updates come from the Store; spec `store-package`), First steps, About, and Quit. Every item SHALL carry a monochrome icon from the icon set the Settings sections use, in the text colour (owner decision).

#### Scenario: Exclude current app from the tray
- **WHEN** the user is typing in Telegram and selects "Turn off in Telegram" from the tray menu
- **THEN** Telegram becomes an Excluded App
- **AND** the same item reads "Turn on in Telegram" next time

#### Scenario: Right click
- **WHEN** the user right-clicks the tray icon
- **THEN** the tray menu opens and the quick panel does not

#### Scenario: Icons on every item
- **WHEN** the user right-clicks the tray icon
- **THEN** every item of the menu and of its Pause submenu shows an icon

#### Scenario: Store copy
- **WHEN** the user right-clicks the tray icon of the Microsoft Store copy
- **THEN** the menu has no Check for updates item, and every other item is there
