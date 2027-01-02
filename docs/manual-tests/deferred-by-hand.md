# Deferred checks by hand

By the owner's decision of 2026-11-14, the checks that need a person at the keyboard are done once, in a final acceptance pass after all roadmap changes, together with any fixes they lead to. Each change adds its section here instead of waiting for them; its own `docs/manual-tests/<change>.md` keeps the automated checks and points here. Each section names the commit its steps were written against; run them on the final build, and note where behaviour changed since.

The sections up to `add-ui-localization` were run while the product was called Rekey; `rename-to-navpaky` renamed the names, paths and commands in them without re-running them. Before that rename the install root was `%LOCALAPPDATA%\key-switcher` and the data folder `%LOCALAPPDATA%\Rekey`.

## Final acceptance run (add-final-acceptance)

- **Pinned commit:** `main` at `1955903405dc6b77cb70a90f16d7f1a2026c57b0` (merge of PR #42; contains changes 1–14). CI, CodeQL and Snyk passed on it. Desktop-check sets passed on it (orchestrator run on the owner's PC): tray-and-settings 10/10, onboarding 9/9, full 36/36.
- **Build:** a Debug build of `src/Navpaky.App` from that commit (`dotnet build src/Navpaky.App`), unless a step asks for a Release build or the installer. Since `add-tray-and-settings-ui` most settings that steps change in `settings.json` can also be changed in the Settings window; either way works.
- **How to record:** a passing item gets `[x]`; leave its `Observed:` empty or add a short note. A failing or unclear item stays `[ ]` and its `Observed:` line says what happened (steps that differed, what was seen). Use only the invented Words of the step, no other typed text or window titles. An "Open item" is ticked once decided; write the decision on its `Observed:` line.
- **Re-runs:** items re-checked after fixes add `Re-run on <sha>: pass` to their `Observed:` line.

## add-manual-correction

Written against f4ec2f6 (PR #17). The automated `manual-correction` run passed on that commit (run 7); these steps cover what injected keys cannot.

The steps change the Hotkey in `%APPDATA%\Navpaky\settings.json` while Navpaky is not running (Navpaky writes the file on exit); on the final build Settings → Hotkey and the tray's Auto Correction item do the same at once. Use a Debug build of `src/Navpaky.App`. These checks use the physical keyboard, which the tool cannot. Each step stands alone: it names the Hotkey it needs (quit Navpaky, set `"hotkey"`, start Navpaky again when it differs from the current one) and starts with English (US) active in the window it types in.

- [x] **Double tap of Shift (1.2, 2.1).** Start Navpaky with `"autoCorrectionEnabled": false` and `"hotkey": "doubleShift"`. In Notepad type "ghbdtn" and tap Shift twice quickly. Switch back to English (US), press Enter for a new line, then type "Ghbdtn" holding Shift for the capital and tap Shift once.
  Expected: the first Word becomes "привет" and the Layout Russian; the second is left as typed (the Shift held for "G" does not count as a tap).
  Observed:
- [x] **Win+Space with the physical keys (1.4).** Quit Navpaky, set `"hotkey": "winSpace"`, start Navpaky. In Notepad, in English (US), type "ghbdtn" and press Win+Space; then on a new empty line press Win+Space once more; then press Win alone.
  Expected: "ghbdtn" becomes "привет" and the Layout is Russian, with no Windows layout pop-up switching a second time and no Start menu; on the empty line the Layout becomes the one after Russian in Windows' order (English (US) when only those two are installed) and Start stays closed; Win alone opens Start as usual.
  Observed: Finding (task 2.1): on an empty line after Russian, Win+Space switched to Ukrainian instead of English (US). Layouts installed: English (US); Ukrainian with Ukrainian (Enhanced) and Russian keyboards. Navpaky follows the load order of the layout handles, not the user's language list that Windows uses. The other steps passed. Re-run on 359c730 (task 2.1): pass, Win+Space after Russian goes to English (US).
- [x] **Selection a control does not expose (3.2).** Quit Navpaky, set `"hotkey": "doubleShift"`, start Navpaky. Open the Run dialog (Win+R), switch to English (US), type "ghbdtn", select it with Shift+Home and tap Shift twice.
  Expected: if the field exposes its selection, it becomes "привет"; if it does not, the text stays "ghbdtn" and only the Layout switches. Report which happened.
  Observed: The Run field does not expose its selection: only the Layout switched.
- [x] **Password Field (2.3).** With `"hotkey": "doubleShift"`, on any sign-in page, switch to English (US), type "ghbdtn" in the password box and tap Shift twice.
  Expected: nothing happens: the box keeps its characters and the Layout stays English (US).
  Observed:

### Open item to evaluate

- [x] **Keys typed during a multi-part replacement.** Since 1ded4ab, a replacement with spaces is typed in parts with a 50 ms pause after each space (design D4 of add-manual-correction), because Notepad garbles text after a space in one burst of injected input. The hook holds typed keys behind a Correction for at most 150 ms (design D1 of add-text-replacement), so keys typed after that can land between the parts, inside the replacement: in a run of two or three Deferred Words corrected while typing fast, or while typing during a long selection conversion right after the Hotkey. Kept as is for now (owner decision 2026-11-14). At the final pass, try both cases and decide whether to keep it or to let the worker extend the hook's hold while a multi-part replacement types, which changes the 150 ms rule and would be its own change.
  Observed: Decision (owner): hold typed keys while a multi-part replacement types; this changes the 150 ms rule (task 2.2).

## add-word-learning

Written against the head of the `add-word-learning` PR. The rules are covered by unit tests; these steps check the app wiring. Use a Debug build of `src/Navpaky.App` with English (US) and Russian installed and default settings. The app has no word list editors before `add-tray-and-settings-ui`; inspect `%APPDATA%\Navpaky\words.json` with Navpaky closed.

- [x] **Undo protects, and survives a restart (3.1, 4.1).** Quit Navpaky, delete `words.json` if present, and start Navpaky. In Notepad, in English (US), type "ntcn" and Space: it becomes "тест ". Press Ctrl+Z within 5 s: it is "ntcn " again. Wait 3 s, then type "ntcn" and Space once more. Quit Navpaky from the tray, start it, switch to English (US), type "ntcn" and Space.
  Expected: the second and third "ntcn" stay as typed; `words.json` lists "ntcn" under `protected` with `"source": "auto"`.
  Observed:
- [x] **Manual Correction learns (3.2).** In Notepad, in English (US), type "rhby;" and Space: it stays. Press the Hotkey: it becomes "кринж ". Switch to English (US) and type "rhby;" and Space.
  Expected: the second "rhby;" becomes "кринж" on its own; `words.json` lists "кринж" under `learned` with `"language": "ru"` once Navpaky has quit.
  Observed:
- [x] **Unreadable file is kept aside (1.2).** Quit Navpaky, replace the content of `words.json` with `{ broken`, start Navpaky.
  Expected: Navpaky starts as usual; `words.json.bak` holds `{ broken`.
  Observed:

## add-tray-and-settings-ui

Written against the head of the `add-tray-and-settings-ui` PR. The automated `tray-and-settings` set covers the tray Language, a setting applying at once, the single settings window, the indicator and the sound; these steps cover what needs eyes, ears, real apps or a sign-out. Use a Debug build of `src/Navpaky.App` with English (US) and Russian installed. Pin the Navpaky icon to the visible part of the notification area first (Settings → Personalization → Taskbar → Other system tray icons).

- [x] **Keycap look (2.1).** Run `dotnet test tests/Navpaky.App.Tests` and open `tests/Navpaky.App.Tests/bin/Debug/net11.0-windows/keycap-sheet.png`.
  Expected: every row reads "EN" at 16, 20, 24 and 32 px; paused has an amber edge, off a faded legend, paused-itself a red edge and dot; the dark rows suit a dark taskbar.
  Observed: Matches the spec. The owner wants the tray icons redesigned: its own change, not a fix here.
- [x] **Tray icon and menu (2.2).** Click the tray icon with the left and then the right button. Try each item: Auto Correction off and on, Pause → For 15 minutes then Resume, Pause → Until Navpaky restarts then quit and start Navpaky, "Turn off in Notepad" after typing in Notepad (and "Turn on in Notepad" after), Settings, About, Quit. Hover the icon while paused.
  Expected: the menu opens on both clicks and follows the Windows theme; each item does what it says; the icon's edge turns amber while paused and the legend fades while off; the tooltip says how many minutes remain; the pause until restart ends with the restart; Check for updates is greyed out (Statistics opens the statistics window since add-statistics-and-diagnostics; since add-auto-update-and-installer the update item works when Navpaky was installed by its installer); the icon shows "RU" while typing in Russian.
  Observed: On the first try a menu item took effect only after more than 10 s (Pause, Quit); not reproduced on later tries (Settings, About, Pause by mouse and keyboard all at once). No Incident.
- [x] **Pause ends while the menu is open (2.2).** Pause → For 15 minutes, then 14 minutes later open the tray menu, move to Resume with the arrow keys and leave the menu open past the end of the Pause (the menu refreshes every 20 s). Close the menu and open it again.
  Expected: while open, the menu keeps its items and the highlighted Resume; after reopening it shows Pause instead of Resume.
  Observed:
- [x] **Sensitivity (3.2).** In Correction, pick Cautious and type a short wrong-layout Word such as "yt" + Space in Notepad; pick Aggressive and type it again.
  Expected: the change applies to the next Word without restarting Navpaky (report what each setting did).
  Observed:
- [x] **Hotkey page (3.3).** Pick Win+Space, then record Win+Space with "My own combination", then record Ctrl+Alt+Space.
  Expected: Win+Space shows the warning that it takes over the Windows layout shortcut and keeps the previous Hotkey until "Use it anyway"; "Pick another" keeps the previous one; Ctrl+Alt+Space becomes the Hotkey at once and works in Notepad.
  Observed: Finding (task 2.3): "My own combination" does not record Ctrl+Alt+Space and keeps the previous combination, shown as "Ctrl+Shift+0x6B" (a raw key code instead of a key name). The Win+Space warning, "Use it anyway" and "Pick another" pass. Re-run on 4d98b6c (task 2.3): pass, Ctrl+Alt+Space records (another app had it as a global hotkey; Navpaky now takes it from its keyboard hook) and the conflict warning shows.
- [x] **Apps and words (3.4).** Add Windows Terminal with "Add a running app", add a program with "Choose a program…", remove both. Add and remove a Protected Word and a Learned Word (with a language).
  Expected: added apps show their name and icon and Navpaky stays off in them; removed ones correct again; added words appear at once and change the next Word as the word-learning spec says; removed ones disappear; `words.json` matches after Navpaky quits.
  Observed: Passes with "Add a running app". Finding (task 2.4): a program chosen with "Choose a program…" as C:\Windows\notepad.exe does not exclude Notepad: on Windows 11 that file starts the Store Notepad, whose path differs.
- [x] **Accessibility (3.5).** Fill in [settings-accessibility.md](settings-accessibility.md).
  Observed: Finding (task 2.5): with the Ukrainian interface Narrator reads "////" for each Settings section (icon glyphs). The other Narrator rows wait for the re-check after task 2.10. Re-run on b50d5bb (tasks 2.5, 2.10): every Settings control has its name and no icon glyph reaches Narrator (SettingsAutomationTests); with the English interface Narrator reads names correctly. Narrator cannot speak Ukrainian on this PC: only an English voice is installed and Windows ships no Ukrainian one, so the Ukrainian names and Narrator's own Ukrainian position text ("Елемент 2 з 6") come out garbled. Environment limit.
- [x] **Indicator in real apps (4.1).** Type "ghbdtn" + Space in Notepad, then in VS Code, then in a browser text box.
  Expected: in Notepad the badge appears just below the caret; in VS Code and the browser (no system caret) it appears next to the mouse pointer; typing goes on without a pause or lost key; with "Show animations in Windows" off the badge disappears without fading.
  Observed: Finding (task 2.6): the badge sits in an opaque box of about 460x320 px (light or dark grey) in every app. Placement: under the caret in Notepad and the browser, next to the pointer in VS Code. No pause, no lost keys, no fade with animations off. Re-run on 438164f (task 2.6): pass, small badge at the Notepad caret, next to the pointer in Firefox (no system caret there).
- [x] **Sounds (4.2).** In General, preview each of the three sounds, turn the sound on and correct a Word, then press Ctrl+Z.
  Expected: each preview plays its own sound; one sound per Correction, none for the Undo.
  Observed: Finding (task 2.7): Preview plays only every second or third press, and only the bell sound is ever heard; the other two are silent on Preview. One sound per Correction, none on Undo: pass. Deferred (owner decision 2026-11-18): plays on the Realtek speakers; on the LG monitor's DisplayPort audio sounds are still dropped at random after four attempts (design, Known limitations).
- [x] **Launch at sign-in (4.3).** Turn on "Start Navpaky when I sign in to Windows", sign out and sign in. Then turn Navpaky off under Task Manager → Startup apps and open Settings.
  Expected: Navpaky is running with its tray icon after sign-in; after the Task Manager change the switch shows off; turning it on again starts Navpaky at the next sign-in.
  Observed:

## add-statistics-and-diagnostics

Written against the head of the `add-statistics-and-diagnostics` PR. Unit tests cover the counters, the Incident log, the word-analysis log (including its ACL) and the export text; these steps cover what needs eyes. Use a Debug build of `src/Navpaky.App` with English (US) and Russian installed. Data lives in `%LOCALAPPDATA%\Navpaky`.

- [x] **Statistics window with seeded data (4.1).** Quit Navpaky and save this as `stats.json` (change both dates to today and yesterday): `{"version":1,"days":[{"day":"2026-11-15","counts":{"wordsAnalysed":30,"autoCorrections":4,"undos":1,"keepDecisions":26,"correctDecisions":4},"durations":null},{"day":"2026-11-16","counts":{"wordsAnalysed":10,"manualCorrections":1},"durations":null}]}`. Start Navpaky and choose Statistics in the tray menu. Then type "ghbdtn" + Space in Notepad and press Refresh.
  Expected: Today shows 10 Words analysed and 1 correction; Last 30 days shows 40 Words analysed, 5 corrections, 1 undo and 20 % undone; durations show "—" until the new correction, then a few milliseconds; choosing Statistics again brings the same window forward; the window follows the Windows theme and a screen reader reads each row's name.
  Observed: Seed dates were a day off (run on 2026-11-17), so Today showed only real typing; every total matched seed plus typing.
- [x] **Statistics off (1.2, 4.1).** In Settings → Diagnostics and privacy turn "Keep statistics" off, open Statistics, then quit Navpaky.
  Expected: `stats.json` is gone at once; the window shows zeros; nothing is counted until the switch is on again.
  Observed:
- [x] **Word-analysis log (3.2, 3.3).** Turn the word-analysis log on, type "ghbdtn" + Space and "hello" + Space in Notepad, then open `analysis\analysis-<today>.log` and the file's Properties → Security. Turn the log off.
  Expected: two lines with the Words, their Russian Renderings and Correct / Keep; Security lists only your account and SYSTEM; after turning off, the `analysis` folder holds no log file.
  Observed: A Word typed within 2 s of the owner's own Layout Switch was neither corrected nor logged, as the auto-correction spec requires. Owner decision: keep the rule, make its setting text clearer (task 2.8).
- [x] **Export dialog (4.3).** Open Settings → Diagnostics and privacy → Export diagnostics…, read the preview, tick and untick "Include word-analysis log", choose Save to file, accept the suggested Desktop name, open the saved file; then choose Copy and paste into Notepad.
  Expected: the preview shows versions, Layouts, settings, statistics and Incidents with `%USERPROFILE%`, `%USERNAME%` and `%COMPUTERNAME%` in place of your folder, name and PC name, and no typed words unless the box is ticked; the saved file and the pasted text equal the preview character for character.
  Observed: Notes: the word-analysis part of the preview is tab-separated, so columns misalign and the decision runs into the Rendering, and long lines are cut with no scroll (task 2.9); 17 SlowHookCallback Incidents over two days (task 2.9 looks at them).
- [x] **Open item: analysis-log write on the worker thread.** With the opt-in word-analysis log on, a slow disk write (> 150 ms) can let a later key overtake a held Trigger Key; evaluate whether to move the write off the worker thread (CodeRabbit follow-up on PR #24).
  Observed: Decision (owner): move the write off the worker thread (task 2.9).
- [x] **Open item: expired analysis-log days while idle.** Days older than 7 are deleted on start, when the log is turned on and on the first write of a new day; with the log on and no typing for days, an expired file stays until then. Evaluate a periodic prune (CodeRabbit finding on PR #25).
  Observed: Decision (owner): keep as is, no periodic prune.
- [x] **Failed delete when the log is turned off.** Fixed by PR #26 (CodeRabbit finding on PR #25): Navpaky now retries files it could not delete. With the log on and a few Words typed, hold today's `analysis\analysis-<today>.log` open (PowerShell `$f = [IO.File]::Open($path, 'Open', 'Read', 'None')`), turn the log off, then release it (`$f.Close()`) and wait a few seconds.
  Expected: right after turning off, the held file is still there and every other log file is gone; a few seconds after the release the held file is gone too.
  Observed: Run from a Start-menu PowerShell (the Claude app terminal sees a virtualized AppData).

## add-auto-update-and-installer

Written against the head of the `add-auto-update-and-installer` PR. Unit tests cover the data folder, the version gate, the update scheduler, the tray item text and the update manager against a fake feed; these steps need an installer and a person. Build packages as `docs/release.md` describes ("Local test build"); use a standard (non-administrator) Windows account and a machine without an earlier Navpaky install. The update steps need a Debug build packed twice (for example 0.1.0 and 0.2.0) into one local feed folder and signed with the test certificate from `docs/release.md`, started with `--update-feed <folder> --update-pin "<test subject>" <test CA thumbprint>`.

- [x] **Per-user install (2.1).** Run `navpaky-app-win-Setup.exe`.
  Expected: no UAC prompt; Navpaky starts with its tray icon; "Navpaky" appears in the Start menu and in Settings → Apps → Installed apps; files are under `%LOCALAPPDATA%\navpaky-app`, settings and word lists under `%APPDATA%\Navpaky`, other data under `%LOCALAPPDATA%\Navpaky`.
  Observed: Notes (task 2.12, 2.11): the welcome window scrolls with the wheel only over its scroll bar; the exe and the Installed apps entry have no icon; the publisher reads "navpaky-app".
- [x] **Update from a local feed (2.2).** Install 0.1.0 (Debug), quit it, start `%LOCALAPPDATA%\navpaky-app\current\Navpaky.App.exe --update-feed <folder> --update-pin "<test subject>" <test CA thumbprint>` with 0.2.0 in the folder, open the tray menu; choose "Restart to update". The restarted Navpaky uses GitHub Releases again, so quit it, start it once more with the same `--update-feed` and `--update-pin` arguments, and choose the item again with no newer version.
  Expected: the item reads "Checking for updates…", then "Restart to update"; Navpaky restarts as 0.2.0 (About page); the next check says "Navpaky is up to date"; with "Check for updates automatically" off, no check runs at start.
  Observed: The first try said "up to date": the installer-started Navpaky was still running, so the second launch with --update-feed exited without notice (task 2.13). Not checked: no check at start with automatic checks off.
- [x] **Update keeps user data (2.3).** Before the update above, change a few settings, add a Protected Word, turn on "Start Navpaky when I sign in to Windows" and type a few Words for statistics.
  Expected: after the restart into 0.2.0 the settings, the Protected Word and the statistics are unchanged, and Navpaky still starts at the next sign-in.
  Observed:
- [x] **Tampered and unsigned packages (3.2).** In the local feed, replace the 0.2.0 `.nupkg` with a copy that has one byte changed (keep `releases.win.json`), and choose "Check for updates". Then restore a 0.2.0 package packed without signing (checksums updated by `vpk pack`) and check again.
  Expected: both times the item reads "Could not check for updates", 0.1.0 keeps running, `%LOCALAPPDATA%\navpaky-app\packages` holds no 0.2.0 package, and `%LOCALAPPDATA%\Navpaky\incidents.jsonl` gains `UpdateChecksumFailed`, then `UpdateSignatureFailed` with `SignatureVerdict.NotSigned`.
  Observed: Note (task 2.8): the tray item reads "Turn off in Windows Terminal Host" (process description) instead of the app name.
- [x] **Uninstall, keeping data (4.1).** With Navpaky installed and "Start Navpaky when I sign in to Windows" on, uninstall it from Installed apps, wait a minute before answering the question that appears, and answer No.
  Expected: Navpaky closes; `%LOCALAPPDATA%\navpaky-app`, the Start menu entry and the Run entry (Task Manager → Startup apps) are gone; `%APPDATA%\Navpaky` and `%LOCALAPPDATA%\Navpaky` are still there; installing again picks up the old settings and word lists.
  Observed: After reinstalling, "Start Navpaky when I sign in" is off although it was on: uninstall removes the Run entry. Owner decision: restore it through an install-time question, in its own change.
- [x] **Uninstall, deleting data (4.1).** Uninstall again and answer Yes.
  Expected: neither `%APPDATA%\Navpaky` nor `%LOCALAPPDATA%\Navpaky` exists and Navpaky does not start at the next sign-in.
  Observed:
- [x] **Uninstall with a locked data file (4.1).** Install again, open `%APPDATA%\Navpaky\settings.json` in a program that locks it (for example Excel, or PowerShell `[IO.File]::Open($path, 'Open', 'Read', 'None')`), uninstall and answer Yes.
  Expected: after a few seconds a warning names the folder to delete by hand; once the lock is released the folder can be deleted.
  Observed:
- [x] **Open item: reinstall while the uninstall question is open.** The data question deletes `%LOCALAPPDATA%\Navpaky` on Yes without checking whether Navpaky was installed again while it was open, so a new installation's data could be lost. Evaluate an installation marker check before deletion (CodeRabbit finding on PR #32, deferred by orchestrator decision).
  Observed: Decision (owner): check the installation marker before deleting data (task 2.12).
- [x] **Release environment and dry run (4.2).** Owner: create the `release` environment limited to `v*` tags with the `VPK_SIGN_PARAMS` secret (`docs/release.md`, One-time setup). After the change is on `main`, run Release by hand with version `0.0.1`.
  Expected: the run passes, its Pack log says no signing parameters were provided, it creates no release, and the artifact holds `navpaky-app-win-Setup.exe` and the `.nupkg`.
  Observed: Run on main: green, no release, artifact with Setup and .nupkg. Finding (task 2.12): Pack warns "No architecture specified with --runtime, defaulting to x86" while publish uses win-x64.
- [x] **Local signed test build (4.3).** Follow `docs/release.md` → Local test build on a clean checkout without help.
  Expected: two signed packages in one feed folder, which the update steps above use; note any step that needed guessing.
  Observed: Notes (task 2.14): the "keep a copy" step names no place (the C:\ root is not writable for a standard user), and the doc does not say to clear the publish folder between the two versions.


## add-onboarding

Written against the head of the `add-onboarding` PR. Unit tests cover when the welcome opens, the first-start sign-in default, the choices, the Layout notice, the one-time tip and the location classifier; the automated `onboarding` set covers the welcome opening at first start, the try-it Correction and its confirmation, and reopening from the tray. These steps need eyes, a physical keyboard or an installed build. Use a Debug build of `src/Navpaky.App` with English (US) and Russian installed unless a step says otherwise. To see the first start again, quit Navpaky and delete `%APPDATA%\Navpaky\settings.json`. The location steps need a Release build: since publish-as-folder the Release workflow publishes a folder (`dotnet publish src/Navpaky.App -c Release -r win-x64 --self-contained -o <folder>`), so copy the whole folder for each location. The step that runs Navpaky from inside a ZIP needs a one-file publish instead (`-p:PublishSingleFile=true -p:IncludeAllContentForSelfExtract=true`; without the second flag WPF 11 crashes at start), because Explorer's ZIP view extracts only the exe; released builds no longer ship as one file. Since add-final-acceptance the tray item was named "Getting started with Navpaky" ("Знайомство з Navpaky"); since redesign-visual-identity it is "First steps" ("Перші кроки") and the welcome has three steps.

- [x] **Look and keyboard (2.1).** At a first start, look at the welcome window in light mode, then switch Windows to dark mode (Settings → Personalization → Colors) with the window open. Then use only the keyboard: Tab through every control and press Space or Enter on each.
  Expected: keycap, description, Undo hint, privacy statement, try-it field, Auto Correction and sign-in switches, Hotkey choice, tray tip and Done read well in both modes and follow the switch at once; every control is reachable in reading order with a visible focus mark; Enter or Space on a focused Done closes the window, while Enter in the try-it field does not; Narrator reads the try-it hint with the field.
  Observed: Finding (task 2.10): themes, Tab order and Enter pass; with the Ukrainian interface Narrator reads only the English words and skips Cyrillic. Re-run on b50d5bb (task 2.10): window languages follow the interface (test); Narrator cannot speak Ukrainian on this PC, no Ukrainian voice. Environment limit.
- [x] **Try it with the physical keyboard (2.2).** At a first start, with English (US) active, type "ghbdtn" and Space in the try-it field.
  Expected: the field shows "привет ", the Layout is Russian and the green confirmation appears; no "Navpaky corrected a word" notification follows.
  Observed:
- [x] **Tray item (2.4).** Complete the welcome, then open the tray menu with a click on the Navpaky icon.
  Expected: the menu lists "First steps" (before redesign-visual-identity: "Welcome and setup") above "About Navpaky"; choosing it opens the welcome window with the current settings, and choosing it again while open brings the same window to the front.
  Observed:
- [x] **One Layout installed (2.3).** Remove every Layout but English (US) (keep a note to add Russian back), then open "First steps" ("Welcome and setup" before redesign-visual-identity) from the tray. Choose "Open language settings". Add Russian back.
  Expected: an amber notice says Navpaky needs at least two Layouts; the button opens Settings → Time & language → Language & region; once Russian is back the notice disappears without reopening the window.
  Observed:
- [x] **One-time notification (2.5).** Complete the welcome, then in Notepad type "ghbdtn" and Space; type "ghbdtn" and Space again; quit and start Navpaky and correct once more.
  Expected: only the first Correction shows the Windows notification "Navpaky corrected a word — Press Ctrl+Z to undo."; later ones, also after the restart, show none.
  Observed: Passes with Do Not Disturb off. Finding (task 2.11): with Do Not Disturb on, the tip was marked shown although Windows showed nothing, so it never came again.
- [x] **Closing without changes (spec: launch at sign-in default).** At a first start close the welcome window with its X without changing anything; open Task Manager → Startup apps.
  Expected: Navpaky is listed and enabled; the welcome does not open at the next start.
  Observed:
- [x] **Run from inside a ZIP (3.1).** Zip the Release publish folder, open the ZIP in Explorer and double-click `Navpaky.App.exe` inside it (choose Run if Explorer asks). Choose Install.
  Expected: a "Navpaky is not installed" message says this copy stops working when removed and offers Install and Not now; Install opens the latest release page in the browser (no setup in the ZIP). Repeat with `navpaky-app-win-Setup.exe` placed next to `Navpaky.App.exe` in the ZIP: Install starts that setup.
  Observed: Finding (task 2.14): the ZIP held a plain multi-file publish; Explorer extracts only the exe, which fails at once (Navpaky.App.dll missing), so no warning can show. Release builds publish a single file; the step now does the same. Re-run on 0.3.1 (2c31514; this path unchanged since) with a single-file publish: pass, the "not installed" message with Install and Not now.
- [x] **Run from Downloads and from the installed location (3.1).** Copy the publish folder to your Downloads folder and start it there; then install Navpaky with its setup and start the installed one.
  Expected: the Downloads copy shows the warning; the installed Navpaky shows none.
  Observed:
- [x] **Release build moved while running (3.2).** Start the Release build from a folder of its own, then rename `Navpaky.App.exe` in Explorer (Windows does not let a folder be renamed while an exe in it runs).
  Expected: within a minute "Navpaky's files were moved or deleted" explains that Navpaky will not start again and offers Install; Navpaky keeps correcting until you quit it.
  Observed: Finding (task 2.14): Windows does not let a folder be renamed while the exe in it runs; renaming the exe file instead showed the notice with Install and Close. Passes with the step as now written (rename the exe), on 1955903.

## add-telemetry

Written against the head of PR #39. Precondition for the network checks: set the endpoints in `src/Navpaky.App/Telemetry/TelemetryEndpoints.cs` to a test backend (none exists yet, so a shipped build sends nothing) and capture traffic with a local HTTPS proxy such as Fiddler, trusting its root certificate only for this test.

Since `hide-telemetry-until-backend` (1.1.0) none of these controls is shown while its endpoint is unset. All items here wait for a server and are run again, the ones passed by eye included, in the change that sets the first endpoint.

- [x] **Welcome consent (4.2).** Start with a fresh data folder; in the welcome window look at the diagnostics checkbox, then close the window without ticking it.
  Expected: the checkbox reads "Send anonymous crash reports and daily usage counts…", is unticked, and the proxy shows no request from Navpaky.
  Observed: Visual only (no test backend).
- [x] **Settings toggles (4.2).** Open Settings → Diagnostics and privacy.
  Expected: "Send crash and freeze reports" and "Send daily usage counts" switch independently, the note under them states what reports carry, and the page reads well in light and dark themes and with Narrator.
  Observed: Visual only (no test backend).
- [x] **Email sign-up (3.3).** With the proxy running, enter an invented address, tick "Tell me about new versions" and press Sign up.
  Expected: exactly one request to the sign-up endpoint with that address and purpose; the field empties and the thanks message shows; `sent.jsonl` in the data folder does not contain the address.
  Observed: Not run: no telemetry test backend. Deferred (owner decision 2026-11-18) to the first telemetry test backend: none exists yet.
- [x] **Show what was sent (4.1).** With usage counts on, wait for the daily digest (or set the delay low in a debug build), then expand "Show what was sent".
  Expected: the last entry equals, byte for byte, the request body the proxy captured.
  Observed: Not run: no telemetry test backend. Deferred (owner decision 2026-11-18) to the first telemetry test backend: none exists yet.

## add-ui-localization

Written against the head of PR #41. The interface has English and Ukrainian only (owner's decision); there is no Russian interface. Unit tests cover the default mapping, plural forms, translation completeness, that XAML shows no literal text, and that bound text follows a language change. Record the sign-off of 3.1 (reviewer, date, build) in `docs/manual-tests/localization.md` when these pass.

- [x] **Native-speaker review (3.1).** A native Ukrainian speaker reads every string of `src/Navpaky.App/Strings.uk.resx` in place: the tray tooltip and menu, each settings page, statistics, export, welcome, the correction tip, the location and moved notices, and the uninstall questions.
  Expected: wording is natural and consistent (one term per concept, such as "розкладка", "виправлення", "гаряча клавіша"); nothing reads as machine translation.
  Observed: Passes except the tray item "Вітання та налаштування", which reads like the Settings item: rename (task 2.8).
- [x] **Layouts in Ukrainian (3.1).** With the interface in Ukrainian, open every window and settings page at 100 % and 150 % scaling.
  Expected: no text is cut off, overlaps or forces a horizontal scroll bar; buttons fit their labels.
  Observed: Finding (task 2.8): the Settings section list cuts "Діагностика та конфіденційність" and shows a horizontal scroll bar; everything else fits at 100 % and 150 %. Re-run on 359c730 (task 2.8): pass, the section list fits its longest name with no scroll bar.
- [x] **Default language (1.1).** Start Navpaky with `"uiLanguage"` absent from `settings.json` on Windows with the display language Ukrainian, then Russian, then German (or English).
  Expected: Ukrainian, Ukrainian, English.
  Observed: Not run (owner decision): unit tests cover the mapping, and "Як у Windows" gave Ukrainian in Live switching.
- [x] **Live switching (2.4).** Open Settings, Statistics and the welcome window. In Settings → General pick English, then Українська, then Як у Windows.
  Expected: each pick changes the text of all three open windows, the section list, the combo boxes (including the selected entry), the tray tooltip and the tray menu at once, without a restart; the choice persists after a restart.
  Observed:
- [x] **Plural forms (1.2).** In Ukrainian, pause for 15 minutes and hover the tray icon as the time runs down.
  Expected: "залишилося 15 хвилин", … "залишилося 2 хвилини", "залишилася 1 хвилина".
  Observed:
- [x] **Uninstall questions (installer prompts).** Uninstall Navpaky on Ukrainian or Russian Windows.
  Expected: the questions about deleting data are in Ukrainian. They follow the Windows display language, not the setting picked in Navpaky (uninstall does not read settings).
  Observed: Note (task 2.12): the "removal complete" box appears together with the keep-data question; the question should come first. Re-run on 0.3.2 (b50d5bb, task 2.12): pass, Velopack's progress box stays during the open question and "removal complete" shows only after the wait; after No and a reinstall the settings were kept.
- [x] **Screen reader.** With Narrator, move through the language combo box and the settings section list in both languages.
  Expected: each entry is read by its text in the current language, not by a type name.
  Observed: Moved to the re-check after task 2.10. Re-run on b50d5bb: closed as the same environment limit as Accessibility (no Ukrainian Narrator voice).

## rename-to-navpaky

Written against the head of the `rename-to-navpaky` PR. Uninstall any test install of the old Rekey (`%LOCALAPPDATA%\key-switcher`) first and turn off its "Rekey" entry under Task Manager → Startup apps if one is left. Build packages as `docs/release.md` describes ("Local test build").

- [x] **Install under the new name (1.1, 1.2).** Run `navpaky-app-win-Setup.exe`.
  Expected: the installer and Settings → Apps → Installed apps say "Navpaky" (publisher Pavlo Yeremenko); the Start menu entry reads "Navpaky"; files are under `%LOCALAPPDATA%\navpaky-app`; settings appear under `%APPDATA%\Navpaky` and statistics under `%LOCALAPPDATA%\Navpaky` after the first change; the tray tooltip, About page and welcome window say Navpaky in English and in Ukrainian.
  Observed: pass on c435388 (0.4.0) and 7c187ac: Installed apps reads "Navpaky", publisher "Pavlo Yeremenko" (after de7c796); icon, Start menu, tray, both data folders, settings and word lists carried over.
- [x] **Start at sign-in (1.1).** Turn on "Start Navpaky when I sign in to Windows", then sign out and in.
  Expected: Task Manager → Startup apps lists Navpaky and Navpaky is running after sign-in.
  Observed: pass on c435388.
- [ ] **Single instance (1.1).** With Navpaky running, start `Navpaky.App.exe` a second time.
  Expected: the second start exits and one tray icon remains.
- [x] **Uninstall keeps data apart (1.1).** Uninstall and answer No to deleting data.
  Expected: `%LOCALAPPDATA%\navpaky-app` is gone and both `%APPDATA%\Navpaky` and `%LOCALAPPDATA%\Navpaky` are still there.
  Observed: pass on c435388: both data folders kept.
- [x] **Uninstall deleting data (5.1).** Install, start and quit Navpaky once, uninstall, and answer Yes to deleting data within a few seconds.
  Expected: no message says Navpaky was installed again; "removal complete" follows at once; `%APPDATA%\Navpaky`, `%LOCALAPPDATA%\Navpaky` and `%LOCALAPPDATA%\navpaky-app` are all gone.
  Observed: failed on c435388 (reported as a reinstall, data kept; fixed in 7c187ac, design D8); pass on 7c187ac: both data folders and the install root deleted.
- [ ] **Reinstall while the question is open (5.1).** Uninstall, leave the data question open for more than a minute, run the setup again, then answer Yes.
  Expected: a message says Navpaky was installed again and its settings and word lists were kept; both data folders are still there.

## upgrade-to-dotnet-11

- [ ] **Watchdog and focus after sleep (keyboard-capture, Input timing survives sleep).** With Navpaky running, put the PC to sleep for at least a minute and wake it. Select English (US), type "ghbdtn" + Space in a Notepad window, switch with Alt+Tab to a second Notepad window, select English (US) again and type the same keys.
  Expected: both become "привет " as before sleep; the diagnostics page shows no new hook-drop Incident.
- [ ] **Updater from .NET 10 to .NET 11 (auto-update).** Follow `docs/release.md`, Local test build: sign and pack 0.4.2 from 7c187ac and 0.4.3 from the merged `upgrade-to-dotnet-11` into the test feed, install 0.4.2 and start it with `--update-feed` and `--update-pin`.
  Expected: it finds 0.4.3, verifies the signature, applies it and restarts as 0.4.3 with settings and word lists kept.

## redesign-visual-identity

Written against the head of the `redesign-visual-identity` PR. Unit tests cover the settings shapes, the sound clips, the keycap colours, the brand fonts and accent, the indicator marks, the section scrolling, the welcome steps, the splash script and the quick panel's model. The owner approved the look in an interactive prototype; these steps check the built app against it in both themes (switch Windows between light and dark for each). Use a Debug build with English (US), Ukrainian and Russian installed.

- [ ] **Launch splash:** start Navpaky. A card in the middle of the screen types "Navpaky" in red with a dotted underline, it turns into a green "Привіт" (Ukrainian interface) or "Hello" (English) with a pill in the corner, then fades within about three seconds. Typing in Notepad during the splash goes to Notepad. With "Animation effects" off in Windows, the card shows the greeting without motion.
- [ ] **App icon:** File Explorer, the Start menu and Settings → Apps show the Q ⇄ Й mark; the About section and the welcome window show it too.
- [ ] **Tray keycap:** on a light taskbar the active key is white with a black skirt and a red lip; on a dark taskbar it is sapphire with gold; paused is amber, off is grey with a faded code, stopped after failures is crimson with a dot; at 100 %, 125 %, 150 % and 200 % scaling the code stays readable.
- [ ] **Quick panel:** a left click on the tray icon opens the panel above the tray; a right click opens the menu. The Language key closes the panel and switches the Layout of the app you typed in (the tray shows the new code). With "Let me use a different input method for each app window" on: type in app A with EN, switch to app B with UK, open the panel and press the Language key once; app B switches from UK to EN at the first press. Auto Correction, the current-app switch ("In Telegram" while typing in Telegram), Sensitivity, every Pause button (a second click resumes), the sound and indicator switches work at once. The statistics strip opens Statistics and is hidden when statistics are off. Esc and a click elsewhere close it.
- [ ] **Tray menu:** "First steps" / "Перші кроки" with a magic-wand icon opens the welcome window at step 1.
- [ ] **Welcome:** three steps with Back, Next and Done; the try-it field on step 2 corrects "ghbdtn"; closing at any step does not open it again at the next start.
- [ ] **Settings:** one scrolling page with Grunt Grotesk headings and a card per section; choosing a section scrolls to it, scrolling moves the highlight; Tab and arrow keys reach every control with a visible focus.
- [ ] **Brand colours:** switches, the selected section marker and primary buttons are red in the light theme and blue in the dark theme; text is Inter.
- [ ] **Cursor indicator:** pill (default), tag and underline each appear next to the caret after a Correction and fade; the choice in General shows a preview of each.
- [ ] **Sounds:** each of the twelve sounds previews from General; with "Navpaky" chosen, a Correction into Ukrainian plays a rising pair and one into English a falling pair.
- [ ] **Licences:** the install folder holds `Fonts/OFL-Inter.txt` and `Fonts/OFL-GruntGrotesk.txt`.

## add-install-wizard

Written against the head of the `add-install-wizard` PR. Unit tests cover the folder rules, kept-data detection, the hand-off file, the install hook, the setup runner against a stub setup, Start-fresh backups and every page's buttons; these steps need a real install. Use a throwaway Windows 11 VM (Hyper-V, checkpoint `clean-os`, and the scripts of the 2026-11-24 run) with a standard user account, and a wizard built and test-signed as `docs/release.md` "Local test build" describes. Revert to `clean-os` between scenarios unless a step builds on the one before.

**Run of 2026-11-25** (Hyper-V VM NavpakyLab, Windows 11 26300 uk-UA, standard user NavpakyTest, wizard and Debug pack of commit 2fe6f89 test-signed with a throwaway CA). The extra drives were T: (1 GB) and S: (100 MB), since D: and E: held DVDs. The wizard was driven through UI Automation in the user's session, and screenshots and logs were kept outside the repo. No UAC or credential prompt appeared in any scenario. Findings, apart from the per-item notes:
- **Fixed during the run (2fe6f89):** the hook took the install root from `AppContext.BaseDirectory`, which a single-file app that extracts native libraries places under `%TEMP%`. The sign-in entry and the remembered folder pointed into `%TEMP%`, and Velopack's desktop link stayed although the shortcut was off.
- **Fixed afterwards (task group 9, rechecked in the VM on 2026-11-25 with the build of 6768b7c):**
  - **Hook timeout on a never-seen binary (6768b7c).** Velopack gives the install hook 30 s, and Defender's scan of a freshly written `Navpaky.App.exe` made it miss that limit 2 times in 9 installs. The wizard reported "install failed" although the app was installed. The wizard now runs the hook again itself. Recheck: the hook process was suspended so that Velopack logged "timed out after 30s and was killed"; the wizard reached Done after 42 s, with the sign-in entry, the settings and no desktop link.
  - **Space needed (4a39f59).** The page said "about 82 MB", while Velopack refuses below its package's compressed plus extracted size plus 50 MB (297.92 MB). The page now reads that figure from the embedded setup. Recheck: it shows "about 298 MB" and refuses the 90 MB drive.
  - **Plain-setup desktop link (621d67d).** The pack now uses `--shortcuts StartMenuRoot`. Recheck: after the plain setup there is no desktop link, and the Welcome's switch reads Off.
  - **Welcome step 3 at 1024×768 (182be68).** Recheck: the window spans y 36–720 of a 720 px work area, and Done is visible.
  - **Unreadable-settings claim (dbf3820).** Recheck: with only an unrelated folder in `%LOCALAPPDATA%\Navpaky`, Welcome back lists nothing false. Its "Everything stays as it was:" line is then followed by an empty list, a cosmetic leftover.

- [x] **New install with defaults.** Run `NavpakySetup.exe`, keep every default, Finish.
  Expected: no UAC prompt and no Velopack window; the pages are Language, Licence, Folder, Options, Installing, Done (step counter "of 6"); Next on Licence is off until the box is checked; Navpaky starts from `%LOCALAPPDATA%\Programs\Navpaky`, appears in Installed apps and the Start menu, starts at the next sign-in, and opens the Welcome with no language, sign-in or shortcut questions.
  2026-11-25: pass after the 2fe6f89 fix. The Run entry is `<root>\Navpaky.exe`, and the Welcome's step 3 holds only the Hotkey and the telemetry switch. The sign-in start was checked through the Run entry; no actual sign-in was done.
- [x] **Language.** On a uk-UA Windows pick English on the first page.
  Expected: every wizard text switches at once; after the install Navpaky's interface is English.
  2026-11-25: pass; the folder picker's title also follows.
- [x] **Custom folder and shortcut.** Pick `D:\Tools` (or another drive), turn the shortcut on, uncheck "Start Navpaky now", Finish.
  Expected: the Folder page shows `D:\Tools\Navpaky`, the space needed and free; Navpaky is not running, yet the desktop shortcut starts it, sign-in start is on and the chosen language applies.
  2026-11-25: pass with `T:\Tools`. The first attempt hit the hook timeout, and Retry passed.
- [x] **Refused folders.** Pick a folder holding a text file, then `%LOCALAPPDATA%\Navpaky\Tools`, then a folder under `C:\Program Files`.
  Expected: Next is off with "not empty", "Navpaky's data folder" and "administrator rights" in turn; the text file is unchanged.
  2026-11-25: pass. A folder holding a file is accepted, because the wizard installs into a new `Navpaky` subfolder of it. "Not empty" appears when that `Navpaky` subfolder already holds a file, and the file is unchanged.
- [x] **Remembered folder.** After the custom-folder install, uninstall keeping data and run the wizard again.
  Expected: the Folder page proposes `D:\Tools\Navpaky`, and Change… still works.
  2026-11-25: pass (`T:\Tools\Navpaky`).
- [x] **Not enough space.** Attach a small virtual disk (for example 100 MB) and pick a folder on it.
  Expected: Next is off and the page shows the space needed.
  2026-11-25: pass on the 100 MB drive (90 MB free). The page reads "needs about 82 MB, free 90 MB" and refuses; see the space finding above.
- [x] **Reinstall over an existing install.** Install with the plain `navpaky-app-win-Setup.exe` (folder `%LOCALAPPDATA%\navpaky-app`), then run the wizard.
  Expected: the Folder page shows `navpaky-app`, Change… is off and the page says why; afterwards one Installed apps entry, one copy.
  2026-11-25: pass.
- [x] **Use previous settings.** Change the Hotkey and add an Excluded App, uninstall keeping data, run the wizard and keep "Use previous settings".
  Expected: Welcome back lists the Hotkey, words, apps and statistics; Options show the earlier sign-in and shortcut with "was on/off before"; Navpaky starts with the earlier settings and no Welcome.
  2026-11-25: pass. The Hotkey was set in the Welcome; the Excluded App, one invented learned word and a statistics file were written to the data files.
- [x] **Start fresh.** As above, choose Start fresh, Next, Cancel; then Start fresh, Next, Delete and continue.
  Expected: Cancel returns to the choice and nothing is deleted; after the install no earlier settings, words, statistics or logs remain, no `*.fresh-*` folder is left, and the Welcome opens at step 1.
  2026-11-25: pass; Cancel was checked by file hashes.
- [x] **Install failure.** Start fresh again, and make the install fail (for example lock the install folder with a file open in another process, or end `Setup.exe` in Task Manager while Installing).
  Expected: the page says the install failed, shows the log path, offers Retry and Close; the kept data is back byte for byte; Retry succeeds once the cause is gone.
  2026-11-25: pass twice. Setup was ended before the hook in one case, and Setup and the hook were ended while the `.fresh-*` backup existed in the other; both times the hashes were identical and no backup was left. The first Retry then failed on the space check, and the next one passed after space was freed.
- [x] **Plain Setup.exe fallback.** On `clean-os` run `navpaky-app-win-Setup.exe` instead of the wizard.
  Expected: the Welcome asks the language on step 1 and sign-in and the shortcut on step 3.
  2026-11-25: pass, with two open findings above: the desktop link and the height at 1024×768.
- [x] **Uninstall removes the shortcut.** With the shortcut on, uninstall from Installed apps.
  Expected: the desktop shortcut is gone.
  2026-11-25: pass. The uninstall string from the Installed apps entry was run, and "No" was answered to the data question.
- [x] **Second start.** Double-click `NavpakySetup.exe` twice quickly.
  Expected: one wizard window, brought to the front.
  2026-11-25: pass; there was one process and one window.
- [x] **Cold start time.** On a fresh VM, time from double-click to the first wizard window.
  Expected: about 8 s cold, under 1 s warm; note the numbers.
  2026-11-25: 15.3 s, 12.5 s and 13.3 s cold (the 154 MB bundle with the embedded setup); 0.8–1.0 s warm.
- [x] **Licences.** The Licence page shows the GPL followed by the Inter and Grunt Grotesk font licences.
  2026-11-25: pass. The texts are in this order: the GPL, the Inter OFL from character 36146, and Grunt Grotesk from character 40344.
- [x] **Release dry run.** Run **Release** with **Run workflow**.
  Expected: the artifact holds `NavpakySetup.exe`; the "Sign the install wizard" step is skipped.
  2026-11-24: pass (run 45479093919).

## warn-reinstall-extra-files

Use the same VM, scripts and test-signed builds as add-install-wizard.

- [x] **Reinstall with extra files.** Install Navpaky with the wizard, put a file and a folder into its install folder, and run the wizard again up to the Folder page. Close the wizard; then run it again, check the box and install.
  Expected: the Folder page lists the file and the folder, says the reinstall deletes them, and keeps Next off until "Delete them and reinstall" is checked. Closing keeps both; the confirmed reinstall removes them and installs.
  2026-11-25: pass with the wizard of c15c053 (Hyper-V NavpakyLab, standard user, uk-UA).
  - The Folder page listed `backup` and `notes.txt` with the box off and Next disabled.
  - After closing, both were still there.
  - After confirming, Next was enabled and the reinstall reached Done in 16 s, leaving only `current`, `packages`, `Navpaky.exe` and `Update.exe`.

## add-machine-wide-install

Use the same VM, scripts and test-signed builds as add-install-wizard, with the wizard and the 0.1.0/0.2.0 feed built from this change. On 2026-11-25 the VM check passed the elevated install, the pending update at start, the update while another session ran Navpaky, and the declined and approved uninstall, all driven through PowerShell Direct. The steps below need someone to type an administrator's password or sign in.

Run: 2026-11-25, Hyper-V NavpakyLab, uk-UA, wizard and feed of 60e1940. Lab accounts: NavpakyTest and NavpakyTest2 are standard users and NavConsent is an administrator, all with empty passwords (owner-approved, lab only). Consent came from NavConsent with an empty password; evidence in the private lab evidence folder (`h*`).

- [x] **Over-the-shoulder install.** Sign in as the standard user, choose "For all users" and Install. Type the administrator's password at the prompt, switching it to the English layout first.
  Expected:
  - the prompt names "Navpaky Setup";
  - the wizard reaches Done;
  - Installed apps lists Navpaky once, for every user;
  - the standard user's interface language, sign-in and desktop shortcut follow the wizard;
  - the administrator's own Installed apps shows no second entry.

  2026-11-25: pass. NavpakyTest installed for all users through NavConsent's consent.
  - The prompt named "Navpaky Setup" (verified publisher), and the wizard reached Done in 51 s.
  - Results: the HKLM entry 0.1.0, no HKCU entry for NavpakyTest or NavConsent, only the shared ProgramData link, and Active Setup marked done for NavpakyTest.
  - NavpakyTest's choices applied: sign-in on, no desktop link, language "Same as Windows".
- [x] **Declined prompt at Install.** Same as above, but answer No.
  Expected: the wizard says the install failed and offers Retry and Close; nothing is installed.

  2026-11-25: pass. The page offered Retry and Close, showed no log line (fix 60e1940), and nothing was installed.
- [x] **Second user's first sign-in.** After an all-users install with sign-in on, sign in as a user who never signed in since.
  Expected:
  - Navpaky starts and shows its Welcome window;
  - turning off "Start Navpaky when I sign in to Windows" asks for no administrator;
  - after the next update and sign-in, Navpaky still doesn't start for that user.

  2026-11-25: pass. NavpakyTest2 signed in for the first time.
  - Active Setup ran: HKCU Run was set and Navpaky started with the Welcome.
  - Turning sign-in off in the Welcome raised no prompt and removed the Run entry.
  - After the 0.2.0 update and a sign-out and sign-in, there was still no Run entry, Active Setup did not run again, and Navpaky did not start.
- [x] **Update from the tray while two users are signed in.** **Replaced (design D8):** an all-users install now updates through the wizard. This step and its result are about the earlier in-app update.
  Start from 0.1.0 (restore the checkpoint taken after the install, or uninstall and install 0.1.0 again): the feed offers nothing to a 0.2.0 install. Sign in both accounts and start Navpaky in each. In one session choose "Restart to update" and approve as an administrator.
  Expected:
  - the other user's Navpaky closes;
  - the update applies and the Navpaky that asked for it restarts in the new version;
  - Installed apps shows the new version once.

  2026-11-25: pass. Both standard users were signed in; NavpakyTest2 chose "Перезапустити для оновлення" and NavConsent approved.
  - The prompt names "Velopack 1.2.161", Velopack's own `Update.exe`.
  - NavpakyTest's Navpaky in the other session closed after saving its settings.
  - 0.2.0 applied, and NavpakyTest2's Navpaky restarted.
  - HKLM shows 0.2.0 with one entry; NavConsent has no HKCU entry.
- [x] **Declined update prompt.** **Replaced (design D8):** an all-users install now updates through the wizard. This step and its result are about the earlier in-app update.
  Restore 0.1.0 as above, start Navpaky with the test feed, wait for the update, choose "Restart to update" and answer No.
  Expected: Navpaky comes back in 0.1.0 and still offers the update, and its next start asks for no approval.

  2026-11-29: pass with 23ddb36 (NavpakyLab, NavpakyTest, uk-UA; evidence `j2-*`).
  - After No, Navpaky came back in 0.1.0 about a second later. No prompt followed in 45 s, and the downloaded package stayed.
  - A start through the root launcher and one with the test feed showed no prompt and no `Update.exe`, with the update pending.
  - The tray still offered "Перезапустити для оновлення". This was checked after the start with the test feed, since the Navpaky that came back no longer used it.
- [x] **Uninstall from Installed apps.** Settings → Installed apps → Navpaky → Uninstall, then approve.
  Expected:
  - the prompt names "Navpaky";
  - Program Files\Navpaky, the entry and the shared Start-menu shortcut are gone;
  - the uninstalling user's running Navpaky closes.

  2026-11-25: pass. NavpakyTest2 (standard) used Settings → Інстальовані програми, which listed Navpaky 0.2.0 once, with "Змінити" disabled; NavConsent approved.
  - The prompt named "Navpaky", with the verified publisher.
  - NavpakyTest2's running Navpaky closed. This run doesn't prove that it saved its data: `stats.json` is also written every 60 s, and the exit code wasn't recorded. See the next item.
  - The data question was answered No.
  - After Velopack's completion dialog, Program Files\Navpaky, the HKLM entry, Active Setup and the shared link were gone, and other users' data was kept.
- [x] **Uninstall while another user's Navpaky runs.** An update closes the other user's Navpaky, so after one, switch to that user, start Navpaky again and check that it runs. Switch back without signing out, then uninstall from Installed apps.
  Expected: both users' Navpaky exit with code 0 before Velopack's `Update.exe` starts, words both users counted just before the uninstall are saved on exit, not by the 60 s save, and Program Files\Navpaky is gone. The other user's `stats.json` changes because of those words; that user's other files stay the same. Close the Welcome in both sessions first: if it is still open, closing Navpaky saves `welcomeCompleted`. A Debug build also writes the counters file `word-counts.txt` on exit.

  2026-11-29: **fail** with 23ddb36 (evidence `j3-*`, process exits and file writes logged).
  - The uninstalling user's Navpaky was killed (exit code 1) before the uninstall hook started, and two words it had just counted were lost. Velopack's uninstall stops the processes it finds before it runs the hook.
  - The other user's Navpaky, in a disconnected session, exited with code 0, and its files were unchanged. It had nothing unsaved, so this doesn't show that it saves on exit.
  - Fixed in 677c31c, which closes every Navpaky before it starts the uninstall. That day's rerun stopped before the uninstall because the host disk was nearly full.

  2026-11-30: **pass** with 677c31c (run 2, evidence `p4-*`). Start times, end times and exit codes come from process handles opened while the processes ran.
  - NavpakyTest's Navpaky (disconnected session) ended at 10:54:31.840 and NavpakyTest2's at 10:54:32.737, both with code 0. `Update.exe` started at 10:54:32.782, and Velopack found nothing to kill.
  - Both `stats.json` files were written as the processes ended, with 4 and 3 new words (0 before). The next 60 s save was due about 20 s later.
  - NavpakyTest's `settings.json`, `incidents.jsonl` and `install-id.txt` kept the same hash and time. The only new file was the Debug build's `word-counts.txt`. Program Files\Navpaky, the HKLM entry, Active Setup and the shared link were gone.
  - Run 1 (`n2-*`) also saved both users' words, with the same order and exit codes. NavpakyTest's `settings.json` changed (`welcomeCompleted` and `launchAtSignIn`), because the Welcome was still open. That is why run 2 closed it first.
  - In both runs the other user's Navpaky ended first, so they don't prove that the uninstall waits for it. In a third run (`r2-*`), only that Navpaky was running: it ended with code 0 at 11:06:58.545, and `Update.exe` started at 11:06:58.596. That run was used only for the order; its uninstall wasn't followed to the end.
  - In all three runs, NavpakyTest2's first Navpaky ended with code -1 before the uninstall. The test script had stopped it with `Stop-Process -Force`; it wasn't a crash (evidence `exit-code-minus-1.txt`).

  2026-11-30: **pass** with acb1e5c, the final build, run twice while the old event name was held (run A, evidence `t7-*`, `t7b-*`, `t-watch-runA.txt`). The first run had no file hashes from before the uninstall, so it was repeated.
  - First run: NavpakyTest's Navpaky ended at 20:49:33.761 and NavpakyTest2's at 20:49:34.132, both with code 0. `Update.exe` started at 20:49:34.175.
  - Repeat: they ended at 20:56:31.793 and 20:56:32.662, both with code 0. `Update.exe` started at 20:56:32.683.
  - In both runs, the 4 and 3 new words were saved on exit, outside the 60 s saves. In the repeat, only `stats.json` changed among NavpakyTest's 5 files. Program Files\Navpaky, the HKLM entry, Active Setup and the shared link were gone.
  - **Order** (run B, `u7-order.txt`): with only NavpakyTest's Navpaky running, it ended with code 0 at 21:06:48.224, and `Update.exe` started at 21:06:48.263. This run was followed to the end.
- [ ] **Uninstall while a Navpaky can't be closed.** Needs a Navpaky that survives being stopped. There is no known way to set that up in the VM without changing security settings, so only unit tests cover it.
  Expected: a message says that Navpaky is still running and nothing was removed; Program Files\Navpaky, the entry, the shared shortcut and Active Setup stay, and `Update.exe` doesn't start. When closing fails with an error, the message says only that the uninstall couldn't start and nothing was removed.
- [x] **Update through the wizard while Navpaky runs in two sessions.** Install 0.1.0 for all users with sign-in on. Close the Welcome in both sessions. Run the 0.2.0 wizard as a standard user, count new words in both sessions just before the approval, and approve as another administrator.
  Expected:
  - both Navpaky exit with code 0 before `Setup.exe` starts, and the new words are saved on exit, not by the 60 s save;
  - the Options hint says that the sign-in choice is only for this account;
  - afterwards there is one HKLM entry showing 0.2.0 and no HKCU entry for the approving administrator;
  - the Active Setup key and the other user's Run entry haven't changed;
  - before and after, `icacls` shows no write access for standard users on `Program Files\Navpaky`, `current` and `Update.exe`.

  2026-11-30: pass with acb1e5c (run A, evidence `t0-*`, `t1-update.txt`, `t-watch-runA.txt`; wizard hashes in `s0-build.txt`). NavpakyTest started it and NavConsent approved.
  - NavpakyTest2's Navpaky ended at 20:36:05.029 and NavpakyTest's at 20:36:06.010, both with code 0. `Setup.exe` started at 20:36:08.244.
  - Both saved on exit, outside their 60 s saves: NavpakyTest2 3 words, NavpakyTest 2. NavpakyTest's counters show 4 words seen, 2 evaluated and 2 unconfirmed, probably because the typing began just as the prompt closed. Both evaluated words were saved.
  - Afterwards there was one HKLM entry (0.2.0) and no entry for NavConsent. The Active Setup key (same hash) and NavpakyTest2's Run entry were unchanged. `icacls` was identical before and after, with read and execute only for Users.
- [x] **Sign-in setup kept off.** Make the same update from an install with sign-in off, with the wizard's sign-in option on.
  Expected: there is still no Active Setup key, the other user gets no Run entry, and the user who ran the wizard gets launch at sign-in.

  2026-11-30: pass with acb1e5c (run B, evidence `u2-signin-off.txt`, `u-watch-runB.txt`). The update kept Active Setup absent and gave NavpakyTest its Run entry. NavpakyTest2 then signed in for the first time: no Run entry, and no Navpaky or `Update.exe` started in its session in the next 90 s.
- [x] **New version in the tray, all users.** As a standard user, run an all-users 0.1.0 with the test feed offering 0.2.0, and choose the new tray item. Then restart Navpaky.
  Expected: the item reads "Get the new version" / "Отримати нову версію" and opens the releases page. No UAC prompt appears, no package is downloaded, and Navpaky keeps running. Nothing is applied after the restart. The only `Update.exe` start allowed is the launcher's `Update.exe start --`, and only when Navpaky is started through the launcher.

  2026-11-30, acb1e5c (evidence `s1-install.txt`, `s5-tray.txt`): the Ukrainian item started the browser with the releases page's address. There was no new package, Navpaky kept running and still offered the item, and the version stayed 0.1.0 after two restarts, one with the feed. Edge's first-run screen covered the page, so only its address was confirmed. That watch polled and could miss short processes, so it doesn't show that no `Update.exe` or `consent.exe` ran.

  2026-12-01: pass with acb1e5c, in a rerun (evidence `x5-*`). Three sources ran from before Navpaky's first start after the install: run C's event trace, the native watcher and a kernel trace. The event trace also has all 102 of the kernel trace's starts.
  - **Control:** The control was first defined as run C's event trace. That trace recorded the launcher's `Update.exe`, but not its command line: the process had already ended. The kernel trace, which records each command line with the start, was added before the control ran and lost no events. It recorded `Update.exe start --`, and so did the native watcher. The owner accepted the kernel trace as the control on 2026-12-01, after the results were known.
  - From the direct start until 75 s after the click, the two traces recorded no `Update.exe` or `consent.exe`. Navpaky kept its process id, and the package list didn't change.
  - After a direct restart, 38 s passed with no `Update.exe`. After a restart through the launcher, the only one in 38 s was `Update.exe start --`, according to the kernel trace and the watcher; the event trace has only its name. Neither trace recorded `consent.exe`. The version and the package list didn't change.
- [x] **"Just for me" update from the tray.** Update a per-user install from 0.1.0 to 0.2.0 with "Restart to update".
  Expected: Navpaky restarts as 0.2.0 with no UAC prompt, and the settings stay.

  2026-11-30: pass with acb1e5c (run D, evidence `w8-for-me.txt`, `w-watch-runD.txt`). "Restart to update" moved 0.1.0 to 0.2.0, and `settings.json` kept the same hash, including sign-in off. No prompt appeared; the same watcher did record a control prompt raised on purpose and answered No.
- [x] **Reinstall for all users while Navpaky runs in two sessions.** Install the same version again through the wizard, with Navpaky running in both sessions. Close the Welcome in both first, and count new words in each just before approving.
  Expected: after the approval, both Navpaky exit with code 0 before `Setup.exe` starts. The new words are saved on exit, not by the 60 s save. The wizard reaches Done, with the same final state as the update above. With the prompt declined, every Navpaky keeps running and the install is unchanged.

  2026-11-30: pass with acb1e5c (run A, evidence `t3-reinstall.txt`, `t-watch-runA.txt`).
  - NavpakyTest's Navpaky ended at 20:40:57.440 and NavpakyTest2's at 20:40:57.567, both with code 0. `Setup.exe` started at 20:40:58.767.
  - All 4 and 3 new words were saved on exit, outside the 60 s saves. The final state matched the update's.
  - **Declined prompt** (0.2.0 wizard over 0.1.0, `t4-declined.txt`): pass. Both Navpaky kept their process ids, and the recorded install state didn't change.
  - **A Navpaky that doesn't close in time** (`t3b-suspended.txt`): pass. NavpakyTest2 suspended its own Navpaky (all 29 threads). NavpakyTest's saved 4 words and ended with code 0 at 20:44:52.594. The suspended one was stopped at 20:45:00.495 with code -1, about 10 s after the request was seen. `Setup.exe` started at 20:45:01.541, and the install succeeded. NavpakyTest2's 3 unsaved words were lost, which is the accepted risk.
- [ ] **Install while a Navpaky can't be closed.** As for "Uninstall while a Navpaky can't be closed", only unit tests cover this.
  Expected: the wizard says that Navpaky is still running and nothing was changed, and offers Retry and Close. `Setup.exe` doesn't start, and the install stays as it was. When closing fails with an error, the wizard says only that the install couldn't start and nothing was changed.
- [ ] **All-users install that isn't registered.** There is no known way to make registration fail in the VM without changing security settings, so only unit tests cover it.
  Expected: the wizard says that Navpaky's files were installed but the install didn't finish, and offers Retry and Close. A Retry that succeeds registers the install.
- [ ] **Kept data that can't be put back, and a leftover backup.** These need an install that fails after Start fresh, so only unit tests cover them.
  Expected:
  - when the data can't be put back, the wizard says so, doesn't say that a setup is running, and offers only Close;
  - once the file is free, the next start puts every file back;
  - while a backup is left, pressing Install starts no setup or prompt and leaves the backup as it is.
- [x] **Close request as a standard user.** With an all-users install, as a standard user, try to:
  - create `HKLM\SOFTWARE\NavpakyCloseRequest`;
  - while a request is active, change or delete its value, add another value and delete the key;
  - create any other key in `HKLM\SOFTWARE`.

  Windows refuses each attempt, and every Navpaky keeps running until an administrator's request. Then create the event name that earlier builds used, `Global\NavpakyCloseForUpdate`, keep it open, and uninstall with unsaved data in both sessions: each Navpaky still saves and exits with code 0.

  2026-11-30: pass with acb1e5c (evidence `t6-request.txt`). NavpakyTest tried this with no key, with an unused key, and with an active request during a reinstall and an uninstall.
  - Windows refused to create the key, to change, delete or add values, to change its permissions or owner, and to write to its parent. `RegDeleteKeyEx` returned 5 (access denied) with the unused key and during the uninstall. An earlier delete attempt, during the reinstall, ended in an error that proved nothing.
  - NavpakyTest held the old event name with access only for itself; an administrator couldn't open it. Both 2026-11-30 acb1e5c uninstalls with unsaved words in two sessions still closed and saved in each.

  2026-12-01: pass with acb1e5c (evidence `x6-request.txt`, `x5-native-watch.txt`). The 2026-11-30 attempts with no active request were made while Navpaky wasn't running. This time it was running, and the key existed with no values. NavpakyTest tried to create the key, delete it with `RegDeleteKeyEx`, add a value to it, write a value to its parent and create another key there. Each attempt returned error 5. The key didn't change, and Navpaky kept the same process id for 20 s after the last attempt.
- [x] **First sign-in after the uninstall.** After the uninstall, sign in as a user who has never signed in before.
  Expected: that user has no Navpaky sign-in entry, and nothing tries to start Navpaky.

  2026-11-30: pass with 677c31c (evidence `q1-*`, `q4-*`). NavpakyTest uninstalled, then NavpakyTest2, which had no profile, signed in for the first time.
  - Run, RunOnce (user and machine), Active Setup, the startup folders, scheduled tasks and services held nothing that starts Navpaky. NavpakyTest2's only Run and RunOnce values were OneDrive's.
  - A log of every process start, running since before the uninstall, showed 162 starts from just before the sign-in until more than two minutes later. None was Navpaky, `Update.exe` or `reg.exe`. The same log did record Navpaky and `Update.exe` starting during the uninstall.
  - 39 command lines could not be read, but every program name could. Such a log can't show an attempt to start a file that no longer exists; the empty startup locations cover that.

  2026-11-30: **pass** with acb1e5c, the final build (run C, evidence `v7-first-signin.txt`, `v-starts-runC.txt`). NavpakyTest uninstalled 0.2.0, then NavpakyTest2, which had no profile, signed in for the first time.
  - Run, RunOnce, Active Setup, the startup folders, scheduled tasks and services held nothing that starts Navpaky.
  - None of the 135 process starts from just before the sign-in until more than two minutes later was Navpaky, `Update.exe` or `reg.exe`. The same trace had recorded Navpaky (4) and `Update.exe` (1) starts earlier, around the install and uninstall. It recorded no `reg.exe` then either, so it has no control for that program.
  - 32 command lines couldn't be read, but every program name could.

## resolve-duplicate-install

The VM checks (tasks 6.2–6.9) ran on 2026-12-02 and 2026-12-07 against the builds of 3d1764b and 1ac778b. They used two standard test users and a separate approving account. Results are summarised here; the items below them need a person.

**VM results**
- **6.2 Two installs:**
  - (a), another account installs for all users: the offer appeared in 4 of 4 starts. One earlier miss was not reproduced.
  - (b), this user's own Velopack setup after an all-users install: pass. A per-user folder that held only the all-users install's `Update.exe` offered nothing: pass.
  - (c): by hand, below.
- **6.3 When the offer appears:** pass for a second start, "Not now" and a sign-in while snoozed, the Welcome window, the offer at sign-in, closing with X, and an older all-users install in both start orders. The 7-day snooze is covered by unit tests only, because the checks don't change the saved date.
- **6.4 Focus:** pass for typing in another app while the offer opens, with no Keystroke lost; a Correction while the offer is open; Settings while the offer is open; and the taskbar button and keyboard. A failure message while typing is covered by unit tests only.
- **6.5 Agreeing:** pass in 6 runs: ways (a) and (b), each with the same and with a newer all-users version, in both start orders. In each, the all-users Navpaky started before `Update.exe`, with no setup window, prompt or elevated process, and the result matched the final state. Process starts were sampled every 200 ms, so a shorter process could be missed. Way (c) is by hand, below.
- **6.6 Sign-in:** pass for on, off in the wizard, off in Navpaky and off in Task Manager, after the removal with a real sign-in; the stub before the removal for off in the wizard; and on and off in the wizard after an uninstall from Installed apps. No desktop shortcut was created, and one to the all-users launcher stayed. Covered by unit tests only: the stub before the removal for the other three cases, off in Navpaky and off in Task Manager after an uninstall from Installed apps, the unknown case in D4, the cleared mark after an uninstall with no all-users install left and the later all-users install, the damaged and component-only all-users installs, and the missing all-users launcher.
- **6.6a Installed apps with both installs:** pass. Two rows were listed, the per-user row uninstalled with no administrator prompt, and the all-users install stayed.
- **6.7 Failures:** pass for:
  - the all-users install removed before agreement;
  - the all-users install replaced by an older version, 2 cases;
  - a missing `Update.exe`;
  - an all-users app that can't start;
  - one that exits at start.

  Navpaky stopped during the removal was not hit, because the removal finished first. A power loss during the removal is below. The all-users install removed after agreement or after `Update.exe` starts, a per-user process that keeps running, a locked file, a stopped or slow updater, and Navpaky stopped while it saves or puts back the entry are covered by unit tests only.
- **6.8 Data:** pass. The first user's settings and data kept their hashes through three uninstalls; only install markers changed. Nothing of the second user's changed. The data question appeared only with no all-users install left.
- **6.9 Saved entry:** pass for:
  - the fixed HKLM values after a setup;
  - a lost entry put back unchanged by the next unelevated start of either copy;
  - the saved copy gone after a D3 removal and after an ordinary uninstall.

  The approver's own install, with an update through the wizard and a failed setup, is by hand, below. A start during a setup, nothing put back without a copy, from an elevated start or for an install outside the profile, a copy restored by hand, a reinstall into the same folder and a second session of the same user are covered by unit tests only.
- **Observation:** after the all-users Navpaky starts, the per-user folder can hold only `Update.exe`. Velopack's own setup then offers a repair instead of a fresh install.

**By hand**
- [ ] **Approver with their own per-user install (6.2 (c), 6.5 (c), 6.9).** As an administrator who has a per-user install and has started it once unelevated with this build, approve another account's all-users install. Then do an update through the wizard and a declined setup, and start each copy first in separate runs.
  Expected: after each setup, the next unelevated start of either copy puts the administrator's Installed apps entry back and offers the removal when the versions allow it. Agreeing removes the per-user copy and keeps the data.
- [ ] **Screen reader on the offer (6.4).** With Narrator on, select the offer from the taskbar and move through it with the keyboard.
  Expected: the title, the text and both buttons are read, and both buttons work from the keyboard.
- [ ] **Power loss during the removal.** With both installs, agree to "Remove my copy" and cut the power a few seconds later. Sign in again.
  Expected: no message and no data question; the data is kept and the all-users Navpaky runs. Installed apps may still list a per-user row with no app, whose Uninstall does nothing. Running Velopack's own setup, choosing Repair and then uninstalling from Installed apps removes that row and keeps the data.

## tidy-install-leftovers

Written against a8e76cd (PR #67). The VM checks 5.3, 5.4 steps 4–5 and 5.5 ran in the lab VM; see `docs/manual-tests/tidy-install-leftovers.md`. The lab can't run 5.4 steps 1–3: its test users are standard users, and the approving account never signs in, so no administrator there may hold a per-user install. Unit tests cover them (`AllUsersLeavingTests`).

- [ ] **Administrator with a per-user install uninstalls the all-users one (5.4 steps 1–3, design D3).** As an administrator who has a per-user install, with a desktop shortcut pointing into `%ProgramFiles%\Navpaky`, uninstall Navpaky (all users) from Installed apps and approve the prompt as yourself. Do it once for each sign-in state of the per-user install: on; off in Navpaky; off in Task Manager. Sign out and in after each.
  Expected: no data question appears and the data is unchanged; the Run value names the per-user launcher when it was on, and is missing or still disabled in Task Manager otherwise; the desktop shortcut starts the per-user launcher; after the sign-in, the per-user copy runs only when sign-in was on.
  Observed:
- [ ] **Entry lost (5.4 step 3).** Install the all-users build again as that administrator (this deletes their per-user Installed apps entry), don't start the per-user copy, then uninstall the all-users install as above.
  Expected: as above; the saved copy finds the per-user install.
  Observed:

## update-all-users-beside-own-install

The VM checks 5.3 and 5.4 ran in the lab VM; see `docs/manual-tests/update-all-users-beside-own-install.md`. The lab can't run these: its test users are standard users and the approving account never signs in, so no administrator there may hold a per-user install and approve their own prompt; and the lab doesn't change the guest clock.

- [ ] **Administrator approves their own all-users update (5.3 step 2, design D5–D6).** As an administrator with a per-user install of an older version than the wizard, beside an older all-users install, run the newer wizard, choose "Use previous settings", select "For all users" on the Folder page, Install and approve the prompt as yourself.
  Expected: Done says the copy for all users was updated and "Start Navpaky now" is unchecked; the all-users version is the wizard's and Installed apps lists it once; your per-user folder, data, sign-in choice and Start-menu shortcut (it still starts your per-user copy) are unchanged; your per-user Installed apps entry may be missing until you next start your copy, and comes back then.
  Observed:
- [ ] **The wait ends after 7 days (5.4 step 3, design D8).** After "Not now" in the window "Navpaky is installed twice" (older all-users copy), move the clock 8 days ahead and start your copy, then move the clock back.
  Expected: the window appears again after about 30 seconds.
  Observed:

## add-portable-zip

Written against the `add-portable-zip` branch. Automated unit tests cover portable root detection, writability probing, marker persistence, read-only profile fallback, `SignInLaunch` root filtering, Welcome defaults, Settings view-model read-only/removal states, `PortableDataRemoval`, and `Assert-PackageSigners.ps1 -PortableZip`; VM checks live in `docs/manual-tests/add-portable-zip.md`. These steps need a person, physical media, or visual inspection.

- [ ] **First-start prompt look and theme.** Delete `portable-data-location.txt`, start portable Navpaky in light mode, then switch Windows to dark mode.
  Expected: `PortableLocationWindow` follows the theme and brand fonts/accent, keeps "Continue" disabled until one option is selected, reads clearly in English and Ukrainian, and exposes all controls to Narrator.
  Observed:
- [ ] **Read-only portable folder / write-protected media.** Place unpacked `Navpaky-Portable.zip` in a location where file creation is blocked for the test user (e.g. explicit write-denying NTFS permissions on the folder or write-protected media; verify file creation fails before starting) with no `portable-data-location.txt`, and start `Navpaky.exe` twice.
  Expected: no location prompt appears; first start shows the one-time read-only notice and stores data in `%APPDATA%\Navpaky` and `%LOCALAPPDATA%\Navpaky`; second start shows no notice; tray "Check for updates" is disabled; Settings → General disables "Check for updates automatically" and explains why.
  Observed:
- [ ] **Portable autostart across sign-out and sign-in.** Turn on "Start Navpaky when I sign in to Windows" in portable Settings, sign out and back in, then turn it off in Task Manager → Startup apps and open Settings.
  Expected: portable Navpaky starts after sign-in, and Settings reflects Task Manager's disabled state.
  Observed:
- [ ] **Portable USB across two PCs.** Extract `Navpaky-Portable.zip` onto a USB drive, start on PC 1, choose "Next to Navpaky", add an invented Protected Word, quit, and run from the USB drive on PC 2.
  Expected: PC 2 does not ask where to keep data and has the Protected Word immediately.
  Observed:
- [ ] **Locked data file during "Remove data from this PC".** Hold `settings.json` open in another process (`[IO.File]::Open($path, 'Open', 'Read', 'None')`), trigger Settings → General → "Remove data from this PC", and confirm.
  Expected: Navpaky warns which folder could not be deleted before exiting, and keeps the portable folder intact.
  Observed:

## fix-v1-followups

Written against the `fix-v1-followups` branch. Unit tests show the removal messages at many text lengths in English and Ukrainian and check that the text gets its full height at the test machine's display scale, and that the confirmation text follows the data location. These steps check the look at other scales.

- [ ] **"Remove data from this PC" confirmation at every scale.** For each display scale of 100%, 125% and 150% (Settings → System → Display → Scale; sign out and in if Windows asks), in English and in Ukrainian, open portable Settings → General → "Remove data from this PC" once with data "In my profile" and once with data "Next to Navpaky", then cancel.
  Expected: every line of the text is fully visible and the buttons fit their labels. With "In my profile", the text says that Navpaky installed on this PC loses its data too; with "Next to Navpaky", it does not mention an installed copy.
  Observed:
- [ ] **"Could not delete" message at every scale.** At 100%, 125% and 150%, repeat the locked-file step of `add-portable-zip` above.
  Expected: the message naming the folder that could not be deleted shows every line in full.
  Observed:

## release-without-code-signing

Written against the `release-without-code-signing` branch. Unit tests cover the release signature (round trip, other key, other version, changed package, missing or garbled `.sig`, no built-in key, keys on another curve), the update manager through a fake feed with and without a pinned publisher, the GitHub and local-feed sources fetching the `.sig` file, and the signing tool. A dry run of `release.yml` covers signing with a throwaway key and the release notes. These steps need a person, a clean PC or a real tag.

From this change on, every local-feed update check (including the ones in `add-portable-zip.md` and `publish-as-folder.md`) also needs the newer package signed with a test release key and Navpaky started with `--update-key <test update-key.pub>` (`docs/release.md`, Local test build); `--update-pin` alone no longer applies an update.

- [ ] **SmartScreen on a clean PC.** On a Windows PC that has never run Navpaky, download `NavpakySetup.exe` and `Navpaky-Portable.zip` from the first pre-release with a browser, and start each.
  Expected: SmartScreen's "Windows protected your PC" appears, "More info" shows "Run anyway", and that starts the wizard or Navpaky. `Get-FileHash` of each download matches the hash in the release notes, and the notes' wording matches what SmartScreen showed.
  Observed:
- [ ] **Update from a signed local feed.** Follow `docs/release.md`, Local test build: install 0.1.0 (Debug), sign 0.2.0 with the test key, start with `--update-feed` and `--update-key`, choose "Check for updates", then "Restart to update".
  Expected: Navpaky restarts as 0.2.0 with settings and word lists kept; the packages folder holds no `.sig` file afterwards.
  Observed:
- [ ] **Refused update with another key.** Repeat the previous step, but start Navpaky with `--update-key` pointing to another test key's `update-key.pub`.
  Expected: Navpaky reports that it could not update, keeps running 0.1.0, and Diagnostics shows an update-signature Incident (`BadReleaseSignature`) with no path or key text.
  Observed:
- [ ] **First pre-release tag (task 7.1).** After the owner set `NAVPAKY_UPDATE_KEY` and `update-key.pub` is committed, push a pre-release tag such as `v0.5.0-rc.1`.
  Expected: "Sign the update package" passes, the release stays a draft until "Upload to GitHub Releases" publishes it, and it lists the `.sig` file and a hash for every download; installed copies ignore the pre-release.
  Observed:

## add-store-package

Written against the `change/add-store-package` branch, merged to `main` as `f61359e` (PR #87) with tasks 7.1–7.7 and the owner's tasks 8.1–8.3 open; the change is archived as `2026-12-16-add-store-package`. Each desktop check 7.1–7.7 needs the Store-signed `Navpaky.msix` (the owner's private Store listing after tasks 8.1–8.3), or the Hyper-V lab with a lab-only test certificate; an unsigned package can't be installed. Never change Developer Mode on the owner's PC. Use only invented Words.

Runs in the Hyper-V lab from the private Store listing, two standard test accounts: Store 0.2.1.0 on 2026-12-18/19 (results reconstructed from the run's screenshots; the defects found then were fixed by PR #101 and shipped in 0.2.2) and Store 0.2.2.0 on 2026-12-20 with the v0.2.2 installer copy. Early on 2026-12-20 typed Words looked uncorrected; most of that came from the lab's text-typing call, which sends characters rather than key presses, so the hook never saw keys of a Layout. With key presses both copies corrected in Notepad (7.2, which notes two unexplained misses).

- [x] **Install and data (7.1).** Install the package and start Navpaky.
  Expected: the tray icon appears; Task Manager's Package name column shows it; `settings.json` is in `%LOCALAPPDATA%\Packages\<package family>\RoamingState`, and no `%APPDATA%\Navpaky` was created.
  Observed: 0.2.1.0: pass.
- [x] **Keyboard features (7.2).** In Notepad type "ghbdtn" and a space; then type a Word in the wrong layout and use the Hotkey; then do the same in an elevated window.
  Expected: an automatic Correction with a Layout Switch, a manual Correction, and nothing in the elevated window (Incident count unchanged).
  Observed: 0.2.1.0: pass, except the default double-Shift Hotkey was not confirmed (the manual Correction was done with Ctrl+Space). 0.2.2.0 (first test account, Ukrainian and English (US) layouts, Words for the Ukrainian layout since "ghbdtn" needs Russian): pass for Notepad on both channels. The Store copy (after the import) and the v0.2.2 installer copy each corrected a Word typed with key presses plus a space, with a Layout Switch, and each converted an unspaced typed Word on the default double Shift; the quick panel's counter rose with each. Most of the earlier failures (second test account; the Welcome try-it fields) came from typing with the lab's character-sending call, which a real keyboard never does. Two key-press attempts made before the cause was found were also left uncorrected and are not explained: one in Notepad in the second account, and one in the installer copy's Welcome try-it field right after a character-sent Word in the same field. Neither came within 2 s of a manual Layout Switch. Neither was retried. The elevated-window step was not run. 0.2.3.0 (2026-12-21, first test account, Store copy after the import): pass. In Notepad a Word typed with key presses plus a space was corrected with a Layout Switch, and an unspaced Word converted on double Shift. In a Command Prompt run as administrator the same Word plus a space stayed as typed and the Layout stayed English, and an unspaced Word was left alone on double Shift, twice with the same key timing that converted in Notepad; the Store copy logged no Incident. 2026-12-21, the owner's own PC with 0.2.3: auto-correction, Ctrl+Z Undo, double-Shift selection conversion and a minute of normal typing in the owner's own apps all passed.
- [x] **Launch at sign-in (7.3).** Leave launch at sign-in on in Welcome, sign out and in. Then turn Navpaky off in Task Manager's Startup apps and open Settings → General.
  Expected: Navpaky starts at sign-in; afterwards the switch is off and disabled, with the hint that it was turned off in Windows.
  Observed: 0.2.1.0: pass.
- [x] **Conflict with a GitHub install (7.4).** With a per-user GitHub install holding an invented Protected Word, start the Store copy and wait 30 s. Keep "Bring my settings, word lists and statistics" selected and choose "Remove the installer copy". After the restart change one setting. In Installed apps uninstall "Navpaky" (the GitHub copy) with its keep-data choice.
  Expected: the window names the per-user copy; the Store copy restarts once with one tray icon and the GitHub copy's settings, the invented Word and its statistics days; the later change keeps the rest; Windows runs the GitHub copy's own uninstaller.
  Observed: 0.2.1.0: the window, the import and the restart with the installer copy's settings, invented Word and statistics days passed; the end (uninstall of the installer copy and the state after it) was not verified. 0.2.2.0: pass. The installer copy held an invented Protected Word, Cautious sensitivity and one Correction today. The Store copy's first start opened its own welcome, and the 30-second offer, a single check, does not come while the welcome is open; it came after the next start, behind the active window (taskbar button only). Import and "Remove the installer copy" opened Installed apps and restarted the Store copy once, with one tray icon, the Protected Word, Cautious and the count; while the installer copy stayed installed the restarted copy offered again after 30 s ("Not now"). The interface language was changed afterwards and the rest stayed. Installed apps ran the installer copy's own uninstaller, which asked about data; the answer was Yes (delete the installer copy's data). The Store copy then started with no offer, one tray icon and all imported data.
- [x] **Second launch across channels (7.5).** With both copies installed, start the GitHub copy, then the Store copy; quit both, then start them in the other order.
  Expected: the second one says two installed copies are present and exits; one tray icon remains each time. On its next start the GitHub copy shows its Store-copy notice once.
  Observed: 0.2.1.0: pass.
- [x] **Wizard refuses (7.6).** With the Store copy installed, run `NavpakySetup.exe`; then, as an administrator, run it for all users while another user has the Store copy.
  Expected: the first shows the Store-copy window before any page and installs nothing; the second ends with the Store-copy failure text and installs nothing.
  Observed: 0.2.1.0: pass, the per-user run showed the Store-copy window and the all-users run ended with the Store-copy failure text; nothing was installed. In Ukrainian two lines of that window were cut at the right edge (fixed by PR #101, see fix-store-ui-texts 1.1).
- [x] **Uninstall (7.7).** Uninstall the Store copy.
  Expected: its package data folder is gone; no `HKCU\...\Run\Navpaky` value and no Installed apps entry for the GitHub channel was left.
  Observed: 0.2.1.0: pass (first test account).
- [ ] **Release downloads (5.3).** On the first tag release after this change, open the release page.
  Expected: the assets are `NavpakySetup.exe`, `NavpakySetup.zip`, `Navpaky-Portable.zip`, `releases.win.json`, the full package and its `.sig`, with no `navpaky-app-win-Setup.exe`; an installed copy of the previous version still updates to it.
  Observed:

### Owner steps (8.1–8.3)

These come before the desktop checks above and need no package beyond a built `Navpaky.msix`. Follow `docs/store-submission.md`.

- [x] **Partner Center account and name (8.1).** Create the developer account and reserve the name "Navpaky".
  Expected: Partner Center shows the reservation.
  Observed: name reserved; Partner Center shows its product identity (2026-12-17).
- [x] **Package identity (8.2).** Copy `Identity/Name`, `Identity/Publisher` and `PublisherDisplayName` into `packaging/store/identity.json`, then run a dry-run release.
  Expected: the dry run builds `Navpaky.msix`.
  Observed: [dry run 1.0.0](https://github.com/hasper16/Navpaky/actions/runs/50155367903) at `f402f80` built `Navpaky.msix`, version 1.0.0.0 (artifact `store-1.0.0`).
- [ ] **Submission (8.3).** Submit `Navpaky.msix` with the privacy policy URL, the listing text and the `runFullTrust` certification note.
  Expected: the certification result arrives; the private listing gives the signed package for the steps above.
  Observed:

## fix-failed-install-restart

Written against `9ab1e14`. Each step needs an installed Navpaky running and a lock on its install root that outlasts Velopack's setup tries, for example a second program holding the root folder open without delete sharing (a PowerShell `[IO.File]::Open` on a file inside the root is not enough: the setup renames the root itself). Release the lock after each step.

- [ ] **Just for me, unelevated.** With the per-user install running, lock `%LOCALAPPDATA%\navpaky-app` and run `NavpakySetup.exe` over it.
  Expected: the install fails; the failure page says that Navpaky was started again and offers Retry; one Navpaky tray icon is back. After releasing the lock, Retry installs and Done appears.
  Observed:
- [ ] **Just for me, Run as administrator.** Repeat the step above with `NavpakySetup.exe` started through "Run as administrator".
  Expected: the failure page says that Navpaky was closed and could not be started again; no Navpaky runs; Task Manager shows no elevated Navpaky.
  Observed:
- [ ] **All users.** With the all-users install running for this user and for a second signed-in user, lock the all-users root and run the all-users install from an unelevated wizard.
  Expected: the failure page says that Navpaky was started again; this user's Navpaky runs unelevated as this user (Task Manager, Details, "User name" and "Elevated" columns); the second user's Navpaky stays closed until that user starts it or signs in again.
  Observed:
- [ ] **Not running.** Quit Navpaky, lock the root and run the wizard.
  Expected: the install fails; the page says nothing about Navpaky being started; no Navpaky starts.
  Observed:

## close-release-followups

Written against the `change/close-release-followups` branch. These need the Store-signed `Navpaky.msix`, as the `add-store-package` checks above do. Use only invented Words.

- [x] **Statistics come over (2.4, "Import succeeds").** Use a per-user GitHub install with statistics on, typed with on at least two earlier days. Copy the GitHub copy's `%LOCALAPPDATA%\Navpaky\stats.json` aside, then do check 7.4.
  Expected: after the restart the Store copy's `%LOCALAPPDATA%\Packages\<package family>\LocalState\stats.json` holds each of those dated entries with the same counters as the copy set aside; the GitHub copy's `stats.json` is byte-identical to it.
  Observed: 0.2.1.0: pass, with a seeded GitHub-copy `stats.json`.
- [x] **Days both copies counted (2.4, "Days both copies counted").** Keep the GitHub copy installed throughout. In the Store copy type a few invented Words today and choose "Not now"; quit it, and type in the GitHub copy today too. Quit the GitHub copy, delete `store-conflict.txt` from the Store copy's `LocalState`, start the Store copy and import; on the Windows page close it without uninstalling. Quit the Store copy that restarted, copy its `LocalState\stats.json` aside, delete `store-conflict.txt` again, start the Store copy and import once more.
  Expected: in the Store copy's `stats.json` today's entry keeps the Store copy's counters, the earlier dated entries equal the GitHub copy's, and after the second import the file's entries equal the copy set aside, as long as nothing was typed in between.
  Observed: 0.2.1.0: pass.

## fix-store-ui-texts

Written against the `change/fix-store-ui-texts` branch, for the Store package and `NavpakySetup.exe` built from it. Use only invented Words.

Before each run of the notice and conflict checks, in each language: quit both copies, then delete `store-copy-notice.txt` from the installer copy's `%LOCALAPPDATA%\Navpaky` and `store-conflict.txt` from the Store copy's `%LOCALAPPDATA%\Packages\<package family>\LocalState`. Each marker keeps its window away for 7 days, so without this a repeated run shows no window. Leave settings and test data as they are.

- [x] **Wizard window in Ukrainian (1.1).** With the Store copy installed and the wizard in Ukrainian, run `NavpakySetup.exe`.
  Expected: the check box label «Зберегти мої параметри та списки слів для наступного встановлення» and the button «Відкрити «Установлені програми»» show whole; nothing is cut at the right edge.
  Observed: 0.2.2.0: pass, the label wraps to two whole lines and the button shows whole.
- [x] **Installer copy's notice in Ukrainian (1.2).** With the Store copy installed, start the installer copy with the UI in Ukrainian, so the notice about the Store copy appears.
  Expected: its text and the «Відкрити «Установлені програми»» button show whole.
  Observed: 0.2.2.0: pass, the text names Microsoft Store and both buttons show whole.
- [x] **Store conflict window, first box of the session (1.2).** Start the Store copy beside an installer copy in English and in Ukrainian, with no other Navpaky message shown before the conflict window.
  Expected: the text, the check box label and both buttons show whole; the button reads "Remove the installer copy" («Видалити копію з інсталятора»).
  Observed: 0.2.2.0: pass in Ukrainian and in English (the English run after the marker reset).
- [x] **Quick panel current app (2.1).** Type in Notepad, then open the quick panel in English and in Ukrainian.
  Expected: the current-app row shows "Notepad" (or «Блокнот») with no "In" or «У» before it.
  Observed: 0.2.2.0: pass. Ukrainian: «Блокнот», «Термінал» and «Провідник Windows» with no «У» (in 0.2.1.0 the «У» was there). English: the row showed Windows' own name «Блокнот» (the display language is Ukrainian) with no "In".
- [ ] **No GitHub in the texts (3.1).** Walk the Store conflict window, the import messages and the two-copies message.
  Expected: none of them names GitHub; they say "the installer copy" («копія з інсталятора»).
  Observed: 0.2.2.0: the Store conflict window (both languages), the installer copy's notice, the wizard's Store-copy window and the Store copy's settings pages name no GitHub. Not seen: the import messages, which appear only when a part fails (the import succeeded), and the second-launch two-copies message of 7.5, which was not rerun. 0.2.3.0 (2026-12-21): the two-copies message, with either copy started second, and the installer copy's notice name no GitHub («одна з інсталятора Navpaky, інша з Microsoft Store»). The import messages are still not seen (the import succeeded again), so the box stays open.
  Covered by tests since `close-1-0-followups` (2026-12-22): which message each partly failed import gives (each part damaged, locked or of an unknown version; own data not saved before or after the stop; imported files not written), that no message or log line holds a Word, path or window title from the files, that no text names GitHub, and that the message boxes show their whole text in English and Ukrainian. Not checked by a person yet: that the messages really appear during an import in the Store package. Steps to provoke them are under `## close-1-0-followups`.
- [x] **Splash after sign-in and after the import (4.1).** Sign out and in with the Store copy set to start at sign-in; then repeat check 7.4 (import and restart).
  Expected: each time the splash fades out after about three seconds and no card with the pill, the greeting or an empty caret stays on top of other windows.
  Observed: 0.2.2.0: pass. After sign-in (the Store copy started at sign-in, one tray icon) and after the import restart, screenshots a few seconds later showed no card, pill or caret on the desktop. The fade itself was not watched. 0.2.3.0 (2026-12-21): screenshots about 2.5 s apart: after the import restart the card was up 4 s after the restart and gone 3 s later; after sign-in (the Store copy alone, started at sign-in) the card was up 5 s after the start and gone 2 s later. Nothing stayed on top in the next minute. No frame caught the card half faded, so the fade was not watched in the lab. 2026-12-21, the owner's own PC with 0.2.3: pass. The owner watched the splash fade out within about three seconds, and nothing stayed on screen.

## fix-store-conflict-offer

Written against the `change/fix-store-conflict-offer` branch, for the Store package built from it. Use only invented Words. Start each check from an installer copy (per-user) installed and used for the user, with its Welcome completed, and the Store copy either not yet installed or removed so its first start is due. Delete `store-conflict.txt` from the Store copy's `LocalState` before a repeated run.

Run 2026-12-21 (Store 0.2.3.0, first test account, beside the v0.2.3 installer copy): pass. The first attempt that day failed because the lab's network gave the VM no HTTPS (the Store queued Install and later showed error 0x803FB01A); the run below came after the lab network was fixed. The Store's first Install then said a needed part was missing, and Retry on its Downloads page installed 0.2.3.0.

- [x] **First Store start beside an installer copy (1.1, 1.2, 2.1).** Quit the installer copy, install Navpaky from the Store and start it from the Store page.
  Expected: in that same session, without restarting, the conflict window is the first Navpaky window, in front of the Store page and focused; no Welcome window opens while it is open.
  Observed: 0.2.3.0: pass. Started from the Store page, the conflict window came about 4 s later in front of the Store page, focused (the Store's title bar went inactive), with no Welcome window.
- [x] **Welcome after "Not now" (1.1, 1.2).** Repeat the first start and choose "Not now".
  Expected: the Welcome window opens right after; the conflict window doesn't come back at the next start within 7 days.
  Observed: 0.2.3.0: pass. Welcome opened right after "Not now"; after it was completed the Store copy was restarted and no conflict window came in the next 110 s.
- [x] **No Welcome after an import (1.2).** Repeat the first start, keep "Bring my settings, word lists and statistics" selected and choose "Remove the installer copy".
  Expected: the Store copy restarts once with the installer copy's settings, and no Welcome window opens; the Windows page for uninstalling apps is open. If you haven't uninstalled the installer copy yet, the conflict window comes back 30 s after the restart, by design ("Removal not finished").
  Observed: 0.2.3.0: pass, after the Store copy was removed and installed again. The Store copy restarted once with the installer copy's settings (Cautious sensitivity, Welcome completed, word lists and statistics present), Installed apps opened and no Welcome window opened. The conflict window came back about 30 s later with its taskbar button flashing; "Not now" was chosen.
- [x] **Foreground refused (2.1).** With the Store copy's Welcome completed and the installer copy still installed, start the Store copy, then type in Notepad until the conflict window appears 30 s later.
  Expected: the keystrokes stay in Notepad; the conflict window's taskbar button flashes until you click it, and the window is not on top of Notepad.
  Observed: 0.2.3.0: pass. Keystrokes typed while the window appeared stayed in Notepad; the taskbar button was still flashing about 40 s later with the window not on top, and clicking the button brought it to the front.
- [x] **Stray Enter (2.2).** When the conflict window has come to the front, press Enter.
  Expected: nothing is chosen and the window stays open.
  Observed: 0.2.3.0: pass, both on the first-start window and on the window that came 30 s after a start.

## move-update-key-to-p384

Written against the `move-update-key-to-p384` branch. Unit tests cover the P-384-only release key, the SHA-384 line, a P-256-only `.sig` refused, the frozen legacy check (a P-384 line before the legacy line is skipped without throwing), dual signing, both secrets missing or on the wrong curve, and `verify` needing both lines. These checks need real installs and the owner's keys.

- [x] **v0.2.2 updates to v0.2.3.** On a PC with a GitHub install of v0.2.2 (wizard or portable), once v0.2.3 is published, choose "Check for updates", then "Restart to update".
  Expected: Navpaky restarts as v0.2.3 with settings and word lists kept, and Diagnostics shows no update-signature Incident.
  Observed: 2026-12-21: the automatic update path passed with the v0.2.2 wizard (per-user), Cautious sensitivity and one invented Protected Word. The automatic check had already downloaded v0.2.3 within about two minutes, so the tray menu offered "Restart to update" in place of "Check for updates", and the manual check was never selected; the box stays open until it is. After the restart, About shows 0.2.3, the tray reports the latest version, both settings are kept, and no Incident was logged at all. A screenshot 30 s after the click still showed the splash card; 15 s later it was gone. Manual path, later that day: pass. A fresh per-user v0.2.2 wizard install, with automatic checks turned off before its first start so the check could not run on its own; after Welcome, "Check for updates" turned into "Restart to update" within two minutes, and the restart left one Navpaky running as v0.2.3 with the settings kept (automatic checks still off, Welcome completed) and no Incident logged.
- [ ] **v0.2.3 updates to the next release.** On the same PC, once the release after v0.2.3 is published, check for updates again.
  Expected: Navpaky updates through the P-384 line and restarts as the new version.
  Observed: 2026-12-21: not possible yet, no release after v0.2.3.
- [x] **v0.2.3 refuses a P-256-only package.** Closed by owner decision (2026-12-21, `drop-legacy-update-signature`): the unit test `ReleaseSignatureTests.PreviousCurveOnlySignatureFails` covers it, and no by-hand run is needed. The steps below need the legacy test key, which `docs/release.md` no longer creates. Original steps: follow `docs/release.md`, Local test build, on a v0.2.3 Debug build. Pack 0.2.4 into the feed, set both `NAVPAKY_UPDATE_KEY` and `NAVPAKY_UPDATE_KEY_P384` again as in Local test build step 2 (it removes them after signing 0.2.0), run `sign` for 0.2.4, then keep only the first line (the legacy P-256 line) of `navpaky-app-0.2.4-full.nupkg.sig`. Start with `--update-feed`, and with `--update-key` pointing to the P-384 test `update-key.pub`, then check for updates.
  Expected: Navpaky reports that it could not update, keeps running, and Diagnostics shows an update-signature Incident (`BadReleaseSignature`) with no path or key text.
  Observed: 2026-12-21: not run by hand; closed by owner decision (see above).
- [x] **First dual-signed tag.** After the owner set `NAVPAKY_UPDATE_KEY_P384` and committed the P-384 `update-key.pub`, push the v0.2.3 tag.
  Expected: "Sign the update package" prints `Release signature: Valid` and `Legacy signature: Valid`, and the published `.sig` has two lines.
  Observed: 2026-12-21: pass. The v0.2.3 Release run printed both lines as Valid, and the published `navpaky-app-0.2.3-full.nupkg.sig` has two lines.

## drop-legacy-update-signature

Written against the `drop-legacy-update-signature` branch. Unit tests cover one P-384 line in `.sig`, a P-256 key refused for signing and verifying, and `sign-ephemeral` and `verify` with one public key. These checks need the real tag and the owner's installs.

- [ ] **Every old copy on v0.2.3 first.** Before the v1.0.0 tag, on each PC with Navpaky v0.1.0–v0.2.2 from GitHub, choose "Check for updates", then "Restart to update".
  Expected: each copy restarts as v0.2.3 (About shows the version).
  Observed: 2026-12-21, lab: a per-user v0.2.2 wizard copy restarted as v0.2.3 through "Check for updates" (see `move-update-key-to-p384`). Copies of v0.1.0–v0.2.1 and the owner's own PCs are not done yet.
- [ ] **First single-line tag.** Push the v1.0.0 tag.
  Expected: "Sign the update package" prints only `Release signature: Valid` (no `Legacy signature` line), and the published `navpaky-app-1.0.0-full.nupkg.sig` has one line.
  Observed:
- [ ] **v0.2.3 updates to v1.0.0.** On a PC with v0.2.3 from GitHub, once v1.0.0 is published, check for updates and restart to update.
  Expected: Navpaky restarts as v1.0.0 with settings and word lists kept, and Diagnostics shows no update-signature Incident.
  Observed:

## close-1-0-followups

Written against the `change/close-1-0-followups` branch. Use only invented Words. None of these was run by hand yet.

- [ ] **The duplicate-install offer waits for Welcome (1.1).** With a per-user and an all-users install of the same version and no wait set (`DuplicateOfferAfter` empty), quit Navpaky, start it, and at once open Welcome from the tray. Leave it open for two minutes, then close it and type in Notepad for 40 s.
  Expected: no offer while Welcome is open; the window "Navpaky is installed twice" appears within about 30 s after it closes, without a restart, and every keystroke stays in Notepad.
  Observed:
- [ ] **First start with two installs (1.1).** As above, but with a test account whose Welcome window is due. Complete Welcome after more than 30 s.
  Expected: the offer appears within about 30 s after Welcome closes, in the same session.
  Observed:
- [ ] **Import message for parts that can't be read (2.2; `fix-store-ui-texts` 3.1).** On a test account with the Store copy beside a per-user installer copy, quit both copies and copy the installer copy's `%APPDATA%\Navpaky` folder aside. Replace the text of its `settings.json` with `{not json`. Delete `store-conflict.txt` from the Store copy's `LocalState`, start the Store copy, keep "Bring my settings, word lists and statistics" selected and choose "Remove the installer copy". Repeat with `words.json` damaged too, in English and in Ukrainian. Put the copied folder back afterwards.
  Expected: before the restart a message says that the settings (then also the word lists) couldn't be read and that Navpaky keeps its own; it names "the installer copy" («копія з інсталятора»), not GitHub, and shows whole. The parts that were fine come over.
  Observed:
- [ ] **Import message for a file that can't be written (2.1; `fix-store-ui-texts` 3.1).** Same setup with undamaged files. While the conflict window is open, make the Store copy's `RoamingState\words.json` read-only (create an empty one if it isn't there), then choose "Remove the installer copy" with the import. Clear the read-only attribute afterwards.
  Expected: a message names `words.json` and asks to keep the installer copy for now; Installed apps doesn't open; the Store copy restarts and offers the move again.
  Observed:

## add-interface-languages

Written against the `change/add-interface-languages` branch. Unit tests check every language for missing texts, placeholders, access keys, plural forms, missing letters and cut-off text; the build checks each package for every language. Use only invented Words. None of these was run by hand yet.

- [ ] **Review by native speakers.** For each of German, Polish, Spanish, French, Kazakh, Czech, Italian, Portuguese (one from Brazil and one from Portugal), Turkish, Greek and Bulgarian, a native speaker reads the interface, the wizard and `README.<code>.md` beside the English texts. Start with privacy, removing data, uninstalling and administrator rights, then the names of Windows pages ("Installed apps", "Startup") on a Windows in that language.
  Expected: every text means what the English one says and sounds natural. Corrections follow `docs/translation.md`; its note at the top names each language once it is reviewed.
  Observed:
- [ ] **One-file wizard in a new language (5.1).** On a test account run the release's `NavpakySetup.exe` and choose Deutsch, then Ελληνικά, on the first page. Finish the install with Ελληνικά and start Navpaky.
  Expected: the wizard switches at once on each choice; Navpaky starts in Greek, and Settings → General shows Ελληνικά.
  Observed:
- [ ] **Uninstall prompts in a new language.** With that copy, uninstall Navpaky from Windows' list of installed apps.
  Expected: the question about keeping the data is in Greek, with whole text and buttons.
  Observed:
- [ ] **Same as Windows.** On a PC whose Windows display language is one of the eleven new languages, install Navpaky with "Same as Windows".
  Expected: the wizard and Navpaky use that language. On a Russian Windows they use Ukrainian, on another language English.
  Observed:
- [ ] **Older version with a new choice.** Choose Deutsch in Navpaky 1.1.0, quit it, and start a portable v1.0.0 on the same account.
  Expected: v1.0.0 starts in English with every other setting kept.
  Observed:

## improve-quick-panel-and-word-lists

Written against the `change/improve-quick-panel-and-word-lists` branch. Unit tests cover the engine's last Word, import and export with real files, the figures, the pause, the panel's size and its texts in every language. These checks need a real desktop. Use only invented Words. None of these was run by hand yet.

- [ ] **Leave the last Word alone.** In Notepad with English (US), type "ntcn" and Space so that Navpaky corrects it. Wait 10 s, left-click the tray icon and choose "Never correct the last word I typed". Close the panel and type "ntcn" and Space again. Then open the panel, repeat with another Word and choose "Take back".
  Expected: the panel names "ntcn" only after the click; the second "ntcn" stays; after "Take back" the other Word is not in Settings → Apps and words. The same works with the tray icon under the hidden-icons arrow.
  Observed:
- [ ] **No last Word after a password field.** Type a Word in a browser, click into a password field, type there, then open the panel. Repeat without the password field but after 3 minutes.
  Expected: the button is off and the panel says there is no recent word.
  Observed:
- [ ] **Straight to a Layout.** With three Layouts, type in Notepad, then in a browser, and choose each Layout in the panel. Repeat with two Layouts of one Language, and with a window that runs as administrator in front before the panel opens.
  Expected: the app switches to the chosen Layout and the chip follows; two Layouts of one Language have different names; for the elevated window the chip goes back to the Layout it has.
  Observed:
- [ ] **A day's pause.** Choose 24 h, note the end, quit and start Navpaky, sign out and in, then open the panel and choose Resume.
  Expected: the same end is shown after both; Resume turns correction on at once. The tray menu offers "For 1 day" too.
  Observed:
- [ ] **Panel on a low screen.** Set the scale so that the work area is lower than the panel (for example 1366×768 at 125%), with the taskbar at the bottom and, on Windows 10, at the top. Open the panel and pause.
  Expected: the panel stays between the screen's edge and the taskbar, scrolls with the wheel and with Tab, and grows without covering the taskbar.
  Observed:
- [ ] **Screen reader.** With Narrator, walk through the panel and Settings → Apps and words with Tab; choose a Layout, a Pause, "Never correct…", "Take back"; search; import a file.
  Expected: every control is read with its name and state, the strip is read with its figures, the note after "Never correct…" and the result of the import are read without moving the focus, and the focus never disappears.
  Observed:
- [ ] **Export and import.** Export the lists, look at the file in Notepad, remove a word in Settings and import the file. Import a photo renamed to `.json`. Do both in the Store copy too.
  Expected: the counts match, the removed word is back, nothing else changed; the photo is refused with nothing imported.
  Observed:

## fix-earlier-words-by-hotkey

Written against the `change/fix-earlier-words-by-hotkey` branch. Unit tests cover the engine against a simulated text, the check before a replacement, the setting and its texts in every language. These checks need a real desktop. Turn Auto Correction off, choose Settings → Hotkey → "Fix the previous word", and use only invented Words. None of these was run by hand yet. "Checked by" says what a [desktop set](add-typing-desktop-checks.md) takes over.

- [ ] **Several Words.** With English (US) current, type "ghbdtn yt vbh" and press the Hotkey three times, then once more. Do it in Notepad, WordPad or Word, a multi-line field in Edge or Chrome and Windows Terminal, once with a Space at the end and once with two spaces between two Words.
  Expected: one Word further back with each press, the rest of the text and its spaces unchanged, the caret at the end, the Layout Russian after the first press and after every other; the fourth press does nothing. In Word the font and size stay.
  Checked by: Set `earlier-words`, not run yet: test window, Notepad and a browser. By hand: WordPad or Word (font and size) and Windows Terminal, which the tool can't read or doesn't drive.
  Observed:
- [ ] **App that doesn't show its text.** Repeat in an app where Navpaky can't read the text, such as VS Code without its screen-reader mode.
  Expected: the first press corrects the last Word, the next ones change nothing, not even the Layout.
  Checked by: Set `earlier-words`, not run yet: VS Code. Nothing left by hand.
  Observed:
- [ ] **Text changed by the app.** In Word, type an invented wrong-layout Word, then a word Word corrects by itself (such as "teh"), then another wrong-layout Word, and press the Hotkey twice.
  Expected: the last Word is corrected; the second press changes nothing.
  Checked by: By hand: it needs Word and its own corrections.
  Observed:
- [ ] **Ctrl+Z.** After two presses in Notepad press Ctrl+Z, then the Hotkey. Then type "ghbdtn", Space with Auto Correction on, and press the Hotkey.
  Expected: Ctrl+Z puts back only the second Word and keeps the Layout; the next press goes on with the Word before it; the Auto Correction is undone.
  Checked by: Set `earlier-words`, not run yet. Nothing left by hand.
  Observed:
- [ ] **Typing and clicking during a long step.** Type ten short Words, press the Hotkey until the first is reached, and type "f" during the last steps. Repeat and click elsewhere in the text instead.
  Expected: "f" comes after the whole text. After the click nothing is typed at the new caret; note whether Words after the corrected one are missing (known limit, design "Risks") and whether the app's undo brings them back.
  Checked by: Set `earlier-words`, not run yet: the letter. By hand: the click, because a person has to judge what the known limit leaves and what the app's undo brings back.
  Observed:
- [ ] **Leaving during the Undo of a long step.** Correct the first of ten Words by going back, press Ctrl+Z and switch to another window at once with the mouse.
  Expected: the other window gets neither text nor the Ctrl+Z.
  Checked by: Set `earlier-words`, not run yet. Nothing left by hand.
  Observed:
- [ ] **What ends it.** Between two presses click, press an arrow, wait 11 s, or switch the Layout with Windows' shortcut.
  Expected: the next press does not touch the earlier Words.
  Checked by: Set `earlier-words`, not run yet. Nothing left by hand.
  Observed:
- [ ] **Every Hotkey.** Repeat the first check with Win+Space, Ctrl+Space and a custom combination, holding the modifier between the presses.
  Expected: the same result; Start doesn't open, and no modifier stays pressed.
  Checked by: Set `earlier-words`, not run yet. Nothing left by hand.
  Observed:
- [ ] **Screen reader and keyboard.** With Narrator, reach the two options in Settings → Hotkey with Tab and the arrow keys and choose each.
  Expected: Narrator reads the option, its state and "When I press the Hotkey again".
  Checked by: By hand: someone has to listen to Narrator.
  Observed:
- [ ] **Older version.** With "Fix the previous word" chosen, quit Navpaky 1.1.0 and start a portable v1.0.0 on the same account.
  Expected: v1.0.0 keeps every setting it has, and a second press undoes.
  Checked by: By hand: it needs v1.0.0 on an account of its own.
  Observed:

## add-typing-languages

Written against the `change/add-typing-languages` branch. Unit tests cover the Key Maps, the Language Profiles, the detection rules and the word lists' format; `tools/Navpaky.Accuracy` measures detection on held-out text. Nothing below was run on a real desktop yet. "Checked by" says what a [desktop set](add-typing-desktop-checks.md) takes over; it loads the Layouts for the session only. By hand, use a test account or a virtual machine, add each Layout in Windows' language settings, and take the wrong-layout text by typing a word of that Language with English (US) current.

- [ ] **Each new Language.** With English (US) and the Layout (Belarusian, Bulgarian, Kazakh, Georgian, Armenian, Hebrew) installed, type a common word of the Language in English (US) and press Space, then an English word in the other Layout and press Space. Do it in Notepad, a field in Edge or Chrome, and Word.
  Expected: both words are corrected and the Layout switches; Ctrl+Z puts the word back. The tray icon shows the Language's code.
  Checked by: Set `typing-languages`, not run yet: every Language in the test window, Hebrew also in Notepad and a browser. By hand: the other five in Notepad and a browser, all six in Word, and the code on the tray icon.
  Observed:
- [ ] **Right-to-left text.** With Hebrew, correct a word at the start, in the middle and at the end of a line that also holds an English word, in Notepad with right-to-left reading order on and off, in Word and in a browser field. Repeat with the Hotkey, with a selection, and with "Fix the previous word" over three words.
  Expected: exactly the wrong word changes, the text around it and the caret's place in typing order stay, and Undo restores it.
  Checked by: Set `typing-languages`, not run yet: the three places in a line and "Fix the previous word", with left-to-right reading order in the test window. By hand: right-to-left reading order, the Hotkey on a selection, Word and the caret's place, which a person has to look at.
  Observed:
- [ ] **Letters on the number row.** With an Armenian Layout, type a word whose first letter is on a digit key while English (US) is current. Then type "2026", "3.5" and "12:30" in English (US), each followed by an English word.
  Expected: the word is corrected, at the latest with the next word; the numbers stay.
  Checked by: Set `typing-languages`, not run yet. Nothing left by hand.
  Observed:
- [ ] **Layouts sharing letters.** With Russian, Ukrainian and Belarusian installed, write several correct sentences in each.
  Expected: no Correction of a right word that you would call wrong behaviour; note any that happens by its kind, not its text.
  Checked by: By hand: someone has to write sentences and judge them.
  Observed:
- [ ] **Names in Settings.** Open Settings → Apps and words in each interface language, open the field that adds a Learned Word and choose each Language; look at the quick panel with Georgian, Armenian and Hebrew installed.
  Expected: every name fits and reads right; the Georgian Layout is "ქართული".
  Checked by: By hand: someone has to see whether the names fit and read right.
  Observed:
- [ ] **Native-speaker review.** A speaker of each new Language reads its one- and two-letter words (`data/sources/<code>/short-words.txt`), and speakers of the interface languages read the six new Language names.
  Expected: no word that isn't one, none of the common ones missing.
  Checked by: By hand: it needs native speakers.
  Observed:
- [ ] **Older version.** With Learned Words in a new Language, quit Navpaky 1.1.0 and start a portable v1.0.0 on the same account; also import a list exported by 1.1.0 there.
  Expected: v1.0.0 keeps the English, Russian and Ukrainian words, the Protected Words and every setting. It does not know the other words and drops them when it next saves the list.
  Checked by: By hand: it needs v1.0.0 on an account of its own.
  Observed:

## support-altgr-and-dead-keys

Written against the `change/support-altgr-and-dead-keys` branch. Unit tests cover the Key Maps, the Word as keys, the detection rules and the hook's rules; CI compares the dead-key tables with Windows' real answers. What applications do with injected keys while a dead key waits can only be seen on a real desktop. "Checked by" says what a [desktop set](add-typing-desktop-checks.md) takes over. By hand, use a test account or a virtual machine with English (US), Russian, Polish (Programmers), Spanish and Russian - Mnemonic installed, and invented words.

- [ ] **AltGr letters.** With Polish (Programmers), in Notepad, a browser field and Word, type a few words with "ą", "ę" and "ł", some of them ending with one, at normal speed and fast. Then type a Russian word with English (US) current, Space, and at once a word that begins with AltGr+a.
  Expected: every letter arrives, no menu opens, no letter is lost or doubled, and the first word is corrected.
  Checked by: Set `altgr-and-dead-keys`, not run yet: test window, Notepad and a browser. By hand: Word.
  Observed:
- [ ] **AltGr held during a Correction.** With a Russian Layout current type a word meant for Polish (Programmers), press the Hotkey, and at once hold AltGr with the next letter, before the Correction ends. (Navpaky does not correct Polish while typing yet.)
  Expected: the text is right, and after AltGr is released no Ctrl or Alt stays pressed (type a letter, then click a link).
  Checked by: Set `altgr-and-dead-keys`, not run yet. Nothing left by hand.
  Observed:
- [ ] **Hotkey after combined letters.** With Spanish current, type "tal", ´, "a" and press the Hotkey, then the Hotkey again. Repeat with the text selected.
  Expected: the word turns into the other Layout's text with nothing left over or missing, and comes back whole.
  Checked by: Set `altgr-and-dead-keys`, not run yet: test window. By hand: other applications.
  Observed:
- [ ] **Waiting dead key.** With Spanish current, type "tal", ´ and press the Hotkey; then in a new line "tal", ´, Backspace, "a" and Space; then ´, x, Backspace.
  Expected: the first only switches the Layout; Backspace takes the accent alone; Navpaky corrects nothing in the third.
  Checked by: Set `altgr-and-dead-keys`, not run yet: test window. By hand: what Backspace removes in other applications.
  Observed: write down, per application, what Backspace removed.
- [ ] **Space after a dead key.** With US-International current, type "dogs", ', Space, Space.
  Expected: "dogs' " appears, once each; the first Space is not held or doubled.
  Checked by: Set `altgr-and-dead-keys`, not run yet: test window. By hand: other applications.
  Observed:
- [ ] **Russian - Mnemonic.** With it and English (US) installed, type a common Russian word in English (US) and an English word that ends with "s" in Russian - Mnemonic, each followed by another word.
  Expected: both are corrected, the second at the latest with the next word; Ctrl+Z puts them back.
  Checked by: Set `altgr-and-dead-keys`, not run yet. Nothing left by hand.
  Observed:
- [ ] **Own Ctrl+Alt Hotkey.** With Polish (Programmers) installed, set the Hotkey to Ctrl+Alt+A. Press AltGr+A, then left Ctrl+left Alt+A.
  Expected: the first types "ą", the second is the Hotkey.
  Checked by: Set `altgr-and-dead-keys`, not run yet. Nothing left by hand.
  Observed:
- [ ] **Remote Desktop.** Repeat the first and the last item inside a Remote Desktop session.
  Expected: the same.
  Checked by: By hand: it needs a second PC.
  Observed:
- [ ] **Windows on Arm.** On an Arm PC, install Spanish and type "tal", ´, "a" with the Hotkey.
  Expected: Navpaky works; it does not convert words with dead keys, and the diagnostics show one `LayoutFileUnreadable` Incident with the reason `UnsupportedMachine`.
  Checked by: By hand: it needs an Arm PC.
  Observed:

## add-more-typing-languages

Written against the `change/add-more-typing-languages` branch. Unit tests cover the Key Maps, the Language Profiles and the detection rules; `tools/Navpaky.Accuracy` measures detection on held-out text. Nothing below was run on a real desktop yet. "Checked by" says what a [desktop set](add-typing-desktop-checks.md) takes over; it loads the Layouts for the session only. By hand, use a test account or a virtual machine and add each Layout in Windows' language settings.

- [ ] **Each new Language.** With Russian or Ukrainian and the Layout (Greek, Polish, Czech, Slovak, German, Spanish, French, Italian, Portuguese, Turkish, Hungarian, Romanian, Lithuanian) installed, type a common word of the Language without AltGr letters in the Cyrillic Layout and press Space, then a Cyrillic word in the other Layout and press Space. Do it in Notepad and in a field of Edge or Chrome.
  Expected: both words are corrected and the Layout switches; Ctrl+Z puts the word back. The tray icon shows the Language's code.
  Checked by: Set `typing-languages`, not run yet: every Language beside Russian in the test window, Greek also in Notepad and a browser. By hand: the other twelve in Notepad and a browser, and the code on the tray icon.
  Observed:
- [ ] **English in another Latin Layout.** With only German and Ukrainian installed, write a few English sentences in the German Layout.
  Expected: Navpaky changes nothing.
  Checked by: By hand: the set can't take away the PC's own English Layout.
  Observed:
- [ ] **Everyday writing.** For two weeks, someone who types one of these Languages every day, with English and a Cyrillic Layout installed, notes each wrong Correction by its kind, not its text.
  Expected: fewer than one wrong Correction in 200 words.
  Checked by: By hand: it needs someone who writes the Language for two weeks.
  Observed:
- [ ] **Letter behind AltGr.** With Russian current, type a Polish word that has a letter on AltGr, then press the Hotkey.
  Expected: as the user guide says, the word is not corrected into the Polish one; no menu opens and no modifier stays pressed.
  Checked by: Set `altgr-and-dead-keys`, not run yet. Nothing left by hand.
  Observed:
- [ ] **Rare word learned.** With Russian, Ukrainian and Belarusian installed, type a rare Ukrainian word in the Russian Layout, so that Navpaky leaves it, and press the Hotkey. Type it again and press Space.
  Expected: the second time it is corrected at once. After Ctrl+Z it is no longer in Settings → Apps and words.
  Checked by: Set `typing-languages`, not run yet: it reads the worker's list of Learned Words. By hand: a look at Settings → Apps and words.
  Observed:
- [ ] **Names in Settings.** Open Settings → Apps and words in each interface language, open the field that adds a Learned Word and choose each new Language.
  Expected: every name fits and reads right.
  Checked by: By hand: someone has to see whether the names fit and read right.
  Observed:
- [ ] **Native-speaker review.** A speaker of each new Language reads its one- and two-letter words (`data/sources/<code>/short-words.txt`), and speakers of the interface languages read the 13 new Language names.
  Expected: no word that isn't one, none of the common ones missing.
  Checked by: By hand: it needs native speakers.
  Observed:
- [ ] **Older version.** With Learned Words in a new Language, quit Navpaky 1.1.0 and start a portable v1.0.0 on the same account.
  Expected: v1.0.0 keeps the English, Russian and Ukrainian words, the Protected Words and every setting.
  Checked by: By hand: it needs v1.0.0 on an account of its own.
  Observed:

## hide-telemetry-until-backend

Tests cover what the page and the window contain, their tab stops, their UI Automation tree and whole texts in every language, with and without servers.

- [ ] **Diagnostics and privacy.** Open Settings → Diagnostics and privacy, in the light and the dark theme, and go through it with Tab and with Narrator.
  Expected: two cards, statistics to diagnostics export and the two keyboard switches; no report switch, no "Show what was sent", no "Stay in touch", no empty card or gap before About. Tab and Narrator stop at nothing unseen.
  Observed:
- [ ] **Welcome, step 3.** Open **First steps** and go to step 3.
  Expected: the Hotkey and the tray tip, and what the way it was installed adds; no switch about reports and no doubled divider.
  Observed:
- [ ] **From 1.0.0 with reports on.** In a portable v1.0.0 turn on both report switches and change another setting, quit, start 1.1.0 on the same data, change a setting, quit, and start v1.0.0 again.
  Expected: 1.1.0 keeps the other setting. Back in v1.0.0 both report switches are off and every other setting is kept.
  Observed:

## correct-typos

Tests cover which Words are corrected, the Trigger Keys, Undo, the Hotkey, the counter, the log and the Settings page. The desktop checks in [correct-typos.md](correct-typos.md) cover the test window and Notepad; they passed on 2027-01-01.

- [ ] **Everyday typing.** Turn on "Fix swapped letters" and write in Word, a browser, a chat app and VS Code for a while, in English and in Ukrainian.
  Expected: a swapped pair of letters is fixed when you press Space, the text around it is whole, no other word changes, the layout stays and no sound is played.
  Observed:
- [ ] **Undo in the same apps.** After a fix, press Ctrl+Z; after another, the Hotkey.
  Expected: only the fixed word comes back as typed, and typing it again leaves it alone.
  Observed:
- [ ] **Terminal.** In Windows Terminal type a command with a typo and press Enter.
  Expected: the command runs as typed.
  Observed:
- [ ] **Neighbouring key and "е"/"и".** Turn on both experimental switches and write in Ukrainian for a while.
  Expected: endings are never changed; note any right word that was.
  Observed:
- [ ] **Settings and Narrator.** Open Settings → Correction in the light and the dark theme and go through the three switches with Tab and Narrator.
  Expected: Narrator reads each label with "experimental" where it says so, and the note under the switches can be reached.
  Observed:
- [ ] **Texts.** A speaker of each interface language reads the new texts in Settings and in the statistics window.
  Expected: natural wording, and the limits are understood.
  Observed:
