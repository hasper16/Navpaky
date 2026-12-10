## ADDED Requirements

### Requirement: Runs from its install folder
Navpaky SHALL run its code only from the folder it was installed or published to. At start it SHALL NOT extract code to the temporary folder (`%TEMP%`), and SHALL NOT load or run an executable or library from there. Application-control policies often block `%TEMP%` (owner decision, roadmap V2).

#### Scenario: First start after install
- **WHEN** Navpaky starts for the first time after an install for the current user
- **THEN** every module the Navpaky process has loaded comes from the install folder or the Windows folder
- **AND** the start creates no `.net\Navpaky.App` folder under `%TEMP%`

#### Scenario: Start after an update
- **WHEN** Navpaky restarts after an in-app update
- **THEN** every module the Navpaky process has loaded comes from the install folder or the Windows folder
