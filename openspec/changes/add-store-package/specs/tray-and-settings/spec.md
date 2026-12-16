## ADDED Requirements

### Requirement: Launch at sign-in in the Store copy
In the Store copy, the launch-at-sign-in setting SHALL use the package's startup task, not the Run key. When the user or a policy turned the startup task off in a way only Windows can undo, the setting SHALL show as off, be disabled, and say where to turn it back on. Welcome's default for launch at sign-in SHALL be the same as an installed GitHub copy's.

#### Scenario: Turn on
- **WHEN** the user turns launch at sign-in on in the Store copy and signs in again
- **THEN** Navpaky is running and its tray icon is visible

#### Scenario: Turned off in Task Manager
- **WHEN** the user turned Navpaky off under Startup apps in Task Manager
- **THEN** Settings shows launch at sign-in as off and disabled, with a hint to turn it on in Windows Settings

#### Scenario: Turned off by policy
- **WHEN** a group policy turned off startup tasks
- **THEN** Settings shows launch at sign-in as off and disabled, with a hint that the PC's administrator controls it
