## MODIFIED Requirements

### Requirement: When the offer appears
The offer SHALL appear 30 seconds after a start, also at sign-in (design decision). While the Welcome window is due or open, the offer SHALL wait and SHALL check its conditions again every 30 seconds (design decision), so that it appears in the same session after the Welcome window closes. It SHALL appear at most once per start. After "Not now", or after the window is closed, it SHALL stay away for 7 days (design decision), whichever install runs. It then appears at the next start that meets the conditions.

#### Scenario: Start at sign-in
- **WHEN** Navpaky starts at sign-in, the conditions are met and no Welcome window is due or open
- **THEN** the offer appears after 30 seconds

#### Scenario: Welcome window
- **WHEN** the Welcome window is due or open 30 seconds after the start, and the user closes it later
- **THEN** no offer appears while it is open, and the offer appears within 30 seconds after it closes, plus the time the check takes, without a restart

#### Scenario: Welcome window opens during the check
- **WHEN** the user opens the Welcome window from the tray while Navpaky checks for two installs
- **THEN** the offer waits until that window has closed, and the conditions are checked again before it appears

#### Scenario: Exit while waiting
- **WHEN** Navpaky exits while the offer waits for the Welcome window
- **THEN** no offer appears and no 7-day wait is set

#### Scenario: Not now
- **WHEN** the user chooses "Not now" or closes the window, and either install starts within 7 days
- **THEN** no offer appears, and both installs stay as they are

#### Scenario: Still two installs after 7 days
- **WHEN** Navpaky starts more than 7 days later, and the conditions are still met
- **THEN** the offer appears again
