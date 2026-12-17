## ADDED Requirements

### Requirement: Navpaky runs again after a failed install
When an install or update fails after the run stopped this user's Navpaky of the target install, the wizard SHALL start it again from its `current\Navpaky.App.exe`, unelevated, as this user, and the failure page SHALL say so. It counts as stopped when it ran in this session just before the run and not after it (design decision). If it can't start it, the page SHALL say how to start it. While the setup may still run or kept data isn't back, it SHALL start nothing and add nothing to that page.

#### Scenario: Setup fails after it stopped Navpaky
- **WHEN** a "Just for me" install over a running Navpaky fails after Velopack's setup stopped that Navpaky
- **THEN** the wizard starts the install's `current\Navpaky.App.exe` again and the failure page says that Navpaky was started again

#### Scenario: All-users install fails after closing Navpaky
- **WHEN** an all-users install fails after the elevated step closed this user's Navpaky of the all-users install
- **THEN** the unelevated wizard starts it again as this user, and no other user's Navpaky is started

#### Scenario: Elevated wizard
- **WHEN** the wizard itself runs elevated and the install fails after Navpaky was stopped
- **THEN** it starts nothing, and the failure page says that Navpaky was closed and to start it from the Start menu

#### Scenario: Navpaky was not running
- **WHEN** the install fails and no Navpaky of the target install ran right before the run
- **THEN** the wizard starts nothing and the failure page says nothing about Navpaky running again

#### Scenario: Setup may still run
- **WHEN** the install fails and the setup may still be running, or the kept data could not be put back
- **THEN** the wizard starts nothing, and the page shows only that failure's own text
