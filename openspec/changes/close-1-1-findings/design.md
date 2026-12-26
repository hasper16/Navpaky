# Design

## Context

`tools/Navpaky.DesktopChecks` types into real windows. Most sets run Navpaky's worker inside the tool. The default set, `tray-and-settings` and `onboarding` also start the Debug app, which reads and writes the user's own data folders. No Win32 or UI Automation API is added; the checks go on calling the present ones from the tool's main thread, and the worker's counters are read on the worker thread in `Observed`.

## Decisions

### D1. The Undo comes last

An Undo makes the typed Word a Protected Word for the rest of the run, so nothing that types the Word again may follow it. `text-replacement` and `manual-correction` run their Undo step last, as `typo-correction` does. In `manual-correction` the later lines correct by Hotkey, which may correct a Protected Word, so they did pass; but they tested a Protected Word without saying so. `tray-and-settings` already undoes last, on word lists the tool removed.

Rejected: a different Word for each step. The checks' Word Evaluator and the documents name the spec's example Words, and the order says the rule in one place.

### D2. A line needs evidence

A line passes only when the run shows that its subject happened. Reading every set found these lines without it:

| Set | Line | What was missing |
|---|---|---|
| `text-replacement` | 6.1 Ctrl+Z that is no Undo (3 lines) | a Correction before the Ctrl+Z |
| `text-replacement` | 3.2 test window, Layout, fast typing; 4.1 Deferred run, Notepad, browser; 4.2 chat box | a replacement: "ghbdtn" typed in Russian reads "привет" as well |
| four sets | the clipboard is untouched | a replacement in the run |
| `auto-correction`, `typo-correction` | lines where a Trigger Key is not held or leaves the Word | that the worker saw the Trigger Key; for the Pause, Excluded App and self-pause lines also the text |
| `typo-correction` | the same typo stays after an Undo | the Undo |
| `manual-correction` | Win+Space in an empty box | that the box was in English (US) before |
| default | 3.3 the password box keeps nothing | that the keys reached the worker and a Password Field had focus |
| default | 4.3 global mode | a Layout the second window did not already have |
| default, `auto-correction` | 5.3 Shift and Caps Lock resynced, Resume (worker and tray); 4.1 after Resume | that the hook was dropped, or the self-pause came |
| `tray-and-settings` | 2.2 EN after switching back; 4.1 the badge disappears | that RU, or the badge, was shown |

"Replaced" means `Verified` or `Retyped`, as `auto-correction` already defines it. The table in the documents stays true, so no line gets a new name.

The typing-speed lines stay as they are: their numbers are the result, and their document says so. What the VS Code line expects changed (D4).

### D3. The app's data files

Before the first start of the app the tool copies every file in the app's two data folders to one folder in the user's temp folder. At the end one step stops the test app, waits until it has exited, and then puts the files back. The app saves on quit, so the order matters; if the app does not stop, nothing is put back and the line says what to do.

- **Every file, not a list.** A list written by hand missed `stats.json`, `incidents.jsonl`, the word-analysis log and `store-copy-notice.txt`. The folders hold only the app's data, a few small files; no install root lies inside them.
- **On disk, not in memory.** Ctrl+C, a closed console or a crash ends the tool without its cleanup. The next run then finds the copy, refuses to start the app, and names `restore-data`, as the language list already does with `restore-languages`. Restoring by itself was rejected: Navpaky may have been used since, and the user should choose.
- **The copy is complete or absent.** It is written under a draft name and renamed when whole. Restoring leaves it in place until every file is back, then renames it before deleting it. Either can stop anywhere and be repeated.
- **One run at a time.** The tool holds a named mutex for as long as it lives, `restore-data` included, so two runs never share the copy.
- **The user can drop the copy.** After a killed run the user may go on using Navpaky and turn the word-analysis log off, which deletes it; `restore-data` would bring it back. The refusal and `restore-data` therefore say when the copy was made and that it undoes everything since, `restore-data` waits for Enter, and `discard-data` deletes the copy instead. Leaving the log out of the copy was rejected: the app deletes the log when it starts with the log off, as the checks start it, and a run did lose one that way. The copy can also outlive the log's seven days while it waits; it stays until the user decides, and Navpaky deletes expired days at its next start after a restore.
- **Only known new files are deleted.** A file that was not there before the run is deleted only when it is on a list of what the Debug app can create; anything else new is left alone. The list was checked against every file name in `src/`. Not on it: `store-conflict.txt` (only a Store copy writes it), `install-id.txt` (only the install hook), `sent.jsonl` (nothing is sent with the default settings the checks use), and the portable copy's files.
- **Nothing is undone by a run that refused.** The start-at-sign-in entries are read, and put back at the end, only once the app is going to be started.
- **Access rights go with the file.** The word-analysis log allows only the user and the system. Each copy gets the rights of its source, both ways.

Rejected: renaming the two data folders aside. It would cover every file without a copy, but a packaged program that starts the tool sees a merged view of these folders, and what a rename does there is not known.

### D4. Why a key was not confirmed, and when a Word is typed again

`InputWorker` already counts rejected keys by cause (`KeyRejects`) and keeps the slowest Password Field check. The tool reads both with the other counters and prints, per Word, the difference in counts. The slowest check is a maximum since the worker started, so the line calls it "slowest so far"; the Word in which it grew is the one that was slow. A value per Word would need product code.

Every line that types a Word prints this for its own Word, whether the worker saw the Layout Switch before it land, and whether English (US) was active in Windows. A switch that did not land is printed and never a reason to repeat. The run at 499ee1d needed it: two lines of `auto-correction` failed with no replacement and nothing said why.

An unconfirmed key drops the Word. That is the privacy guard of spec keyboard-capture at work, not a fault, so such a Word says nothing about the line's subject and the tool types it again.

- **Only on the counters' word.** The Word is repeated when it got no result and the worker counted an unconfirmed key for it. "No replacement" alone is never repeated; that could be a real fault. A Word with a result was evaluated, so it is never repeated either.
- **Bounded and printed.** Three tries in all; the line says how many were dropped and why. The Pause of line 2.3 is long enough for three.
- **Both ways.** A dropped Word also stays as typed, so a line that expects exactly that must not pass on one.
- **Words that belong together** are repeated together, but not when a Word before the dropped one went wrong.
- **The count starts after the box is empty.** The A of the tool's Ctrl+A is a character key, too; the tool waits until the worker has handled it.

Not repeated: the selection lines of `manual-correction`, where Navpaky reads the selected text and not the typed keys.

Line 5.4 follows the same rule. It expected the third Word to be retyped, which fails when a key drops one of the first two. It now counts two Mismatches before the retyped Word, passes over dropped Words, and stops after six Words. A Word without a result and without an unconfirmed key fails the line.

### D5. One Word before line 2.1

`auto-correction` types one Word before 2.1 and prints its result without judging it. The first Word of a process takes much longer than the next ones, and in a Debug build it was `TooLate` in 2 of 4 runs. The build that users get does not show this: in 10 runs of builds like the published one, five each of 1.0.0 and 1.1.0, the first Word was corrected every time. The line is about the Trigger Key, so it should not fail for how the tool is built. The time itself, 20 to 25 ms against the 5 ms of spec wrong-layout-detection, is a proposal in the roadmap.

Rejected: running the sets from a Release build. The checks of the watchdogs and the self-pause need the Debug build.
