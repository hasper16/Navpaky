## MODIFIED Requirements

### Requirement: An existing install keeps its mode
When Navpaky is installed for the current user, "For all users" SHALL be unavailable and the page SHALL say that Navpaky is already installed for this account, unless "Update the all-users install beside your own" applies. When Navpaky is installed for all users and not for the current user, "For all users" SHALL be selected and "Just for me" unavailable, and the page SHALL say that Navpaky is installed for all users. This keeps the wizard from adding a second install for the account that runs it. Two installs on one account share that user's data and launch at sign-in but update separately. Only one Navpaky runs in a session. Another account can still end up with both installs (spec `auto-update`).

#### Scenario: Per-user install exists
- **WHEN** Navpaky is installed for the user in `%LOCALAPPDATA%\Programs\Navpaky`, "Update the all-users install beside your own" does not apply, and the user runs the wizard
- **THEN** "Just for me" is selected, "For all users" is disabled, and the page says why

#### Scenario: All-users install exists
- **WHEN** Navpaky is installed for all users but not for the user who runs the wizard
- **THEN** "For all users" is selected, "Just for me" is disabled, and the folder is `%ProgramFiles%\Navpaky`

#### Scenario: Both installs exist
- **WHEN** Navpaky is installed both for all users and for the user who runs the wizard, and the all-users version is the same as or newer than the wizard's
- **THEN** "Just for me" is selected, "For all users" is disabled, and the page says that Navpaky is already installed for this account

#### Scenario: Both installs, all-users version can't be read
- **WHEN** Navpaky is installed for the user, and an all-users install is registered but isn't usable or its version can't be read
- **THEN** the page behaves as in "Both installs exist"

## ADDED Requirements

### Requirement: Update the all-users install beside your own
When Navpaky is installed for the current user, a usable all-users install is registered, its version can be read, and the wizard's version is newer, the Folder page SHALL keep "Just for me" selected and SHALL also allow "For all users". The page SHALL say that "Just for me" reinstalls the user's copy, and that "For all users" updates only the copy for all users, needs an administrator's approval, and leaves the user's copy, data and sign-in choice as they are.

#### Scenario: Older all-users install
- **WHEN** the user has a per-user install of 0.3.0, the all-users install has 0.2.0, and the user runs the 0.4.0 wizard
- **THEN** the Folder page has "Just for me" selected, "For all users" enabled, and the text that explains both

### Requirement: Pages of the all-users update
In the update mode, "For all users" SHALL update the install in `%ProgramFiles%\Navpaky` and SHALL go from the Folder page straight to installing, without the Options page. "Just for me" SHALL behave as it does without this mode, including its choices.

#### Scenario: Update chosen
- **WHEN** the user selects "For all users" in this state and presses Next
- **THEN** the folder is `%ProgramFiles%\Navpaky`, the Options page is skipped, and installing starts after the UAC prompt

#### Scenario: Reinstall chosen
- **WHEN** the user keeps "Just for me" in this state
- **THEN** the wizard reinstalls the per-user copy with the Options page and its choices, as without this mode

### Requirement: Start fresh blocks the all-users update
When the user chose "Start fresh" on the Welcome back page, "For all users" SHALL be unavailable in the update mode, and the Folder page SHALL say that only the user's own copy can be reinstalled and that choosing "Use previous settings" allows the update. Both copies use the same data, so the update SHALL NOT follow a Start fresh choice.

#### Scenario: Start fresh then Folder page
- **WHEN** the update mode applies and the user confirmed "Start fresh"
- **THEN** "Just for me" is selected, "For all users" is disabled, and the page says to go back and choose "Use previous settings"

#### Scenario: Back to previous settings
- **WHEN** the user goes back and chooses "Use previous settings"
- **THEN** "For all users" is enabled again on the Folder page

### Requirement: The all-users update leaves the user's own copy alone
An update in this mode SHALL NOT apply the wizard's interface language, sign-in, desktop shortcut, or keep or Start fresh choices, and SHALL NOT write or delete the user's per-user install, settings, data, sign-in entry, Task Manager's sign-in choice or Active Setup mark. The wizard's interface language SHALL affect only the wizard.

#### Scenario: Data and sign-in unchanged
- **WHEN** the user updates the all-users copy in this mode, with launch at sign-in on, off, or off in Task Manager
- **THEN** after the update the user's settings, word lists, statistics, sign-in entry and Task Manager's choice are the same as before, and the per-user copy still starts

### Requirement: No hand-off in the all-users update
In the update mode with "For all users", the wizard SHALL write no hand-off of choices, and SHALL first delete one left in the user's account by an earlier attempt; if it can't delete it, it SHALL start nothing and report the install as failed. The install hook SHALL NOT be run again after the update.

#### Scenario: Leftover hand-off file
- **WHEN** a hand-off of choices from an earlier attempt is in the user's account and can't be deleted
- **THEN** no UAC prompt appears, the wizard says the install failed, and nothing is installed

### Requirement: The elevated step checks the update mode
In the update mode, the elevated part of the wizard SHALL install only when the all-users install is still registered and its version is still older than the wizard's, checked right before the setup starts. Otherwise it SHALL change nothing and the wizard SHALL say that the install failed. The elevated part SHALL set up no launch at sign-in for other users in this mode. A wizard SHALL NOT downgrade the all-users install through this mode.

#### Scenario: Updated in the meantime
- **WHEN** another administrator updates the all-users install to the wizard's version after the Folder page, and the user then approves this update
- **THEN** nothing is installed and the wizard says the install failed, with Retry and Close

#### Scenario: Uninstalled in the meantime
- **WHEN** the all-users install is uninstalled after the Folder page, and the user then approves this update
- **THEN** nothing is installed, and no all-users install or sign-in setup is created

### Requirement: Start-menu shortcut after the all-users update
When the user's own Start-menu shortcut pointed into their per-user install before an update in this mode, the wizard SHALL put it back without elevation after the elevated part has stopped, also after a failed update, if it no longer points there. If putting it back fails, the Done page SHALL say so; after a failed update the failure SHALL stay the main message.

#### Scenario: Same person approves
- **WHEN** the user is an administrator, approves the update themself, and had a Start-menu shortcut to their per-user copy
- **THEN** after the update their Start-menu shortcut still starts their per-user copy, and the shared shortcut for all users exists

#### Scenario: Shortcut can't be put back
- **WHEN** the update succeeds but the shortcut can't be written
- **THEN** the Done page says that the copy for all users was updated but the Start-menu shortcut couldn't be put back

### Requirement: Done page after the all-users update
After a successful update in this mode, the Done page SHALL say that the copy for all users was updated and that the user's copy, data and sign-in choice stayed the same. "Start Navpaky now" SHALL be off by default and, when checked, SHALL start the all-users launcher.

#### Scenario: Finish without starting
- **WHEN** the update succeeds and the user presses Finish without checking "Start Navpaky now"
- **THEN** the wizard closes and no Navpaky is started by it

#### Scenario: Finish and start
- **WHEN** the user checks "Start Navpaky now" and presses Finish, and the per-user copy is already running
- **THEN** the all-users copy starts, finds the running one and exits, and the per-user copy keeps running
