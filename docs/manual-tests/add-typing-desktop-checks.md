# Desktop checks: add-typing-desktop-checks

Three functions of 1.1.0 on a real desktop: "Fix the previous word", AltGr letters and dead keys, and the 19 new typing Languages. Which Decision is right is covered by unit tests and [accuracy](../accuracy.md). These sets check the way from the keys to the screen.

## Automated: `tools/Navpaky.DesktopChecks`

Needs the English (US) and Russian Layouts installed, each the first of its language. Close every running Navpaky, then run from the repository root (Debug build, the default), one after the other:

```bash
dotnet run --project tools/Navpaky.DesktopChecks -- earlier-words
dotnet run --project tools/Navpaky.DesktopChecks -- altgr-and-dead-keys
dotnet run --project tools/Navpaky.DesktopChecks -- typing-languages
```

Each prints first how long it takes: at most about 4, 3 and 4 minutes; the first two runs took up to 105, 84 and 133 s. Do not touch the mouse or keyboard meanwhile. The sets run Navpaky's worker in their own process and change the settings in memory only. They type into their own test window, Notepad on an empty file in the temp folder, a page in the default browser, and a separate VS Code with a throwaway profile. They print one ✅ or ❌ line per check, a summary, and exit code 1 when any check fails; the summary also names a check that was skipped. Output never carries text: when a text differs, the line says at which character and what kind stands there, such as a space or the next expected one.

All VS Code profiles of a user share one storage, which also holds the sign-ins, and a VS Code with another profile removes sign-ins it cannot decrypt. So every folder of the separate VS Code lies in the test folder, here and in `text-replacement`: the six that `code --transient` moves. A line in both sets fails when the shared storage was written during the run; close your own VS Code first, as it writes there too. If you ran `earlier-words` or `text-replacement` before this was added, VS Code may ask you to sign in to GitHub again.

The Words come from the shipped Language Profiles at run time. The engine plays every step in the tool's own process, and the desktop must show the same text and Layout after each. Navpaky must also have evaluated as many Words as the engine alone, so a Word that stays as typed counts only when Navpaky looked at it. A Word is typed again, at most twice, only when Navpaky counted a key it could not confirm.

Navpaky starts a replacement only within 50 ms of the key that asked for it; later it leaves the text alone and the key goes to the app. On a busy PC that can happen, and it is no fault. So when a step ends with `TooLate`, and only then, the whole line is played again from an empty box, with new Words where its text is not fixed. Three late tries fail the line. Each line of steps prints how many tries were late, and the summary names the lines that had any, passed or not.

### Layouts

`altgr-and-dead-keys` and `typing-languages` load the Layouts they need for the Windows session only. Nothing is added to the language list or the registry, and Windows downloads nothing. One Language at a time is loaded beside the PC's own Layouts. The last line compares the loaded Layouts and the language list with those before the run.

Navpaky can notice late that a Layout is gone. The set then unloads it once more; if Navpaky still lists it, the set prints its code and goes on. A Layout that is missing fails the lines that need it, and one that Windows still has loaded at the end fails the last line.

When a run is stopped halfway, a guard process unloads the Layouts. If that was stopped too, the next run of either set does it, or:

```bash
dotnet run --project tools/Navpaky.DesktopChecks -- restore-layouts
```

Signing out of Windows removes them in any case.

### earlier-words

| Check | What the tool expects |
|---|---|
| Several Words | With "Fix the previous word" on and Auto Correction off, "ghbdtn yt vbh": three presses give the three texts of the user guide, the fourth changes nothing; also with a Space at the end and with two spaces between two Words. Test window, Notepad, multi-line box in the browser. In Notepad three presses also with the double tap of Shift, where a Word went missing most often |
| Every Hotkey | The same with Win+Space, Ctrl+Space and Ctrl+Alt+K while the modifier stays held; Start stays closed and no modifier stays pressed |
| What ends it | After a click, an arrow key, 11 seconds or a Layout Switch by the user, the next press leaves the earlier Words and switches the Layout |
| Typing during a long step | A letter typed while nine Words are typed again comes after the whole text |
| Ctrl+Z | Takes back one of two steps, and the next press goes on from there (Notepad); after an Auto Correction the Hotkey undoes it |
| App that doesn't show its text | VS Code: only the last Word changes; the next two presses change nothing, the Layout included. Skipped when VS Code is not installed |
| Leaving during the Undo of a long step | The other window gets neither text nor the Ctrl+Z |
| Clipboard | Untouched |

