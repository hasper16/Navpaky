# Spec Delta

## MODIFIED Requirements

### Requirement: Tray icon shows state and Language
The tray icon SHALL show the current Language code of the active Layout on a three-dimensional keycap (rim, skirt, top face and front lip) and SHALL look distinct for each state: active, paused, off, and paused itself after keyboard failures. Active SHALL be red and black on a light taskbar and sapphire and gold on a dark taskbar; paused SHALL be amber, off SHALL be grey with a faded code, and paused itself SHALL be crimson with a dot (owner decision). Its tooltip SHALL state the state in words: a pause with up to 3 hours left SHALL show the minutes that remain, and a longer one the local date and time it ends (design decision).

#### Scenario: Paused
- **WHEN** Auto Correction is paused for 30 minutes
- **THEN** the tray icon shows the paused look and the tooltip says how many minutes remain

#### Scenario: Layout changes
- **WHEN** the user switches from English (US) to Russian
- **THEN** the tray icon shows "RU"

#### Scenario: Taskbar theme
- **WHEN** the taskbar switches from light to dark while Auto Correction is active
- **THEN** the tray keycap changes from red and black to sapphire and gold

#### Scenario: Paused for a day
- **WHEN** Auto Correction is paused for a day at 14:30 on 22 December
- **THEN** the tooltip says that Navpaky is paused until 14:30 on 23 December, in the date and time format of the user's Windows region

### Requirement: Tray menu
A right click on the tray icon SHALL open a menu with: Auto Correction on/off, Pause (15 minutes, 30 minutes, 1 hour, 3 hours, 1 day, until restart; presets are a design decision) or Resume, an item to exclude or include the current app by name, Settings, Statistics, Check for updates (not in the Microsoft Store copy, whose updates come from the Store; spec `store-package`), First steps, About, and Quit. Every item SHALL carry a monochrome icon from the icon set the Settings sections use, in the text colour (owner decision).

#### Scenario: Exclude current app from the tray
- **WHEN** the user is typing in Telegram and selects "Turn off in Telegram" from the tray menu
- **THEN** Telegram becomes an Excluded App
- **AND** the same item reads "Turn on in Telegram" next time

#### Scenario: Right click
- **WHEN** the user right-clicks the tray icon
- **THEN** the tray menu opens and the quick panel does not

#### Scenario: Icons on every item
- **WHEN** the user right-clicks the tray icon
- **THEN** every item of the menu and of its Pause submenu shows an icon

#### Scenario: Store copy
- **WHEN** the user right-clicks the tray icon of the Microsoft Store copy
- **THEN** the menu has no Check for updates item, and every other item is there

### Requirement: Quick panel
A left click on the tray icon SHALL open the quick panel next to the tray; a right click SHALL open the tray menu. The panel SHALL close on Esc, on a click outside it and when it loses focus. Changes made in it SHALL take effect immediately. The panel SHALL stay inside the work area of the screen it opens on, also when it grows while open; when it is taller than that, it SHALL scroll.

#### Scenario: Open and close
- **WHEN** the user left-clicks the tray icon and then presses Esc
- **THEN** the quick panel opens next to the tray and closes again

#### Scenario: Low screen
- **WHEN** the work area is 600 px high and the panel needs more
- **THEN** the panel fills the height at most, and every control can be reached by scrolling or with Tab

### Requirement: Quick panel controls
The quick panel SHALL show the Language of the app the user typed in before opening the panel, that app's name alone with no prefix, and the state, and SHALL offer: switching that app's Layout by clicking the Language key while the panel stays open (owner decision), Auto Correction on/off, turning Navpaky off or on in that app (owner decision), Sensitivity, Pause with the tray menu's presets (the active preset resumes when clicked again), Resume during every pause, a choice of every installed Layout for that app when there is more than one, leaving the last Word alone from now on, switch sound on/off, cursor indicator on/off, Settings, First steps, Quit, and a hint naming the current Hotkey. Settings, First steps and Quit SHALL each carry the same icon as in the tray menu (owner decision). While the panel is in front, the tray icon SHALL keep showing the app's Language.

