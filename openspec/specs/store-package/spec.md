# store-package Specification

## Purpose
Defines Navpaky's Microsoft Store channel: the MSIX package and its identity, how the packaged app keeps its data and launches at sign-in, how it never updates itself, and how the Store copy and a GitHub copy find each other, so one of them stays and the user's settings and word lists can move to the Store copy.

## Requirements

### Requirement: Store package
Each stable release, tagged with a version without a suffix, SHALL produce `Navpaky.msix`, an unsigned MSIX package built from a self-contained folder publish of the same source as the GitHub release, built for the Store. The Microsoft Store signs it on submission. The package SHALL run Navpaky as a full-trust desktop app at medium integrity, the same level as an installed GitHub copy. It SHALL declare no restricted capability other than `runFullTrust`.

#### Scenario: Release build
- **WHEN** the release workflow runs for a stable tag
- **THEN** `Navpaky.msix` is a workflow artifact, unsigned, holding Navpaky built from that release's source
- **AND** no step uploads it to the Store

#### Scenario: Pre-release tag
- **WHEN** the release workflow runs for a tag with a version suffix, such as `v0.2.0-beta.1`
- **THEN** no `Navpaky.msix` is built, and the rest of the release run goes on

#### Scenario: Capabilities
- **WHEN** the package manifest is read
- **THEN** `runFullTrust` is its only restricted capability

### Requirement: GitHub build size
Only the Store build SHALL carry the Windows SDK projection that the Store copy needs. The GitHub release's wizard, update package and portable ZIP SHALL be built without it, so the Store channel doesn't make them larger (owner decision).

#### Scenario: GitHub publish
- **WHEN** the release workflow publishes Navpaky for the GitHub release
- **THEN** the publish folder holds no Windows SDK projection assembly (`Microsoft.Windows.SDK.NET.dll`, `WinRT.Runtime.dll`)

#### Scenario: Store publish
- **WHEN** the release workflow publishes Navpaky for the Store package
- **THEN** that publish holds the projection, and the package launches at sign-in through its startup task

### Requirement: Package identity
The package identity (name, publisher, publisher display name) SHALL be the values Partner Center gives the owner, read from repository configuration. The package step SHALL fail when a value is missing.

#### Scenario: Identity not configured
- **WHEN** a package identity value is missing from the repository configuration
- **THEN** the package step fails and names the missing value, and the rest of the release is unaffected

### Requirement: Packaged mode
Navpaky SHALL detect at start whether it runs from a package. In packaged mode it SHALL NOT initialize Velopack, construct a Velopack update manager, or check for, download or apply Velopack updates. Settings SHALL say that updates come from the Microsoft Store, and the tray menu SHALL have no update item. It SHALL NOT offer the per-user vs all-users removal (spec `auto-update`) or run the portable data-location prompt.

#### Scenario: Install flows off
- **WHEN** Navpaky runs in packaged mode
- **THEN** it doesn't offer the per-user vs all-users removal or the portable data-location prompt

#### Scenario: Started from the Store
- **WHEN** Navpaky starts from the Store package without `VelopackApp` initialized
- **THEN** it constructs no Velopack update manager, makes no update request to GitHub, and Settings shows that updates come from the Microsoft Store

#### Scenario: Started from a GitHub install
- **WHEN** Navpaky starts from a Velopack or portable copy
- **THEN** it behaves as before this change

#### Scenario: Detection fails
- **WHEN** the check for a package returns an error other than "no package"
- **THEN** Navpaky treats itself as not packaged for updates, records an Incident with the error code, and keeps running

### Requirement: GitHub install records in packaged mode
Packaged mode SHALL NOT write, repair or remove the GitHub copy's Installed apps entries. It MAY read those entries and folders to find a GitHub install (requirement "Store copy finds a GitHub install").

#### Scenario: Reads only
- **WHEN** the Store copy looks for a GitHub install
- **THEN** the Installed apps entries are unchanged afterwards

### Requirement: Keyboard features in the Store copy
The Store copy SHALL capture keys, make Corrections, switch Layouts and show its tray icon as an installed GitHub copy does. It SHALL NOT correct text in windows that run at a higher integrity level, as an installed GitHub copy can't either.

#### Scenario: Correction in a normal app
- **WHEN** the user types a Word in the wrong Layout in an app that isn't elevated
- **THEN** the Store copy corrects it and switches the Layout

#### Scenario: Elevated window
- **WHEN** the foreground window runs elevated
- **THEN** the Store copy makes no Correction there, as an installed GitHub copy doesn't

