## MODIFIED Requirements

### Requirement: Conflict window in the Store copy
After "Not now" or closing it, the window SHALL stay away for 7 days (design decision). The window SHALL say Navpaky can't run two installed copies, name the Installer Copy found, and offer "Remove the installer copy", with a check box "Bring my settings, word lists and statistics" selected by default, and "Not now". Its texts SHALL NOT name GitHub, and every label SHALL show whole in every UI language.

#### Scenario: Window content
- **WHEN** the window appears for a per-user GitHub install
- **THEN** it names the per-user copy and shows both buttons and the selected check box

#### Scenario: Ukrainian labels fit
- **WHEN** the UI language is Ukrainian and the window appears
- **THEN** the check box label and both buttons show their whole text

### Requirement: Removing the GitHub copy from the Store copy
When the user chooses "Remove the installer copy", the Store copy SHALL first import settings, word lists and statistics if the box is selected, then open the Windows page for uninstalling apps and name the entry to remove. Windows runs that copy's own uninstaller there, so its uninstall choices apply. The Store copy SHALL NOT delete the GitHub copy's files or registry entries itself. It SHALL check again at its next start. Typed text and Words SHALL NOT appear in any log of this flow. Its messages about parts not brought over, not saved or not written SHALL call that copy the installer copy, not name GitHub.

#### Scenario: Remove with import
- **WHEN** the user keeps the box selected and chooses to remove the GitHub copy
- **THEN** the Windows uninstall page opens, the Store copy restarts, and its settings and word lists equal the GitHub copy's

#### Scenario: Change after the import
- **WHEN** the import has run and the user changes a setting in the restarted Store copy
- **THEN** the imported settings and word lists are kept apart from that one change

#### Scenario: Removal not finished
- **WHEN** the user closes the Windows page without uninstalling, and later starts the Store copy
- **THEN** the window appears again at that start, unless "Not now" was chosen within 7 days

#### Scenario: Part not brought over
- **WHEN** the GitHub copy's word lists can't be read during the import
- **THEN** the message says the word lists from the installer copy couldn't be read, without naming GitHub

### Requirement: GitHub copy finds the Store copy
A GitHub installed copy SHALL check at start whether the current user has the Store copy. When it does, it SHALL show a window, once per 7 days (design decision), that says two installed copies can't run side by side, and points to removing one of them in Windows Settings. It SHALL NOT remove either copy. A portable copy SHALL NOT make this check. The window's text and its "Open Installed apps" button SHALL show whole in every UI language.

#### Scenario: Store copy installed after the GitHub copy
- **WHEN** the user installed the Store copy while a GitHub install exists, and the GitHub copy starts
- **THEN** the window appears and nothing is removed

#### Scenario: Ukrainian button fits
- **WHEN** the UI language is Ukrainian and the window appears
- **THEN** the "Відкрити «Установлені програми»" button shows its whole label
