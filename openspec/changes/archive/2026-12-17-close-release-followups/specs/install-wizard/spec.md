## MODIFIED Requirements

### Requirement: Store copy check limits
Updates applied by an installed GitHub copy SHALL NOT look for the Store copy. When the wizard's check fails, the wizard SHALL install as before and record the error code in its log. For an all-users install or update, that log is the elevated step's log of the attempt; during an all-users update, which doesn't look again, the code of the wizard's own check SHALL be recorded there.

#### Scenario: Update of a GitHub copy
- **WHEN** an installed GitHub copy applies an update while the user also has the Store copy
- **THEN** the update runs without the check

#### Scenario: Check fails
- **WHEN** Windows returns an error while the wizard looks for the Store copy
- **THEN** the wizard installs as usual and its log has the error code

#### Scenario: Check fails before an all-users update
- **WHEN** Windows returns an error while the wizard looks for the Store copy, and the user then updates the older all-users install
- **THEN** the update runs as usual and the elevated step's log of that attempt has the error code
