# Design

## Context

The sets of `tools/Navpaky.DesktopChecks` run Navpaky's worker inside the tool and type into real windows. Until now they needed only English (US), Russian and Ukrainian. The by-hand items of N5 to N7 need 21 more Layouts, one for each new Language plus United States-International and Russian - Mnemonic.

## Decisions

### D1. Layouts are loaded for the session only

`LoadKeyboardLayout` with `KLF_NOTELLSHELL` puts a Layout into the session's list, which `GetKeyboardLayoutList` shows to every process, Navpaky's Layout list included. `UnloadKeyboardLayout` takes it out again. Neither touches the language list nor `HKCU\Keyboard Layout`, so Windows has no reason to download language features, and signing out ends whatever is left.

Proven on CI (Windows Server, run 53136636018, all 23 Layouts): Navpaky's worker reports each Layout and then its end; a window of another process takes it; it can be unloaded while that window still types in it; the handles, `HKCU\Keyboard Layout` and the `User Profile` key are the same afterwards. The owner's PC has another edition of Windows, so a Language whose Layout Navpaky does not see in two waits of 8 seconds fails with that reason. On CI Windows dropped an unloaded Layout at once, in all 36 tries, but the worker read the list up to 10 seconds late while the machine was busy. So a Layout that is still listed after the first wait is unloaded once more, and if it stays, the run names it and goes on: the rehearsal knows the list the worker reported. The last line of the run stops the worker, so that no read of it can load a Layout again, and then compares the handles Windows has loaded: it fails only for a Layout that is really left.

- **One at a time.** Every further Layout can change a Decision, so a Language has only the PC's own Layouts beside it. "Rare word learned" has Belarusian beside them, as its item asks, and Ukrainian when the PC has none.
- **Killed runs.** Before a Layout is loaded, its id goes into a file in the temp folder, below the handles loaded before the run. A guard process without a window waits for the run to end, however it ends, and unloads what the file names. `dotnet run` ends the guard too when it is killed itself; then the next run, `restore-layouts` or signing out does it. Unloading is safe to repeat.
- **The Layouts that were there stay.** A handle that was loaded before the run is never unloaded.
- At the end a line compares the loaded handles and the language list with those before the run.

All calls are made on the tool's main thread. Rejected: adding each language with `Set-WinUserLanguageList`, as the default set does for one. It changes the user's list, and Windows may download features for it.

### D2. The engine chooses the Words

`Rehearsal` plays keys, Hotkey presses and Undos through the real `Engine` with the Key Maps the worker reported, and keeps the text a screen would show. `WordFinder` goes through a Language Profile from the most frequent word on and takes the first one that the rehearsal corrects at once to the expected Layout. The desktop must then show the text and the Layout of the rehearsal. So accuracy cannot fail a set, no word list is copied, and unit tests run the whole choice for every Language on the Key Map fixtures, without a window or a key.

A Word is used once per run: an Undo makes it a Protected Word, and the same Russian word typed in two Latin Layouts can give the same text.

The texts of the user guide ("ghbdtn yt vbh") are written out, because they are what the guide promises; only their Layout comes from the rehearsal, as "мир" is a word in Russian and in Ukrainian.

### D3. Keys go out as scan codes

`Input.Type` sends the virtual keys of English (US), which is wrong in a French or German Layout. The new sets send `KEYEVENTF_SCANCODE`, so Windows maps each key through the Layout of the window, as for a real keyboard. AltGr is the right Alt alone: Windows adds the left Ctrl itself, and a line about AltGr passes only when the worker saw the key as AltGr. After such a line no Ctrl or Alt may be down (`GetAsyncKeyState`).

### D4. What a line needs to pass

As in `close-1-1-findings`: a line passes only when its subject happened, and a Word is typed again, at most twice, only when the worker counted a key it could not confirm and replaced nothing. The line prints the tries. For a text of several Words typed before the first Hotkey press the count is read before that press.

- Navpaky must have evaluated as many Words as the engine alone did in the rehearsal. Without that a Word that should stay as typed would pass although Navpaky never looked at it.
- Keys sent at once are the exception to both rules: the privacy guard cannot confirm them and drops the Word, which is what it should do. Those moves are judged by the keys that arrived, the text, the Layout and the modifiers. The rehearsal has no privacy guard, so a unit test asks that the engine leaves these Words alone.
- Navpaky starts a replacement only while the key that asked for it is less than 50 ms old. A move whose only result is `TooLate`, where the engine alone replaces something, says how busy the PC was. The line is then played again from an empty box, three tries at most, with new Words where its text is not fixed. The keys, the modifiers and every move before it must be right in that try, and every other result stays a result. In that try the text comparison is printed, as places and kinds and never as characters, and does not decide the retry: the app handled the key itself. The line and the summary count the late tries, so a rise shows. The moves print how long garbage collections paused the process, because the worker shares it with the tool, which makes an engine for every Word it tries.
- A skipped line appears in the summary.
- When a text differs, the line names the place of the first wrong character and its kind (a space, the next expected one, the one before, the expected letter in another form, something else), never the character.
- After a click, an arrow key, 11 seconds or a Layout Switch by the user, the next press is a new request and switches the Layout. The line asks that the press reached Navpaky and the earlier Words stayed.
- "Nothing left" and a text Navpaky can't read must keep the Layout too.
- A key, a click or another window "during a long step" counts only when the step was still running: the worker had reported no result yet, or reported that it was cut.
- Navpaky reads the text in VS Code twice before it retypes there without a check, so the tool corrects invented Words until one is retyped and only then types the line. VS Code's text is read from the saved file.

### D5. Three sets, not two

All items together take about 10 minutes. `typing-languages` alone needs 4, so AltGr and dead keys are a set of their own. To stay short, every Language is checked in the test window only; Hebrew (right to left) and Greek (dead keys) also in Notepad and in a browser's multi-line box. The box is clicked once, and later lines only ask that its window is still in front.

### D6. Existing sets stay as they are

New code lives in new files, with its own test page. `Program.cs` gets branches for the new commands and `NativeMethods.txt` new names; no check of the seven sets changes. Two shared helpers do: `Compare` says more when a text differs, and the separate VS Code of `text-replacement` and `earlier-words` is started in one place, with all its folders in the test folder. A separate profile alone was not enough: the storage that all profiles share holds sign-ins, and a VS Code that cannot decrypt them removes them. A line in both sets compares the last write time of that storage before and after, so a later VS Code version cannot do this unnoticed.

## Risks / Trade-offs

- [The guard and the record are new ways to leave something behind] → both are tested on CI, the record holds Layout ids only, and the guard ends with the run.
- [The rehearsal uses the same engine as the worker, so a wrong Decision looks right] → accuracy is measured by `tools/Navpaky.Accuracy`; these sets check the way from the keys to the screen.
- [Words from the profiles are real words] → they never leave the process; lines print codes, counts and where a text differs.