### altgr-and-dead-keys

| Check | What the tool expects |
|---|---|
| AltGr letters | Polish (Programmers): a wrong-layout Word is corrected, and Words that begin or end with an AltGr letter arrive whole, slowly and all keys at once (Navpaky evaluates no Word typed at once, as it cannot confirm the keys); no modifier stays pressed. Test window, Notepad, browser |
| AltGr pressed during a Correction | AltGr goes down with a letter right behind the Hotkey and stays down until the Correction is done: the letter waited for it, the corrected Word is right and no modifier stays pressed |
| Letter behind AltGr | With Russian current the Hotkey does not make the Polish Word, no menu opens |
| Own Ctrl+Alt Hotkey | Ctrl+Alt+A: AltGr+A types its letter, left Ctrl+left Alt+A is the Hotkey |
| Hotkey after combined letters | Spanish: the whole Word turns and comes back whole; with the text selected it turns too |
| Waiting dead key | Spanish: the Hotkey only switches the Layout; Backspace takes the accent alone; nothing is corrected after a letter the accent does not combine with |
| Space after a dead key | US-International: the first Space completes the apostrophe, the second ends the Word |
| Russian - Mnemonic | A Russian Word typed in English (US), and an English one that ends with a dead key, are corrected; Ctrl+Z puts each back |

### typing-languages

| Check | What the tool expects |
|---|---|
| Each new Language | For each of the 19: a Word typed in the wrong Layout is corrected in both directions, the Layout switches, Ctrl+Z puts the Word back. Belarusian, Bulgarian, Kazakh, Georgian, Armenian and Hebrew are checked against English (US), the 13 Latin and Greek ones against Russian. Test window; Hebrew and Greek also in Notepad and the browser |
| Right-to-left text | A Hebrew Word at the start, in the middle and at the end of a line with an English Word; "Fix the previous word" over three Words |
| Letters on the number row | An Armenian Word that begins with one is corrected; "2026", "3.5" and "12:30" in English (US) stay |
| Rare word learned | Russian, Ukrainian and Belarusian: left as typed, corrected by the Hotkey, then at once; Ctrl+Z forgets it. Without a Ukrainian Layout on the PC one is loaded, as Belarusian is |

First run, at 847e68d: `earlier-words` 22 of 22, `altgr-and-dead-keys` 11 of 14, `typing-languages` 27 of 28 with "Rare word learned" skipped. The three AltGr lines and the skip were faults of the tool. Greek in Notepad showed a wrong last letter after Ctrl+Z; its cause is still open.

Second run, at c094879: `text-replacement` 20 of 20, `earlier-words` 22 of 23, `altgr-and-dead-keys` 14 of 14, `typing-languages` 27 of 29, in 61, 104, 65 and 133 s. One line failed because Navpaky reached a Ctrl+Z too late; such a line is now played again. Two lines in Notepad are open: the third press of "Several Words" left text out, and Greek showed a wrong last letter after Ctrl+Z again. Both come from the way Navpaky types into Notepad; the change `fix-typing-into-notepad` is for that. Since then `earlier-words` has one more check, 24 in all.

## By hand

See the sections `fix-earlier-words-by-hotkey`, `support-altgr-and-dead-keys`, `add-typing-languages` and `add-more-typing-languages` of [deferred-by-hand.md](deferred-by-hand.md). Each item there says which set covers it or why it stays by hand.