### Requirement: Store copy data
The Store copy SHALL keep its settings, word lists, statistics, logs, Incidents and telemetry records in its package data folder. It SHALL NOT create, read or change files in `%APPDATA%\Navpaky` or `%LOCALAPPDATA%\Navpaky`, except when the user asks for the one-time import below. Uninstalling the Store copy removes its data. Its Store listing and its uninstall text SHALL NOT promise to keep data.

#### Scenario: First start
- **WHEN** the Store copy starts for the first time
- **THEN** its settings file is created in its package data folder, and `%APPDATA%\Navpaky` is not created or changed

#### Scenario: GitHub copy data present
- **WHEN** `%APPDATA%\Navpaky` already holds a GitHub copy's settings and the user hasn't asked to import them
- **THEN** the Store copy starts with default settings and leaves those files as they are

### Requirement: One installed copy
Each user SHALL have at most one installed Navpaky: the Store copy or a GitHub copy installed by the wizard (per-user or all-users). A portable copy SHALL NOT count as installed and MAY run beside either. Only one Navpaky SHALL run in a user session, whichever copies are present (requirement "Single instance per user session", spec `app-lifecycle`).

#### Scenario: Portable beside the Store copy
- **WHEN** the user has the Store copy and unpacks the portable ZIP
- **THEN** neither copy reports a conflict, and the portable copy exits if the Store copy is running, as with an installed GitHub copy

#### Scenario: Both installed copies started
- **WHEN** the Store copy runs and the user starts a GitHub installed copy in the same session
- **THEN** the second one exits, and only one tray icon remains

### Requirement: Second launch from the other channel
When a second Navpaky exits because another one runs, and the second one is the Store copy while a GitHub install exists, or is a GitHub-installed copy while the current user has the Store copy, it SHALL say before it exits that two installed copies are present, that the running one stays, that quitting the running one and starting this one again switches to this copy, and that removing the other copy in Installed apps resolves the conflict. It SHALL start no engine and change nothing. A second launch with no other installed copy SHALL behave as before.

#### Scenario: Store copy started while the GitHub copy runs
- **WHEN** a GitHub install is running and the user starts the Store copy
- **THEN** the Store copy shows the message and exits, and the GitHub copy keeps running unchanged

#### Scenario: GitHub copy started while the Store copy runs
- **WHEN** the Store copy is running and the user starts the GitHub installed copy
- **THEN** the GitHub copy shows the message and exits, and the Store copy keeps running unchanged

#### Scenario: Plain second launch
- **WHEN** only the Store copy is installed and the user starts it again while it runs
- **THEN** the second one exits without a message, as today

### Requirement: Store copy finds a GitHub install
At each unelevated start, the Store copy SHALL check whether the current user's usable per-user install or the usable all-users install exists (definitions in spec `auto-update`). When it finds one, it SHALL show the window in "Conflict window in the Store copy". At a start where the Welcome window is due, the window SHALL appear at once, before the Welcome window, and the Welcome window SHALL open only after the user answers and the Store copy keeps running (design decision); a restart after an import opens the Welcome window only if the imported settings never completed it. At other starts the window SHALL appear 30 seconds after the start when no Welcome window is open. The window follows "Offer stays out of the way" in spec `auto-update`, except that it comes to the front. Navpaky SHALL remove nothing unless the user chooses to.

#### Scenario: Per-user GitHub install found
- **WHEN** the Store copy starts and the user has a usable per-user GitHub install
- **THEN** the window appears and names the per-user copy

#### Scenario: All-users GitHub install found
- **WHEN** the Store copy starts and the PC has a usable all-users GitHub install
- **THEN** the window appears, names the all-users copy, and says its removal needs an administrator

#### Scenario: First start beside an Installer Copy
- **WHEN** the Store copy starts for the first time, its Welcome window is due, and the user has a usable per-user GitHub install
- **THEN** the window appears in that session before the Welcome window, and the Welcome window doesn't open while the window is open

#### Scenario: Welcome after the answer
- **WHEN** the window appeared before the Welcome window and the user chooses "Not now" or closes it
- **THEN** the Welcome window opens, and the window stays away for 7 days

#### Scenario: Welcome after an import
- **WHEN** the window appeared before the Welcome window and the user imports from an Installer Copy whose Welcome window was completed
- **THEN** the Store copy restarts with the imported settings and no Welcome window opens

#### Scenario: Later start
- **WHEN** the Store copy starts with the Welcome window already completed and a GitHub install present
- **THEN** the window appears 30 seconds after the start

#### Scenario: Not now
- **WHEN** the user chooses "Not now" and starts the Store copy again within 7 days
- **THEN** the window doesn't appear, and both copies stay installed

#### Scenario: Only a portable copy
- **WHEN** only a portable copy exists beside the Store copy
- **THEN** no window appears

