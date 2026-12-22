# Spec Delta

## ADDED Requirements

### Requirement: Estimate of the time saved
Navpaky SHALL estimate the time its Corrections saved as 5 seconds for each Correction that was not undone (design decision): Corrections minus Undos of the same days, never below zero. The estimate SHALL be computed from the existing counters, SHALL NOT be stored or sent, and SHALL be labelled as an estimate wherever it is shown.

#### Scenario: Corrections and Undos
- **WHEN** the last 7 days hold 130 Corrections and 10 Undos
- **THEN** the estimate is 10 minutes

#### Scenario: More Undos than Corrections
- **WHEN** the days shown hold 1 Correction and 2 Undos
- **THEN** the estimate is zero
