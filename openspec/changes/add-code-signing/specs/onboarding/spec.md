## ADDED Requirements

### Requirement: Privacy policy next to the telemetry switch
The welcome window SHALL show a "Privacy policy" link on every step, from the first one, and again next to the switch "Send anonymous usage counters and crash reports" on the last step. The link SHALL open Navpaky's privacy policy in the default browser, SHALL NOT be required to continue, and SHALL change no consent. This covers installs without the wizard, such as the portable zip, where no Licence page shows the link and the user may close the welcome window on its first step.

#### Scenario: Shown on the first step
- **WHEN** the portable Navpaky starts for the first time and the welcome window opens on step 1
- **THEN** step 1 shows the "Privacy policy" link

#### Scenario: Open from the welcome window
- **WHEN** the user selects "Privacy policy" on the welcome window's last step
- **THEN** the privacy policy opens in the default browser
- **AND** the telemetry switch keeps its state
