# tray-and-settings Specification

## Purpose
Defines how users see what Navpaky is doing and control it: the tray icon and menu, the settings window, the cursor indicator, the switch sound, and launch at sign-in.

## Requirements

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

### Requirement: Settings window
The settings window SHALL offer every user setting on one scrolling page (report switches: see spec `telemetry`), in the sections General, Correction, Hotkey, Apps and words, Diagnostics and privacy, and About, each made of cards of related settings. A section list beside the page SHALL show full section names, SHALL scroll the page to a section when chosen, and SHALL highlight the section in view while the user scrolls. Changes SHALL take effect immediately without a Save button.

#### Scenario: Change Sensitivity
- **WHEN** the user selects Cautious in the Correction section
- **THEN** the next Word is evaluated with Cautious Sensitivity

#### Scenario: Reopen settings
- **WHEN** the settings window is already open and the user selects Settings again
- **THEN** the existing window comes to the front instead of a second window

#### Scenario: Jump to a section
- **WHEN** the user chooses Hotkey in the section list
- **THEN** the page scrolls so the Hotkey section is at the top

#### Scenario: Highlight while scrolling
- **WHEN** the user scrolls the page until Apps and words is at the top
- **THEN** the section list highlights Apps and words

### Requirement: Excluded Apps editor
The Apps and words section SHALL let the user add Excluded Apps from running applications or by choosing an executable, and remove them. An Excluded App chosen as an executable SHALL also match a running packaged (Store) app whose executable has the same file name, ignoring case, so that a launcher stub and the Store app it starts count as one (design decision of add-final-acceptance). Programs that are not packaged still match by their full path only.

#### Scenario: Add from running apps
- **WHEN** the user picks Windows Terminal from the running apps list
- **THEN** Windows Terminal is listed as an Excluded App with its name and icon

#### Scenario: Program chosen through a launcher stub
- **WHEN** the user chooses `C:\Windows\notepad.exe` and Windows 11 runs Notepad from its Store package folder
- **THEN** Navpaky does not correct Words typed in Notepad

### Requirement: Hotkey picker with conflict warning
The Hotkey section SHALL let the user choose a Hotkey option or record a custom combination, and SHALL show the conflict warning from Manual Correction before applying a conflicting combination.

#### Scenario: Record a custom Hotkey
- **WHEN** the user records Ctrl+Alt+Space and it is free
- **THEN** Ctrl+Alt+Space becomes the Hotkey

#### Scenario: Record a conflicting Hotkey
- **WHEN** the user records Win+Space
- **THEN** the conflict warning is shown before the Hotkey changes

### Requirement: Cursor indicator
When enabled (default on, design decision), after each Layout Switch made by Navpaky, a Correction's included, the app SHALL show a small mark with the new Language code next to the text caret for about one second (design decision), without taking focus. The user SHALL choose its style in Settings: pill (translucent, with a dot in the theme accent; default, owner decision), tag (solid accent with a tail toward the caret) or underline (accent letters, no background). When the caret position is unknown, the mark SHALL appear next to the mouse pointer.

#### Scenario: After a Correction
- **WHEN** a Correction switches to Russian
- **THEN** a mark reading "RU" in the chosen style appears next to the caret and disappears after about one second
- **AND** typing continues in the same window without interruption

#### Scenario: Change style
- **WHEN** the user chooses Underline in Settings and a Correction switches the Layout
- **THEN** the mark shows the Language code underlined, without a background

### Requirement: Switch sound
When enabled (default off, design decision), Navpaky SHALL play the chosen sound after each Correction that switches the Layout and not after an Undo. The user SHALL be able to choose among twelve sounds (owner decision) and preview them: Key click, Soft tick, Chime, Bandura, Wooden spoons, Drop, Glass, Cymbals, Sopilka, Jaw harp, Frame drum and Navpaky. The default sound SHALL be Navpaky (owner decision), which rises in pitch when the new Language is not English and falls when it is English. A sound chosen before this change SHALL stay chosen.

#### Scenario: Sound on
- **WHEN** the switch sound is on and a Correction switches the Layout
- **THEN** the chosen sound plays once

#### Scenario: Navpaky sound direction
- **WHEN** the chosen sound is Navpaky and a Correction switches from English (US) to Ukrainian
- **THEN** the rising variant plays
- **AND** a later Correction back to English (US) plays the falling variant

#### Scenario: Earlier choice kept
- **WHEN** the user had chosen Chime before updating
- **THEN** Chime is still the chosen sound after the update

### Requirement: Launch at sign-in
The user SHALL be able to turn launch at sign-in on or off. When on, Navpaky SHALL start automatically after the user signs in to Windows.

#### Scenario: Sign in
- **WHEN** launch at sign-in is on and the user signs in
- **THEN** Navpaky is running and its tray icon is visible

