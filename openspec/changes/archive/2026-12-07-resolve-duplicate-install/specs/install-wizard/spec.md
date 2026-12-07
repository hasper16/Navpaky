# Spec Delta

## MODIFIED Requirements

### Requirement: An existing install keeps its mode
When Navpaky is installed for the current user, "For all users" SHALL be unavailable and the page SHALL say that Navpaky is already installed for this account. When Navpaky is installed for all users and not for the current user, "For all users" SHALL be selected and "Just for me" unavailable, and the page SHALL say that Navpaky is installed for all users. This keeps the wizard from adding a second install for the account that runs it. Two installs on one account share that user's data and launch at sign-in but update separately. Only one Navpaky runs in a session. Another account can still end up with both installs (spec `auto-update`).

#### Scenario: Per-user install exists
- **WHEN** Navpaky is installed for the user in `%LOCALAPPDATA%\Programs\Navpaky` and the user runs the wizard
- **THEN** "Just for me" is selected, "For all users" is disabled, and the page says why

#### Scenario: All-users install exists
- **WHEN** Navpaky is installed for all users but not for the user who runs the wizard
- **THEN** "For all users" is selected, "Just for me" is disabled, and the folder is `%ProgramFiles%\Navpaky`

#### Scenario: Both installs exist
- **WHEN** Navpaky is installed both for all users and for the user who runs the wizard
- **THEN** "Just for me" is selected, "For all users" is disabled, and the page says that Navpaky is already installed for this account
