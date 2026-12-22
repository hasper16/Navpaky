## MODIFIED Requirements

### Requirement: One-time settings import
The import SHALL copy the GitHub copy's `settings.json` and `words.json`, replacing the Store copy's own, and SHALL bring its statistics (`stats.json`). Statistics SHALL be added day by day: a day the Store copy has no counters for gets the GitHub copy's counters, and a day the Store copy already counted keeps its own (design decision), so the Store copy's counters are never overwritten and a repeat import changes nothing. The import SHALL NOT copy logs, Incidents or telemetry records. It SHALL leave the GitHub copy's files unchanged. When a file can't be read, or isn't valid, the Store copy SHALL keep its own file and say that this part wasn't brought over. The import's messages and log lines SHALL name parts and files only by fixed names, never by path, and SHALL hold nothing read from the files.

#### Scenario: Import succeeds
- **WHEN** all three files are readable and valid
- **THEN** the Store copy's hotkey, Excluded Apps and learned and Protected Words equal the GitHub copy's after the import, and its statistics show the GitHub copy's days

#### Scenario: Corrupt settings file
- **WHEN** the GitHub copy's `settings.json` can't be parsed
- **THEN** the Store copy keeps its own settings, imports `words.json`, and says the settings weren't brought over

#### Scenario: Days both copies counted
- **WHEN** the Store copy already has counters for the day the GitHub copy last counted, and the user imports
- **THEN** that day keeps the Store copy's counters, the GitHub copy's earlier days are added, and importing again changes nothing

#### Scenario: Corrupt statistics file
- **WHEN** the GitHub copy's `stats.json` can't be parsed
- **THEN** the Store copy keeps its own statistics, imports the other files, says the statistics weren't brought over, and leaves the GitHub copy's `stats.json` as it was

#### Scenario: Import can't be written
- **WHEN** the Store copy can't write an imported file into its data folder
- **THEN** it writes the other files, names the part it couldn't save, leaves the GitHub copy installed and doesn't open the Windows page, and offers the move again after it restarts

#### Scenario: Own data can't be saved before the import
- **WHEN** the Store copy can't save its settings, statistics or word lists before the import
- **THEN** it doesn't start the import, keeps running with those changes pending, names the part it couldn't save, and offers the move again at its next start

#### Scenario: Own data can't be saved once stopped
- **WHEN** the Store copy has stopped for the import and can't save its own statistics or word lists
- **THEN** it writes nothing from the GitHub copy, names the part it couldn't save, says that nothing was moved, doesn't open the Windows page, and offers the move again after it restarts

#### Scenario: Several parts can't be read
- **WHEN** more than one of the GitHub copy's files is damaged, locked or of an unknown version
- **THEN** one message names each part that wasn't brought over, and holds no Word, path or other content of those files

#### Scenario: Restart after the import fails
- **WHEN** Windows refuses to start the Store copy again after the import
- **THEN** a message asks the user to start Navpaky from the Start menu before the running copy closes
