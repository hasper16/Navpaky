# Desktop checks: add-text-replacement

The engine's Corrections, runs and Undo rules, the hook's holding rules, the input it injects and the verification decision are covered by unit tests. What needs a real Windows desktop is checked by a tool, plus two short checks by hand. Tick a task in `tasks.md` once all of its checks pass on the commit under review.

## Automated: `tools/Navpaky.DesktopChecks text-replacement`

Needs the English (US) and Russian Layouts installed. Close every running Navpaky and input probe, then run from the repository root (Debug build, the default):

```bash
dotnet run --project tools/Navpaky.DesktopChecks -- text-replacement
```

Do not touch the mouse or keyboard for about 3 minutes. The tool runs Navpaky's worker in its own process with a Word Evaluator that corrects only the spec's example Words ("ghbdtn" → "привет", "yt pyf." → "не знаю") from English (US) to Russian. It opens its own test windows, Notepad on an empty file in the temp folder, the local test page (`tools/Navpaky.DesktopChecks/check-page.html`, invented fields) in the default browser and a console; it types and reads the text back through UI Automation. It prints one ✅ or ❌ line per check, a summary, and exit code 1 when any check fails. Output carries booleans, lengths, kinds and codes only, never text. At the end it restores Caps Lock and the mouse position, empties and saves the Notepad file, closes its tab, closes any Notepad process the run started (a Notepad you had open keeps running) and deletes the file, and closes its windows, the test page tab and the console. It never reads or writes the clipboard: it compares the clipboard's sequence number before and after.

| Task | What the tool checks |
|---|---|
| 3.2 | In a test window, "ghbdtn" + Space reads "привет " with the space after the Word, and the Layout is then Russian; Space and three letters sent in one burst during the Correction follow it in order |
| 4.1 | The corrected Word, then the Space, in Notepad and a browser text box; in the default console (Windows Terminal) and a classic conhost window the corrected Word, retyped (`Retyped`) (each console check first proves the buffer is read by finding digits typed before the Word); a Deferred run "yt pyf." + Space reads "не знаю " |
| 4.2 | In the test page's chat box, where Enter sends the message, "ghbdtn" + Enter sends "привет"; the clipboard sequence number is unchanged after every Correction and Undo |
| 5.1 | In Notepad and the browser text box the text was checked and selected through UI Automation (`Verified`), not retyped |
| 5.2 | Text before the caret that differs from the Word (letters the hook ignores, as an autocomplete would add) is left alone, with a `CorrectionCancelled` Incident |
| 5.4, 5.5 | When VS Code is installed: a separate VS Code with a throwaway profile and its word suggestions on gets Words on one line, typed at a person's pace so the suggestion list opens while they are typed. An unreliable readback cancels two Corrections (Mismatch), then a Word is retyped: usually the third. A Word dropped for an unconfirmed key counts as neither, and the tool types at most six. A Word without a result and without an unconfirmed key fails the line, and so does any other result, except `Verified`: a Word replaced after a reliable readback passes, whenever it comes. Read back from the saved file, no Word is damaged and the last one is corrected; skipped when VS Code is absent. For each Word the line says how many keys were not confirmed, by cause, and the slowest Password Field check so far in ms |
| 6.1 | Ctrl+Z 1 s after a Correction restores "ghbdtn " and English (US), is reported as an Undo and does not reach the window; after 6 s, after another letter, or after an Enter-triggered Correction, Ctrl+Z reaches the window and nothing is undone. The Undo is the last step, because it makes the Word a Protected Word for the rest of the run |

Close your own VS Code first: a line of its own fails when the storage that all VS Code profiles share was written during the run. That storage also holds the sign-ins, and runs before this line was added could remove them, so VS Code may ask you to sign in to GitHub again. Now every folder of the separate VS Code lies in the test folder.

`dotnet run --project tools/Navpaky.DesktopChecks -- console-probe` (about two minutes, no Navpaky corrections) types into the default console and into a classic conhost window, seven ways each, and reports per way whether the corrected Word shows, after proving the buffer read by digits typed first, plus each window's class: Backspaces then Unicode characters in one call, Unicode alone, one call per key, a 150 ms pause after the Backspaces, the keys typed in the Russian Layout, the keys by scan code alone, and erase, verified switch to Russian, retype the keys. It decides how Navpaky replaces text in consoles.

