## ADDED Requirements

### Requirement: Remove an orphan per-user entry
At each start, before it puts back a lost entry, an unelevated Navpaky started from the all-users folder or a usable per-user install SHALL remove the current user's per-user Installed apps entry when it has the expected uninstall commands and icon and its folder is gone. It SHALL check again right before removing and remove the entry only if it is unchanged. It SHALL also delete a saved copy whose folder is gone. It SHALL NOT delete files or use elevation.

#### Scenario: Power loss during the removal
- **WHEN** a removal of the per-user install stopped after its files were deleted, leaving the entry, the saved copy and only the updater in its folder, and the all-users Navpaky starts unelevated
- **THEN** the per-user row is no longer listed in Installed apps, and the saved copy is gone

#### Scenario: Working install
- **WHEN** the entry names a folder that holds the launcher or the app folder
- **THEN** neither the entry nor the saved copy is removed

#### Scenario: Folder outside the profile or behind a link
- **WHEN** the entry names a missing folder on another drive, or a folder reached through a link or junction
- **THEN** the entry stays

#### Scenario: Entry changes before the removal
- **WHEN** the entry changes between the check and the removal
- **THEN** it isn't removed

#### Scenario: Mixed or incomplete entry
- **WHEN** the entry has no install folder, or its commands or icon don't match its folder
- **THEN** this step leaves it, and the rules for putting back a lost entry apply

#### Scenario: Elevated start
- **WHEN** Navpaky runs elevated
- **THEN** nothing is removed

### Requirement: When a per-user folder is gone
A per-user folder SHALL count as gone only when it is inside the user profile, is not reached through a link, and holds neither the Navpaky launcher nor the app folder. The updater and its packages folder alone SHALL NOT keep it. Any error while checking SHALL count as not gone. (Design decision: these rules are ours, not observed in the original.)

#### Scenario: Only the updater is left
- **WHEN** the folder holds only the updater and its packages folder
- **THEN** it counts as gone

#### Scenario: Update in progress
- **WHEN** the app folder is briefly missing during an update, but the launcher is there
- **THEN** the folder doesn't count as gone

#### Scenario: Check fails
- **WHEN** reading the folder or its parents fails
- **THEN** the folder doesn't count as gone

### Requirement: All-users uninstall beside a per-user install
When the all-users uninstall runs in an account that has a usable per-user install, found from its Installed apps entry or else from its saved copy, it SHALL pass that account's launch at sign-in and desktop shortcut on to the per-user install, keeping the user's choice, and SHALL NOT ask the data question. Without one, it SHALL clean up and ask as before. When it can't tell, it SHALL change nothing of these and SHALL NOT ask.

#### Scenario: Same account has both installs
- **WHEN** an administrator who also has a usable per-user install uninstalls the all-users install and approves the prompt
- **THEN** their launch at sign-in starts the per-user install if it was on, stays off if it was off or turned off in Task Manager, their desktop shortcut starts the per-user install, and no data question appears

#### Scenario: Per-user entry lost after an all-users setup
- **WHEN** the approver's per-user entry is missing but its saved copy names a usable per-user install
- **THEN** the uninstall treats that install as found

#### Scenario: No per-user install
- **WHEN** the account has no usable per-user install
- **THEN** the sign-in entry and desktop shortcut are removed and the data question appears, as before

#### Scenario: Check fails
- **WHEN** looking for the per-user install fails with an error
- **THEN** the sign-in entry, the shortcut and the data stay, and no data question appears

## MODIFIED Requirements

### Requirement: Data after an all-users uninstall
The uninstall of an all-users install SHALL ask the data question for the account that approved it, unless that account has a usable per-user install or it can't be told (see "All-users uninstall beside a per-user install"). Other users' data and sign-in entries SHALL stay. A sign-in entry left in another user's profile points to a removed program, and Windows skips it.

#### Scenario: Other users' data
- **WHEN** an administrator uninstalls an all-users install and chooses to delete data
- **THEN** only that administrator's data is deleted, and other users' data and sign-in entries stay

#### Scenario: Approver keeps a per-user install
- **WHEN** the approving administrator has a usable per-user install
- **THEN** no data question appears, and their data stays