#### Scenario: Switch Layout from the panel
- **WHEN** the user typed in Notepad with English (US), opens the quick panel and clicks the Language key
- **THEN** the panel stays open and its Language key and the tray icon show the next installed Language
- **AND** typing in Notepad after closing the panel uses that Layout

#### Scenario: Turn off in the current app
- **WHEN** the user was typing in Telegram, opens the quick panel and turns Navpaky off for Telegram
- **THEN** Telegram becomes an Excluded App
- **AND** the panel shows the switch for Telegram as off

#### Scenario: Pause from the panel
- **WHEN** the user clicks 30 min in the quick panel
- **THEN** Auto Correction pauses for 30 minutes and the panel's state line says so

#### Scenario: Current app row
- **WHEN** the user typed in Notepad and opens the quick panel
- **THEN** the current-app row shows "Notepad" with no word before it, in every UI language

#### Scenario: Choose a Layout directly
- **WHEN** English (US), Russian and Ukrainian are installed, the user typed in Notepad with English (US), opens the quick panel and clicks Ukrainian
- **THEN** the panel stays open and marks Ukrainian as the Layout, and the tray icon shows "UK"
- **AND** typing in Notepad after closing the panel uses the Ukrainian Layout

#### Scenario: Two Layouts of one Language
- **WHEN** US and United States-Dvorak are installed
- **THEN** the panel names both as Windows does, and only the active one is marked

#### Scenario: Resume after a restart
- **WHEN** a pause survived a restart of Navpaky and the user opens the quick panel
- **THEN** the panel says when the pause ends and offers Resume, which ends it

### Requirement: Quick panel statistics strip
When statistics are on, the quick panel SHALL show today's Corrections, Undos and the share of Corrections kept, then the Corrections of the last 7 days, today included, and the time they saved, labelled as an estimate (spec `statistics-and-diagnostics`). Clicking the strip SHALL open the Statistics window. When statistics are off, the strip SHALL be hidden. Screen readers SHALL get every figure of the strip with its label.

#### Scenario: Open statistics
- **WHEN** the user clicks the statistics strip
- **THEN** the Statistics window opens

#### Scenario: Statistics off
- **WHEN** statistics are off
- **THEN** the quick panel shows no statistics strip

#### Scenario: Week and time saved
- **WHEN** the last 7 days hold 130 Corrections and 10 Undos
- **THEN** the strip shows 130 for the last 7 days and about 10 minutes saved, marked as an estimate

## ADDED Requirements

### Requirement: Leave the last Word alone from the quick panel
While Navpaky remembers a last Word that is not a Protected Word yet (spec `keyboard-capture`), the quick panel SHALL offer to never correct it again. The offer SHALL NOT show the Word. Once the user accepts, the Word becomes a Protected Word, the panel SHALL name it and SHALL offer to take that back. When there is no such Word, the panel SHALL show the offer disabled and say in words that there is no recent word (design decision). When the list has no room, the panel SHALL say so.

#### Scenario: A brand name corrected by mistake
- **WHEN** Navpaky corrected "ntcn", the Undo Window has passed, and the user opens the quick panel and chooses to never correct the last word
- **THEN** "ntcn" becomes a Protected Word, the panel names "ntcn", and the text on screen stays as it is

#### Scenario: Wrong word
- **WHEN** the panel names a word the user did not mean and the user takes it back
- **THEN** that word is no longer a Protected Word

#### Scenario: Nothing typed recently
- **WHEN** the user opens the quick panel 10 minutes after typing
- **THEN** the offer is disabled and says that there is no recent word

#### Scenario: Before the user accepts
- **WHEN** the quick panel is open and the user has not used the offer
- **THEN** the panel shows no typed text

### Requirement: Word list tools in Settings
The Apps and words section SHALL offer a search field for both word lists, Import and Export (spec `word-learning`). Next to Export it SHALL say that the file holds the words as readable text. The result of an import or export SHALL be shown in the section and announced to screen readers.

#### Scenario: Import result
- **WHEN** an import has finished
- **THEN** the section shows how many words were added, were already there and were not valid, and a screen reader reads it without the user moving focus