Last run: 19 of 19 at cf5870b on the owner's desktop, 2027-01-01 (Debug build; English (US), Ukrainian (Enhanced) and Russian Layouts), 65 s; the input-language list, the clipboard and Navpaky's data files unchanged, nothing left running. No Word had to be typed a second time. 5.4 gave Mismatch/Mismatch/Retyped with no unconfirmed key; the slowest Password Field check took 51.6 ms.

Runs before: **not passed.** At 3530f7a on the owner's desktop, 2026-12-26 (Debug build; English (US), Ukrainian (Enhanced) and Russian Layouts; Firefox as default browser, Windows Terminal as default console, VS Code 1.150.0); the input-language list and the clipboard unchanged, nothing left running.

- As it was at that commit: 11 of 19, 100 s. The set was out of date: step 6.1 undid the Correction of "ghbdtn" in the middle of the run, and since `add-word-learning` one Undo makes that Word a Protected Word, so the later lines that typed it again found nothing corrected (8 failures). The three 6.1 lines where Ctrl+Z is no Undo passed without a Correction before them, so they proved nothing in that run. `close-1-1-findings` corrected both.
- In a local copy of the tool with the Undo step last (not committed): 18 of 19 twice, 72 s. The line left is 5.4, VS Code: Mismatch/no replacement/Mismatch in both runs, so the third Word was not corrected; no Word was damaged. In the second Word one key was not confirmed.

VS Code in 1.0.0 and 1.1.0, compared on 2026-12-26 in builds like the published one, two runs each: Mismatch/Mismatch/Retyped every time, so the failure above did not come back in either version. The code that confirms keys is the same in both. The slowest Password Field check took 17 and 155 ms in 1.0.0, 10 and 13 ms in 1.1.0.

Earlier clean run: 19 of 19 three times in a row at 67d97a1 (owner's desktop: Windows Terminal as default console, classic conhost, English (US) and Russian Layouts, VS Code installed; 5.4 gave Mismatch/Mismatch/Retyped, the suggestion row focused in 11 samples and 2 focus moves that kept the Word), with the change-4 run 35 of 35; Layout list unchanged; nothing left running.

If the browser does not expose the page's boxes to UI Automation, the browser lines fail with that reason; make Edge or Chrome the default browser and run again.

## By hand

These need apps the tool cannot drive reliably. The app gets its own Word Evaluator only in `add-auto-correction`, so run the worker with the checks' evaluator, which corrects only the spec's example Words:

```bash
dotnet run --project tools/Navpaky.DesktopChecks -- try-corrections
```

It prints one line per replacement (`Verified`, `Retyped`, `Mismatch` or `TooLate`), Undo and Incident, never text. Press Enter in its window to stop it. Use English (US) as the starting Layout.

- [x] **Electron editor (4.1, 5.4, 5.5).** In your own VS Code, in a plain-text file, type "ghbdtn" and Space three times on one line, letting the suggestion list open.
  Expected: the first two times `try-corrections` prints `Replacement Mismatch` (VS Code's readback is unreliable) and nothing changes; from the third time the line reads "привет " (`Replacement Retyped`) and the Layout is Russian; nothing else in the file changed. Ctrl+Z right away gives back "ghbdtn " and English (US).
- [x] **Chat app with Enter (4.2).** In Telegram Desktop, in Saved Messages, copy some text first, then type "ghbdtn" and press Enter.
  Expected: the sent message reads "привет"; pasting afterwards gives the text copied before.

By hand, last run: both items passed at 08c60c4 on the owner's desktop (VS Code: Mismatch twice, then Retyped, and Ctrl+Z restored the Word; Telegram: the corrected message was sent and the clipboard kept its text). The owner waived running them again at 79f43b2 and 67d97a1, which added only a diagnostic counter to src/ after 08c60c4.
