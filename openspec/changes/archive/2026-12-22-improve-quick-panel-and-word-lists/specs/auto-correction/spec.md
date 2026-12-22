# Spec Delta

## MODIFIED Requirements

### Requirement: Pause
The user SHALL be able to pause Auto Correction for a chosen period. While paused, no Auto Correction happens. When the period ends, Auto Correction resumes on its own. A pause SHALL survive a restart of Navpaky. A pause for a day SHALL last 24 hours (design decision). The user SHALL be able to end any pause early.

#### Scenario: Pause for 30 minutes
- **WHEN** the user pauses Auto Correction for 30 minutes
- **THEN** no Auto Correction happens for 30 minutes
- **AND** after 30 minutes Auto Correction works again without user action

#### Scenario: Restart during pause
- **WHEN** Navpaky is restarted 10 minutes into a 30-minute pause
- **THEN** Auto Correction stays paused for the remaining 20 minutes

#### Scenario: Early resume after a restart
- **WHEN** a pause for a day is running, Navpaky was restarted, and the user chooses Resume
- **THEN** Auto Correction works again at once

## ADDED Requirements

### Requirement: A pause ends at its set time
A pause SHALL also survive a sign-out and a restart of Windows, and SHALL end at the time set when it began, however long the PC was off. The one exception is a pause until Navpaky restarts, which ends with that restart.

#### Scenario: A day with a sign-out in between
- **WHEN** the user pauses Auto Correction for a day at 14:30, signs out in the evening and signs in the next morning
- **THEN** Auto Correction is still paused and resumes at 14:30

#### Scenario: The PC was off when the pause ended
- **WHEN** a pause ended while the PC was off and Navpaky starts again
- **THEN** Auto Correction works

#### Scenario: Until restart
- **WHEN** the user pauses Auto Correction until Navpaky restarts and Navpaky is restarted
- **THEN** Auto Correction works