### Requirement: Conflict window in the Store copy
After "Not now" or closing it, the window SHALL stay away for 7 days (design decision); the wait SHALL start only from the user's answer in a window that was shown. The window SHALL say Navpaky can't run two installed copies, name the Installer Copy found, and offer "Remove the installer copy", with a check box "Bring my settings, word lists and statistics" selected by default, and "Not now". Its texts SHALL NOT name GitHub, and every label SHALL show whole in every UI language. When it appears, the window SHALL come to the front and take focus, as Navpaky's Welcome and Settings windows do; when Windows refuses the foreground, its taskbar button SHALL flash until the user switches to it. It SHALL NOT stay on top of other windows, and neither of its buttons SHALL be the default, so Enter alone chooses nothing.

#### Scenario: Window content
- **WHEN** the window appears for a per-user GitHub install
- **THEN** it names the per-user copy and shows both buttons and the selected check box

#### Scenario: Ukrainian labels fit
- **WHEN** the UI language is Ukrainian and the window appears
- **THEN** the check box label and both buttons show their whole text

#### Scenario: Comes to the front
- **WHEN** the window appears and Windows lets Navpaky take the foreground
- **THEN** the window is in front of other windows and has focus

#### Scenario: Foreground refused
- **WHEN** the window appears while the user types in another app and Windows refuses the foreground
- **THEN** every Keystroke still goes to that app, and the window's taskbar button flashes until the user switches to it

#### Scenario: Stray Enter
- **WHEN** the window has come to the front and the user presses Enter meant for another window
- **THEN** neither "Remove the installer copy" nor "Not now" is chosen, and the window stays open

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

### Requirement: Restart after the import
After an import that brought anything over, the Store copy SHALL restart, so the imported settings and word lists replace the running ones and no later save overwrites them.

#### Scenario: Restart
- **WHEN** the import brought settings over
- **THEN** the Store copy restarts once, and a single tray icon remains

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

### Requirement: GitHub copy finds the Store copy
A GitHub installed copy SHALL check at start whether the current user has the Store copy. When it does, it SHALL show a window, once per 7 days (design decision), that says two installed copies can't run side by side, and points to removing one of them in Windows Settings. It SHALL NOT remove either copy. A portable copy SHALL NOT make this check. The window's text and its "Open Installed apps" button SHALL show whole in every UI language.

#### Scenario: Store copy installed after the GitHub copy
- **WHEN** the user installed the Store copy while a GitHub install exists, and the GitHub copy starts
- **THEN** the window appears and nothing is removed

#### Scenario: Ukrainian button fits
- **WHEN** the UI language is Ukrainian and the window appears
- **THEN** the "Відкрити «Установлені програми»" button shows its whole label

### Requirement: Finding the Store copy
Navpaky and the wizard SHALL recognise the Store copy by its package family name, derived from the package identity values built into the release, among the packages registered for the current user (or, in the wizard's elevated step, for every user). The GitHub build SHALL make these lookups without the Windows SDK projection. While the identity values are empty, the lookup SHALL report no Store copy without asking Windows: no Store copy can exist before the owner has the values.

#### Scenario: GitHub build with identity values
- **WHEN** a GitHub copy built with the identity values starts, and the user installed the Store copy later
- **THEN** it finds the Store copy

#### Scenario: Identity values empty
- **WHEN** a GitHub copy built while the identity values were empty starts
- **THEN** the lookup reports no Store copy and makes no Windows call

#### Scenario: Other packages
- **WHEN** the user has many other Store apps and no Navpaky package
- **THEN** the lookup reports no Store copy

### Requirement: Store submission material
The repository SHALL hold the owner's Store submission steps: the developer account, the name reservation, where the three identity values go, the privacy policy URL, the listing text, and the certification note that explains why Navpaky needs `runFullTrust`. The note SHALL state that typed text never leaves the PC, and that Words are written to disk only in the user's word lists (Protected Words and Learned Words, in the app's own data folder), in the file the user picks when exporting those lists and, when the user turns it on, in the word-analysis log, and that Navpaky sends none of them anywhere.

#### Scenario: Owner prepares a submission
- **WHEN** the owner follows the submission steps with a built `Navpaky.msix`
- **THEN** every field Partner Center asks for has an answer or a link in the steps

### Requirement: Package languages
The Store package SHALL declare every interface language in its manifest, Portuguese for both Portugal and Brazil, and SHALL carry the texts of each. Packaging MUST fail and name the language when either is missing. The GitHub package, the portable copy and the install wizard SHALL carry the texts of every interface language too, and the build MUST fail when one is missing.

#### Scenario: Languages in the Store
- **WHEN** the built package's manifest is read
- **THEN** it lists every interface language and no Russian or Belarusian

#### Scenario: A language left out
- **WHEN** a build lacks the Kazakh texts
- **THEN** the build fails and names Kazakh
