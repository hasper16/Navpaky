# By-hand checks: add-macos-typing-prototype

They cover what GitHub's runners cannot show: a real keyboard, other applications, and the permissions of a user's Mac. Part A needs no permission. Part B needs one, and a user who may grant it.

**Build:** an app archive of the workflow "macOS", from the run of the commit to check:

- Part A: `navpaky-prototype-arm64`.
- Part B: `navpaky-prototype-arm64` on an Apple processor, `navpaky-prototype-x86_64` on an Intel one.

Do all steps of a part with one build. macOS knows an app signed ad hoc by its exact build and forgets a permission with the next one.

**Write down** for each step: pass, fail or **not done**, and why. Not done is a valid result, for example when a company's policy blocks the step. Write no typed text, no passwords and no window titles. Use only the invented words of the steps.

**Commit:** **Mac and macOS version:** **Keyboard (ANSI or ISO):**

## Part A: without a permission

**On a company Mac, ask its administrator before the first start.** Without a clear yes every step is not done. Change no managed setting, and do not remove the quarantine mark. If macOS refuses a step, write it down and stop there.

Do not press **Start** in this part: it makes macOS ask for the permissions.

| | Do | Expected | Result |
|---|---|---|---|
| A1 | Unpack the archive in Downloads and open the app. If macOS blocks it, look in System Settings, Privacy & Security, for "Open Anyway". | The window opens, or you note what macOS said and whether "Open Anyway" was there. Both are results. | |
| A2 | Read the section Permissions. Open System Settings, Privacy & Security, and look for the name the app shows. | "Hold and retype keys" and "See Password Fields…" are not done. System Settings has a page with exactly the name shown. On macOS 27.3 it is "System & App Protection Override". | |
| A3 | Compare the section Layouts with the Layouts in the menu bar. | The same Layouts; the active one is marked. | |
| A4 | Press Switch beside another Layout, then switch back in the menu bar. | The menu bar follows the app, and the app follows the menu bar within a second. | |
| A5 | With the app open, type `ghbdtn` and Space in TextEdit with the US Layout. | The text stays as typed, without delay. | |
| A6 | Quit the app and delete it. | It is gone from System Settings too, or you note what is left. | |

## Part B: with the permission

Keep a mouse at hand: if the keyboard stops, quit the app with the mouse. US and Russian must be enabled. "Correct" below means: type `ghbdtn` and Space with the US Layout; the text becomes `привет ` and the Layout becomes Russian. Select the US Layout again before each step.

| | Do | Expected | Result |
|---|---|---|---|
| B1 | Press Start and refuse what macOS asks. | The app says that typing is not done and names the setting. Typing elsewhere is untouched. | |
| B2 | Press Start again and allow it. Note each thing macOS says or wants confirmed, and how often. | One permission is enough for both rows. If macOS lists two, note both names. | |
| B3 | Press Start and correct in the field "Try it here". | Corrected; the results show a time. Note it. | |
| B4 | **Take the permission away** in System Settings while typing is on, then type in TextEdit. | The app says that the permission was taken away. The keyboard works at once. | |
| B5 | Allow it again and press Start. In Terminal run `pkill -KILL NavpakyPrototype` while you type in TextEdit. | Typing goes on; at most the keys of half a second are lost. | |
| B6 | Start the app again. Run `pkill -o -STOP NavpakyPrototype` (`-o` leaves its guard process running), then type in TextEdit for ten seconds. | Keys arrive again within five seconds, and the app has ended. | |
| B7 | Correct in Safari, Chrome, an Electron app such as VS Code, Terminal (do not press Enter) and Microsoft Word. | Corrected in each. Note each application that shows something else. | |
| B8 | Correct, and type on at full speed without waiting, ten times. | No letter is lost, doubled or moved. | |
| B9 | Hold a letter down, then Backspace; use Command and Option shortcuts and a dead key. | As without the app. | |
| B10 | Type `ghbdtn` and Space in the password field of a web page, and in the one of a system dialog; cancel both. | Nothing is corrected and the Layout stays. | |
| B11 | Turn on "Secure Keyboard Entry" in Terminal and type there, then correct in TextEdit. Turn it off again. | Nothing is corrected while it is on. Afterwards it works again. | |
| B12 | On an ISO keyboard type the key beside the left Shift and the one below Esc, with Russian active. | Each gives its own character. | |
| B13 | Correct with a Layout of your own, if you have one that does not come from Apple. | Corrected. | |
| B14 | Let the Mac sleep and wake, then correct. Switch to another user and back, then correct. | Corrected both times. | |
| B15 | On macOS 27.3 watch the menu bar while the app waits and while it corrects. | Note when the indicator for the override is shown. | |
| B16 | Write as usual for ten minutes. | No delay that you feel. | |
| B17 | After each application of B7 read "Time to learn the focus" in the app, then press Stop and Start the app again for the next one. | Write down the median, 99% and slowest time per application. Above 100 ms its Words are not corrected. | |
| B18 | Hide the app window (Command-H) for ten minutes and leave the Mac awake, then correct a Word in TextEdit. | Corrected, and the app is still running. | |

Afterwards take the permission away and delete the app.
