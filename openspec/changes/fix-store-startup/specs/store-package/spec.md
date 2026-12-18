## MODIFIED Requirements

### Requirement: Packaged mode
Navpaky SHALL detect at start whether it runs from a package. In packaged mode it SHALL NOT initialize Velopack, construct a Velopack update manager, or check for, download or apply Velopack updates. Settings SHALL say that updates come from the Microsoft Store, and the tray menu SHALL have no update item. It SHALL NOT offer the per-user vs all-users removal (spec `auto-update`) or run the portable data-location prompt.

#### Scenario: Install flows off
- **WHEN** Navpaky runs in packaged mode
- **THEN** it doesn't offer the per-user vs all-users removal or the portable data-location prompt

#### Scenario: Started from the Store
- **WHEN** Navpaky starts from the Store package without `VelopackApp` initialized
- **THEN** it constructs no Velopack update manager, makes no update request to GitHub, and Settings shows that updates come from the Microsoft Store

#### Scenario: Started from a GitHub install
- **WHEN** Navpaky starts from a Velopack or portable copy
- **THEN** it behaves as before this change

#### Scenario: Detection fails
- **WHEN** the check for a package returns an error other than "no package"
- **THEN** Navpaky treats itself as not packaged for updates, records an Incident with the error code, and keeps running
