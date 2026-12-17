## MODIFIED Requirements

### Requirement: Conflict window in the Store copy
After "Not now" or closing it, the window SHALL stay away for 7 days (design decision). The window SHALL say Navpaky can't run two installed copies, name the copy found, and offer "Remove the GitHub copy", with a check box "Bring my settings, word lists and statistics" selected by default, and "Not now".

#### Scenario: Window content
- **WHEN** the window appears for a per-user GitHub install
- **THEN** it names the per-user copy and shows both buttons and the selected check box

### Requirement: Removing the GitHub copy from the Store copy
When the user chooses "Remove the GitHub copy", the Store copy SHALL first import settings, word lists and statistics if the box is selected, then open the Windows page for uninstalling apps and name the entry to remove. Windows runs that copy's own uninstaller there, so its uninstall choices apply. The Store copy SHALL NOT delete the GitHub copy's files or registry entries itself. It SHALL check again at its next start. Typed text and Words SHALL NOT appear in any log of this flow.

#### Scenario: Remove with import
- **WHEN** the user keeps the box selected and chooses to remove the GitHub copy
- **THEN** the Windows uninstall page opens, the Store copy restarts, and its settings and word lists equal the GitHub copy's

#### Scenario: Change after the import
- **WHEN** the import has run and the user changes a setting in the restarted Store copy
- **THEN** the imported settings and word lists are kept apart from that one change

#### Scenario: Removal not finished
- **WHEN** the user closes the Windows page without uninstalling, and later starts the Store copy
- **THEN** the window appears again at that start, unless "Not now" was chosen within 7 days

### Requirement: One-time settings import
The import SHALL copy the GitHub copy's `settings.json` and `words.json`, replacing the Store copy's own, and SHALL bring its statistics (`stats.json`). Statistics SHALL be added day by day: a day the Store copy has no counters for gets the GitHub copy's counters, and a day the Store copy already counted keeps its own (design decision), so the Store copy's counters are never overwritten and a repeat import changes nothing. The import SHALL NOT copy logs, Incidents or telemetry records. It SHALL leave the GitHub copy's files unchanged. When a file can't be read, or isn't valid, the Store copy SHALL keep its own file and say that this part wasn't brought over.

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

#### Scenario: Restart after the import fails
- **WHEN** Windows refuses to start the Store copy again after the import
- **THEN** a message asks the user to start Navpaky from the Start menu before the running copy closes
