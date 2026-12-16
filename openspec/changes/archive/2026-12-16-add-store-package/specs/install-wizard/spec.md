## ADDED Requirements

### Requirement: No install beside the Store copy
Before it installs, the wizard SHALL check whether the current user has the Microsoft Store copy of Navpaky. When it finds one, the wizard SHALL NOT install, SHALL say that Navpaky can't have two installed copies, and SHALL tell the user to remove the Microsoft Store copy in Windows Settings first, warning that removing it deletes its settings, word lists and statistics. It SHALL offer "Keep my settings and word lists", selected by default, and buttons to open that page and to close.

#### Scenario: Store copy present
- **WHEN** the user has the Store copy and runs the wizard
- **THEN** the wizard shows the explanation before any install page, and installs nothing

#### Scenario: Store copy removed later
- **WHEN** the user closes the page and runs the wizard after removing the Store copy
- **THEN** the wizard installs as usual

### Requirement: All-users install and other users' Store copies
An elevated all-users install SHALL also look for the Store copy of every user whose packages it can read, and refuse in the same way.

#### Scenario: Another user has the Store copy
- **WHEN** an administrator installs for all users and another user of the PC has the Store copy
- **THEN** the wizard names that a user of this PC has the Store copy, and installs nothing

### Requirement: Keep the Store copy's settings
With "Keep my settings and word lists" selected, the wizard SHALL copy the Store copy's settings and word list files, unchanged, into `%APPDATA%\Navpaky` when it opens the Windows page, so that a later install finds them as kept data (requirement "Welcome back"). It SHALL NOT overwrite a file that already exists there, and SHALL say which files it didn't copy. Statistics and logs SHALL NOT be copied. It SHALL do this only for the current user's Store copy.

#### Scenario: Keep and reinstall
- **WHEN** the user keeps the box selected, removes the Store copy in Windows and runs the wizard again
- **THEN** the Welcome back page appears with "Use previous settings", and the install uses the Store copy's settings and word lists

#### Scenario: Data already there
- **WHEN** `%APPDATA%\Navpaky\settings.json` already exists
- **THEN** the wizard leaves it unchanged and says the Store copy's settings weren't copied

#### Scenario: Backup left by a crashed run
- **WHEN** a Start-fresh backup that a crashed wizard run left is in place and the user keeps the Store copy's settings
- **THEN** the wizard puts the backup back first, then copies only the files it doesn't hold; when the backup can't be put back, it copies nothing and says the settings weren't kept

### Requirement: Store copy check limits
Updates applied by an installed GitHub copy SHALL NOT look for the Store copy. When the wizard's check fails, the wizard SHALL install as before and record the error code in its log.

#### Scenario: Update of a GitHub copy
- **WHEN** an installed GitHub copy applies an update while the user also has the Store copy
- **THEN** the update runs without the check

#### Scenario: Check fails
- **WHEN** Windows returns an error while the wizard looks for the Store copy
- **THEN** the wizard installs as usual and its log has the error code
