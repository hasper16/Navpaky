## MODIFIED Requirements

### Requirement: Usage counters
When statistics are on (default), Navpaky SHALL count Words analysed, Auto Corrections, Manual Corrections, Typo Corrections, Undos, Decisions by reason, and replacement duration, per day, for the last 30 days (design decision). Counters SHALL contain no words or text.

#### Scenario: A Correction is counted
- **WHEN** an Auto Correction happens
- **THEN** today's Auto Correction count increases by one

#### Scenario: Statistics off
- **WHEN** the user turns statistics off
- **THEN** no counters are updated and stored counters are deleted

#### Scenario: A Typo Correction is counted
- **WHEN** a Typo Correction happens
- **THEN** today's Typo Correction count increases by one and the Auto Correction count does not

### Requirement: Statistics window
The tray menu SHALL open a statistics window showing today's and the last 30 days' counters, Typo Corrections among them, the share of Corrections that were undone, the Decision breakdown, and replacement duration (minimum, median, maximum, average).

#### Scenario: Open statistics
- **WHEN** the user selects Statistics in the tray menu
- **THEN** a window shows Words analysed, Corrections, Undos and the undo share for today and the last 30 days

### Requirement: Word-analysis log is opt-in and local
Navpaky SHALL keep a word-analysis log only when the user turns it on (default off). The log SHALL record each analysed Word, its Renderings, the Decision and the result of a Typo Correction, if any, SHALL keep at most the last 7 days (design decision), SHALL be readable only by the current Windows user, and MUST NOT be sent anywhere by Navpaky.

#### Scenario: Default
- **WHEN** Navpaky is freshly installed
- **THEN** no word-analysis log file exists

#### Scenario: Retention
- **WHEN** the log is on and an entry is older than 7 days
- **THEN** the entry is deleted

#### Scenario: Turned off
- **WHEN** the user turns the word-analysis log off
- **THEN** the existing log file is deleted

#### Scenario: Typo Correction in the log
- **WHEN** the log is on and Navpaky changes "wrold" to "world"
- **THEN** the entry of that Word shows the kept Decision and "world" as a Typo Correction

### Requirement: Estimate of the time saved
Navpaky SHALL estimate the time its Corrections saved as 5 seconds for each Correction that was not undone (design decision): Auto, Manual and Typo Corrections minus Undos of the same days, never below zero. The estimate SHALL be computed from the existing counters, SHALL NOT be stored or sent, and SHALL be labelled as an estimate wherever it is shown.

#### Scenario: Corrections and Undos
- **WHEN** the last 7 days hold 130 Corrections and 10 Undos
- **THEN** the estimate is 10 minutes

#### Scenario: More Undos than Corrections
- **WHEN** the days shown hold 1 Correction and 2 Undos
- **THEN** the estimate is zero
