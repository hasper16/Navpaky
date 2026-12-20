## MODIFIED Requirements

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
