## ADDED Requirements

### Requirement: Privacy policy next to the telemetry switch
The welcome window SHALL show a "Privacy policy" link next to the switch "Send anonymous usage counters and crash reports". The link SHALL open Navpaky's privacy policy in the default browser and SHALL change no consent. This covers installs without the wizard, such as the portable zip, where no Licence page shows the link.

#### Scenario: Open from the welcome window
- **WHEN** the user selects "Privacy policy" on the welcome window's last step
- **THEN** the privacy policy opens in the default browser
- **AND** the telemetry switch keeps its state
