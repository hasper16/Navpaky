# Desktop checks: add-keyboard-capture-and-layouts

Word rules, Layout mapping, switch verification and both watchdogs are covered by unit tests. What needs a real Windows desktop is checked by a tool, plus three short checks by hand. Tick a task in `tasks.md` once all of its checks pass on the commit under review.

## Automated: `tools/Navpaky.DesktopChecks`

Close every running Navpaky and input probe, then run from the repository root (Debug build, the default):

```bash
dotnet run --project tools/Navpaky.DesktopChecks
```

Do not touch the mouse or keyboard for about 5 minutes. The tool opens its own test windows, a local test page (`tools/Navpaky.DesktopChecks/check-page.html`, invented fields) in the default browser and a console, types invented text, and prints one ✅ or ❌ line per check, a summary, and exit code 1 when any check fails. Output carries counts, kinds and codes only, never typed text. At the end it restores what it changed: the language list, the per-window input setting, Caps Lock, the mouse position and Navpaky's data files; it closes its windows, the test page tab and the console.

Before the app starts, the tool copies every file in Navpaky's two data folders, the word-analysis log included, to `%TEMP%\navpaky-desktop-checks-data`; once the app has exited it puts them back and deletes the copy. A run that was stopped half-way leaves the copy, and the next run refuses to start the app until you decide about it. To put the files back, close Navpaky and run the command below. It undoes everything Navpaky saved or deleted since the copy was made, so it also brings back a word-analysis log you deleted in the meantime; it names the time of the copy and waits for Enter.

```bash
dotnet run --project tools/Navpaky.DesktopChecks -- restore-data
```

To keep Navpaky's files as they are now and delete the copy instead (but not after a `restore-data` that was interrupted: some files are back and some are not, so run `restore-data` again):

```bash
dotnet run --project tools/Navpaky.DesktopChecks -- discard-data
```

| Task | What the tool checks |
|---|---|
| 2.1 | No Incident at start-up; a tagged injected key is ignored; an untagged one is a `Character`; typed keys build the Word; a click reaches the worker |
| 3.2 | A classic masked Win32 edit is a Password Field and keeps nothing; an ordinary edit is not one |
| 3.3 | On the test page, ten rounds by click and ten by Tab/Shift+Tab, typing at once: the user-name box builds Words, the password box keeps `Word keys = 0` |
| 4.1 | Adding a spare language (German, French or Italian) shows its Layout within 5 s; removing it drops it; the language list is back as before |
| 4.3 | Per-window mode: two test windows and a console keep their own Layouts; global mode: the Layout follows to the next window, there and back |
| 4.4 | A verified switch lands in a test window, a browser text box and a console, with no `SwitchNotLanded` |
| 5.3 | A hook stalled past Windows' limit is dropped and reinstalled; Shift released and Caps Lock toggled while it was gone are resynced; a second drop pauses Navpaky; Resume ends the pause; the Debug app, started with `--check-self-pause --check-auto-resume`, shows the self-pause in its tray with Resume, Resume clears it, and quitting ends the process |
| 5.5 | Two freezes record `InputFrozen`, then `FreezeRestart`; the Debug app started with `--check-freeze` restarts itself and saves the restart time |

Last run: 36 of 36 at cf5870b on the owner's desktop, 2027-01-01 (Debug build; English (US), Ukrainian (Enhanced) and Russian Layouts), 161 s; the input-language list and Navpaky's data files with their access rights unchanged, an invented word-analysis log included, the start-at-sign-in entry present, nothing left running.

Run before: 36 of 36 at 3530f7a on the owner's desktop, 2026-12-26 (Debug build; English (US), Ukrainian (Enhanced) and Russian Layouts; Firefox as default browser, Windows Terminal as default console) in 154 s; the input-language list unchanged, nothing left running. At that commit the tool did not yet put back `incidents.jsonl`, to which the watchdog checks add lines; it was put back by hand from a copy. The app also deleted the word-analysis log when the checks started it, and it was not put back.

Earlier runs: 30 of 30 at a11ca63 and 35 of 35 at e88f8e3 (owner's desktop, Firefox as default browser; product code unchanged since 547e0fc); the language list was restored each time. With the checks by hand below, all desktop checks of this change have passed.

If the browser does not expose the page's boxes to UI Automation, the 3.3 lines fail with that reason; make Edge or Chrome the default browser and run again.

Before a run, minimise every window that runs as administrator: such a window in front blocks the tool's injected clicks, and a check whose click did not bring its window to the front now stops with that reason instead of typing elsewhere. Also close any browser tab titled "Navpaky desktop check" left by an earlier run: the tool refuses to use the browser while one is open, because it would find that page instead of its own and click into other boxes. It first checks that its clicks reach the page's own boxes ("3.3 clicks reach the page's own boxes") and types the rounds only then. At the end it closes the tab only when the page is in front, and says so when it had to leave it open.

## By hand

Use invented text.

- [x] **Elevated window (3.1).** Run `dotnet run --project tools/Navpaky.InputProbe` (one probe only). Open Notepad, then a Command Prompt with "Run as administrator", then Notepad again; type a few letters in each.
  Expected: Notepad gives `IsElevated = False`, the elevated console `IsElevated = True`, Notepad again `IsElevated = False`; no `INCIDENT` line while typing in the elevated console.
  Note: on a machine where UAC elevates Windows binaries without a prompt (ConsentPromptBehaviorAdmin = 5), no prompt appears; the secure-desktop case is then covered only by `InputDesktopTests`.
- [x] **Modifiers after Win+L (3.1).** With the probe running, press Win+L, unlock, click into Notepad and type a letter.
  Expected: the letter's `KeyDown` line shows `Modifiers = None`.
- [x] **Self-pause in the tray (5.3).** Covered by the desktop checks' "5.3 the app's tray" steps (pause shown with Resume, Resume clears it, Quit ends the app); no step by hand.
