## MODIFIED Requirements

### Requirement: Keep the Store copy's settings
With "Keep my settings and word lists" selected, the wizard SHALL copy the Store copy's settings and word list files, unchanged, into `%APPDATA%\Navpaky` when it opens the Windows page, so that a later install finds them as kept data (requirement "Welcome back"). It SHALL NOT overwrite a file that already exists there, and SHALL say which files it didn't copy. A file SHALL appear under its final name only once its copy is whole, so an interrupted copy isn't taken for existing data. Statistics and logs SHALL NOT be copied. It SHALL do this only for the current user's Store copy.

#### Scenario: Keep and reinstall
- **WHEN** the user keeps the box selected, removes the Store copy in Windows and runs the wizard again
- **THEN** the Welcome back page appears with "Use previous settings", and the install uses the Store copy's settings and word lists

#### Scenario: Data already there
- **WHEN** `%APPDATA%\Navpaky\settings.json` already exists
- **THEN** the wizard leaves it unchanged and says the Store copy's settings weren't copied

#### Scenario: Backup left by a crashed run
- **WHEN** a Start-fresh backup that a crashed wizard run left is in place and the user keeps the Store copy's settings
- **THEN** the wizard puts the backup back first, then copies only the files it doesn't hold; when the backup can't be put back, it copies nothing and says the settings weren't kept

#### Scenario: Interrupted copy
- **WHEN** copying a file is cut short, and the user runs the wizard again and keeps the settings
- **THEN** no partial file is left under the final name, and the second run copies the whole file
