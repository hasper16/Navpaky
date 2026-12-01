# Spec Delta

## MODIFIED Requirements

### Requirement: Single instance per user session
Only one Navpaky process SHALL run per Windows user session. A second launch MUST exit without side effects and leave the running instance untouched. When the second launch carries command-line arguments, which the running instance does not receive, it SHALL tell the user that Navpaky is already running before it exits (design decision of add-final-acceptance). The exception is an all-users Navpaky started to take over from the per-user one (spec `auto-update`): if a Navpaky is still running after it has waited up to 10 seconds (design decision), it SHALL say that it couldn't switch and nothing was removed. It SHALL then exit and change nothing. The limit of 2 seconds below doesn't apply to a takeover.

#### Scenario: Second launch
- **WHEN** Navpaky is already running and the user launches it again
- **THEN** the second process exits within 2 seconds (design decision)
- **AND** only one tray icon remains

#### Scenario: Second launch with arguments
- **WHEN** Navpaky is already running and the user launches it again with arguments
- **THEN** a message says Navpaky is already running and must be quit first for the arguments to apply
- **AND** the second process exits once the message is closed and only one tray icon remains

#### Scenario: Another user session
- **WHEN** Navpaky runs in user session A and is launched in user session B
- **THEN** both instances run independently

#### Scenario: Takeover that can't start
- **WHEN** the all-users Navpaky is started to take over, and another Navpaky in this session is still running after the wait
- **THEN** a message says that it couldn't switch and nothing was removed, and to start Navpaky from the Start menu if it isn't running
- **AND** it exits without changing settings or either install