#### Scenario: Removed in Task Manager
- **WHEN** the user disables Navpaky under Startup apps in Task Manager
- **THEN** the settings window shows launch at sign-in as off

### Requirement: Accessible and theme-aware UI
All windows SHALL follow the Windows light/dark theme, also when the theme changes while Navpaky runs with no window open, SHALL be fully usable with the keyboard alone, and SHALL expose names to screen readers for every control.

#### Scenario: Dark mode
- **WHEN** Windows uses dark mode
- **THEN** the settings window and the tray menu use dark colors

#### Scenario: Theme changes while running
- **WHEN** Navpaky started with Windows in dark mode and the user then switches Windows to light mode
- **THEN** the next window or panel Navpaky opens uses light colors and the red accent

#### Scenario: Keyboard only
- **WHEN** the user navigates the settings window with Tab and arrow keys only
- **THEN** every control can be reached and changed, and focus is always visible

### Requirement: Brand palette and fonts
All Navpaky windows, menus and panels SHALL use the brand palette of the current app theme: red and black accents in the light theme, blue and yellow (sapphire and gold) in the dark theme (owner decision), in saturated shades in both themes. Headings SHALL use Grunt Grotesk Bold and all other text SHALL use Inter (owner decision). Both fonts SHALL ship with their SIL Open Font License texts as files in a `Fonts` folder next to the app's executable (owner decision: About carries no licence line). When a brand font cannot be loaded, the text SHALL fall back to the Windows system font.

#### Scenario: Light theme accent
- **WHEN** Windows apps use the light theme and the user opens Settings
- **THEN** the selected section marker, switches and primary buttons use the red accent

#### Scenario: Dark theme accent
- **WHEN** Windows apps use the dark theme and the user opens Settings
- **THEN** the same elements use a saturated blue accent, not a pale one

#### Scenario: Body font
- **WHEN** the user opens Settings, the welcome window or the quick panel
- **THEN** their text is set in Inter and their headings in Grunt Grotesk

#### Scenario: Licence shipped
- **WHEN** Navpaky is installed
- **THEN** `OFL-Inter.txt` and `OFL-GruntGrotesk.txt` are files in the `Fonts` folder next to the installed `Navpaky.App.exe`

### Requirement: App mark
The executable, its windows, the About section and the welcome window SHALL show the Navpaky mark: two keycaps, Latin Q and Й, which share one physical key (owner decision), joined by two arrows that point in opposite directions. Sizes of 32 px and below SHALL show the keycaps without arrows. The mark SHALL be the same in both themes.

#### Scenario: Executable icon
- **WHEN** the user looks at Navpaky in File Explorer or the Start menu
- **THEN** the icon is the Navpaky mark at the size Windows asks for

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

### Requirement: Portable autostart setting
In a portable run, "Start Navpaky when I sign in to Windows" SHALL remain available in Settings, off by default, and SHALL read as on only when the user's Windows startup entry points into this portable folder and is enabled in Task Manager.

#### Scenario: Installed copy has autostart on
- **WHEN** an installed Navpaky has a Windows startup entry in its install folder and the user runs portable Navpaky from another folder
- **THEN** portable Settings shows "Start Navpaky when I sign in to Windows" as off

#### Scenario: User turns on autostart in portable Settings
- **WHEN** the user turns on "Start Navpaky when I sign in to Windows" in portable Settings
- **THEN** the Windows startup entry is set to this portable folder's launcher

### Requirement: Read-only portable update explanation in Settings
When running as a portable build from a folder that is not writable, Settings → General SHALL disable "Check for updates automatically" and SHALL show a hint explaining that updates are disabled because the portable folder is not writable.

#### Scenario: Read-only portable Settings
- **WHEN** the user opens Settings → General in a portable build running from a read-only folder
- **THEN** the "Check for updates automatically" switch is disabled
- **AND** a hint explains that updates are disabled because the portable folder is not writable

### Requirement: Remove data from this PC
In a portable run, Settings → General SHALL include a "Remove data from this PC" action. Upon confirmation, Navpaky SHALL stop saving files, remove this copy's autostart entry if present, delete the data in this copy's chosen location (with profile storage, folders an installed Navpaky of this user shares) while keeping the portable folder itself, and exit without re-creating any deleted files.

#### Scenario: Confirmed removal with profile storage
- **WHEN** a portable run stores data in the user profile, has its own autostart entry, and the user confirms "Remove data from this PC"
- **THEN** `%APPDATA%\Navpaky`, `%LOCALAPPDATA%\Navpaky` (including any data an installed Navpaky of this user keeps there), and this copy's startup entry are deleted
- **AND** the portable folder stays intact and Navpaky exits without re-creating those folders

#### Scenario: Confirmed removal with portable folder storage
- **WHEN** a portable run stores data next to Navpaky and the user confirms "Remove data from this PC"
- **THEN** `<portable root>\data` and this copy's startup entry are deleted
- **AND** the portable folder and its executable stay intact and Navpaky exits without re-creating `data`

