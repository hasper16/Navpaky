## ADDED Requirements

### Requirement: No install beside the Store copy
Before it installs, the wizard SHALL check whether the current user has the Microsoft Store copy of Navpaky. An elevated all-users install SHALL also check every user whose packages it can read. When it finds one, the wizard SHALL NOT install, SHALL say that Navpaky can't have two installed copies, and SHALL tell the user to remove the Microsoft Store copy in Windows Settings first. It SHALL offer to open that page and to close.

#### Scenario: Store copy present
- **WHEN** the user has the Store copy and runs the wizard
- **THEN** the wizard shows the explanation before any install page, and installs nothing

#### Scenario: Another user has the Store copy
- **WHEN** an administrator installs for all users and another user of the PC has the Store copy
- **THEN** the wizard names that a user of this PC has the Store copy, and installs nothing

#### Scenario: Store copy removed
- **WHEN** the user removes the Store copy and runs the wizard again
- **THEN** the wizard installs as usual

### Requirement: Store copy check limits
Updates applied by an installed GitHub copy SHALL NOT look for the Store copy. When the wizard's check fails, the wizard SHALL install as before and record the error code in its log.

#### Scenario: Update of a GitHub copy
- **WHEN** an installed GitHub copy applies an update while the user also has the Store copy
- **THEN** the update runs without the check

#### Scenario: Check fails
- **WHEN** Windows returns an error while the wizard looks for the Store copy
- **THEN** the wizard installs as usual and its log has the error code