#### Scenario: Confirmed removal leaves another install's autostart intact
- **WHEN** the user's Windows startup entry points to a separate installed Navpaky and the user confirms "Remove data from this PC" in portable mode
- **THEN** the installed copy's Windows startup entry is left untouched

#### Scenario: Cancelled removal
- **WHEN** the user clicks "Remove data from this PC" and cancels the confirmation dialog
- **THEN** no data or startup entry is deleted and Navpaky keeps running

#### Scenario: Locked file during removal
- **WHEN** the user confirms "Remove data from this PC" while a file in the data folder is locked by another process
- **THEN** Navpaky informs the user which folder could not be deleted before exiting

#### Scenario: Confirmation with profile storage warns about an installed copy
- **WHEN** a portable run stores data in the user profile and the user clicks "Remove data from this PC"
- **THEN** the confirmation says, in the interface language, that a Navpaky installed on this PC keeps its data in the same place and loses it too

#### Scenario: Confirmation with portable folder storage
- **WHEN** a portable run stores data next to Navpaky and the user clicks "Remove data from this PC"
- **THEN** the confirmation does not mention an installed copy, since its data is not touched

#### Scenario: Confirmation text is never cut off
- **WHEN** the confirmation, or the message about folders that could not be deleted, is shown in any interface language (spec localization) at any display scale
- **THEN** every line of its text is fully visible

### Requirement: Launch at sign-in in the Store copy
In the Store copy, the launch-at-sign-in setting SHALL use the package's startup task, not the Run key. When the user or a policy turned the startup task off in a way only Windows can undo, the setting SHALL show as off, be disabled, and say where to turn it back on. Welcome's default for launch at sign-in SHALL be the same as an installed GitHub copy's. Changes SHALL reach the startup task one at a time, and the last one the user made SHALL win.

#### Scenario: Turn on
- **WHEN** the user turns launch at sign-in on in the Store copy and signs in again
- **THEN** Navpaky is running and its tray icon is visible

#### Scenario: Turned off in Task Manager
- **WHEN** the user turned Navpaky off under Startup apps in Task Manager
- **THEN** Settings shows launch at sign-in as off and disabled, with a hint to turn it on in Windows Settings

#### Scenario: Turned off by policy
- **WHEN** a group policy turned off startup tasks
- **THEN** Settings shows launch at sign-in as off and disabled, with a hint that the PC's administrator controls it

#### Scenario: Quick changes
- **WHEN** the user turns launch at sign-in on and off again before Windows answers the first change
- **THEN** the startup task ends off, and the setting shows off

#### Scenario: Windows refuses the change
- **WHEN** Windows returns an error while Navpaky changes the startup task
- **THEN** the setting shows the startup task's state as Windows holds it, or goes back to its previous value with a message to try again when that state can't be read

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

### Requirement: Choice of what a repeated Hotkey does
The Hotkey section of Settings SHALL let the user choose what pressing the Hotkey again after a Manual Correction does: "Undo the correction" (default) or "Fix the previous word" (owner decision), and SHALL say that Ctrl+Z undoes with either choice. The choice SHALL be usable with the keyboard, and a screen reader SHALL get the name of each option and what it is about. The welcome window SHALL NOT show this choice. A settings file with either choice SHALL stay readable by version 1.0.0.

#### Scenario: Choose the previous word
- **WHEN** the user selects "Fix the previous word"
- **THEN** the next repeated Hotkey fixes the previous Word, without a restart

#### Scenario: Back to version 1.0.0
- **WHEN** the user chose "Fix the previous word" and then starts version 1.0.0 with the same settings
- **THEN** version 1.0.0 keeps every setting it knows, and a repeated Hotkey undoes the Correction

### Requirement: Typo switches in Settings
The Correction section SHALL offer a switch for each kind of Typo Correction in a card of its own under the Auto Correction card, all off by default. The neighbouring key and "е/и" SHALL be marked experimental. Each switch SHALL be usable with the keyboard and SHALL have its name for screen readers. A settings file with any choice SHALL stay readable by version 1.0.0.

#### Scenario: Turn a kind on
- **WHEN** the user turns on "Swapped letters"
- **THEN** the next such typo is corrected, without a restart

#### Scenario: Back to version 1.0.0
- **WHEN** the user turned all kinds on and then starts version 1.0.0 with the same settings
- **THEN** version 1.0.0 keeps every setting it knows and corrects no typos

### Requirement: Honest text beside the typo switches
The card SHALL say that typos are corrected only after Space or Tab, after a common word and while Auto Correction is on, that "е/и" is not corrected in the last two letters, that a typo of another sort can become another word, and that Ctrl+Z brings the typed word back and makes it a Protected Word.

#### Scenario: Read before turning on
- **WHEN** the user opens the Correction section in any interface language
- **THEN** all of this can be read in full, before any switch is turned on
