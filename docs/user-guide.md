# Navpaky user guide

## Installing

Run `NavpakySetup.exe` from the latest release. It installs Navpaky for your account only and asks for no administrator rights.

Navpaky is not code-signed yet, so Windows SmartScreen may say "Windows protected your PC" when you start the installer or the portable Navpaky. Choose **More info**, then **Run anyway**. To check the download first, run `Get-FileHash .\NavpakySetup.exe` in PowerShell (with the name of the file you downloaded) and compare the hash with the one listed in the release notes. Updates inside Navpaky need no such step: Navpaky applies only updates signed with its own release key.

The wizard asks everything before it copies anything:

1. **Language:** Same as Windows, English, Українська, Čeština, Deutsch, Español, Français, Italiano, Polski, Português, Türkçe, Ελληνικά, Български or Қазақ тілі. The wizard switches at once, and Navpaky uses the same language.
2. **Licence:** accept it to continue.
3. **Welcome back** appears only when an earlier install left Navpaky's data on this computer:
   - **Use previous settings** keeps the Hotkey, learned words, the app list and statistics. Navpaky then starts without the Welcome.
   - **Start fresh** deletes all kept data after a confirmation, as on a first install. The data is deleted only once the install has succeeded. If it fails, the wizard puts the data back. If it can't, it tells you what to do next.
4. **Install folder:** `%LOCALAPPDATA%\Programs\Navpaky` by default. Navpaky always installs into a folder named `Navpaky` inside the one you pick, and refuses a folder that holds other files, needs administrator rights, lacks space, or is Navpaky's data folder. If Navpaky is already installed, the wizard reuses its folder.
5. **Options:** start Navpaky when you sign in to Windows (on by default) and a desktop shortcut (off by default; Navpaky is always in the Start menu and the tray).
6. **Installing** and **Done:** Finish starts Navpaky when "Start Navpaky now" is checked. If the install fails, Retry, when the wizard offers it, tries again, and the log path shows where the details are.

Your choices take effect even if you don't start Navpaky right away. Installed from the Microsoft Store instead, Navpaky asks the language and sign-in questions in its Welcome.

## First start: the Welcome window

The first time Navpaky starts for you, it opens the Welcome window. It opens again after an install that chose **Start fresh**, but not after one that chose **Use previous settings**. Move between its three steps with **Back** and **Next**; the last step has **Done**:

1. **What Navpaky does:** an example of a corrected word and how to undo a Correction.
2. **Try it:** a field where you type a word in the wrong layout and press Space to see Navpaky correct it; this works while Auto Correction is on. What you type there is sent nowhere. If Windows has only one keyboard layout, this step says Navpaky needs at least two layouts in different languages and offers **Open language settings**.
3. **Your choices:** the Hotkey (the same options as in Settings) and how to keep the tray icon in sight.

Installed from the Microsoft Store, Navpaky also asks the interface language on step 1 and whether to start when you sign in to Windows on step 3.

Closing the window at any step counts as finishing it, so it does not open again on its own. To see it again, choose **First steps** in the tray menu or the quick panel: it opens at step 1 with your current settings.

## Languages and keyboard layouts

Navpaky knows 22 languages: English, Russian, Ukrainian, Belarusian, Bulgarian, Kazakh, Georgian, Armenian, Hebrew, Greek, Polish, Czech, Slovak, German, Spanish, French, Italian, Portuguese, Turkish, Hungarian, Romanian and Lithuanian. It works with the keyboard layouts you have installed in Windows, so there is no list of languages to tick in Navpaky: a language counts while at least one of its layouts is installed. Add or remove layouts in Windows language settings; Navpaky notices without a restart. Layouts of other languages, such as Swedish, are left out of automatic correction: Navpaky never corrects a word from or to them on its own. The Hotkey still converts to or from them when you ask.

- Navpaky needs at least two layouts in different languages, such as English (US) and Ukrainian.
- With three or more, such as English, Russian and Ukrainian, the Hotkey always moves the word to another layout, the one it reads best in: "ghbdsn" typed in English (US) becomes "привіт" in Ukrainian.
- Some of these languages share most of their letters, such as Russian, Ukrainian, Belarusian, Bulgarian and Kazakh. When the text you typed is itself a word in the current layout's language, Navpaky leaves it alone, so between such languages it corrects fewer words by itself. With three or more of them installed, a rare word also waits for the next word. The Hotkey corrects the rest.
- The same holds between languages written in Latin letters, such as English, German and Polish: Navpaky corrects a word there only when the text you typed is no word and the other layout gives a common one. Two layouts that put every letter on the same key, such as English (US) and Polish (Programmers), have nothing to correct.
- English words count as right in every layout with Latin letters, even when no English layout is installed. So you can type English in a German or Polish layout.
- Words typed without their accents, such as Czech without the háčky, stay as you typed them.
- In the Armenian layouts and some others, letters sit on the number row. A number you type in another layout stays a number: Navpaky waits for the next word before it takes digits for letters.
- Letters typed with AltGr or with an accent key (a dead key: press ´, then a, for á) count like any others, in automatic corrections, with the Hotkey and in a selected text. An accent key pressed last still waits for the next letter, so Navpaky changes nothing until the next key: press Space once for the accent and once more to end the word. A word that ends with such an accent is not corrected automatically; press the Hotkey after the first Space. In a layout with letters on AltGr, your own Ctrl+Alt Hotkey leaves AltGr with such a letter key alone; press left Ctrl and left Alt instead.
- A letter you press with AltGr in a layout that has nothing there types nothing, so Navpaky never sees it. Example: you mean the Polish word "mąka", but the Russian layout is current; AltGr+A leaves no letter there. Such a word cannot be corrected, by the Hotkey either: type it again. A short word before it, such as "na", then stays as it was too, because Navpaky waits for the next word to be sure of it. This concerns mostly Polish (Programmers), Czech (Programmers) and Romanian (Programmers). Of the other words, Navpaky corrects about 94 of 100 between Polish (Programmers) and Ukrainian, 93 between Czech (Programmers) and Russian, and 94 to 95 between Romanian (Programmers) and Russian; between other layouts with different alphabets, such as the standard Czech one and Russian, it is 95 or more.
- When there is nothing to correct, the Hotkey switches to the next installed layout, as Windows does. With Win+Space as the Hotkey, Navpaky's switch replaces the one Windows would make.

The language of Navpaky's own windows is a separate choice: Settings → General → **Interface language**, with **Same as Windows** and 13 languages under their own names: English, Українська, Čeština, Deutsch, Español, Français, Italiano, Polski, Português, Türkçe, Ελληνικά, Български and Қазақ тілі. A choice applies at once. Same as Windows means the Windows display language when it is one of the 13, Ukrainian when Windows is in Russian, and English otherwise.

## Several words in the wrong layout

To correct several words in a row with the Hotkey, first choose Settings → Hotkey → "When I press the Hotkey again" → **Fix the previous word**. It works for words you type from then on. The first press corrects the last word, as before; press again right away and Navpaky corrects the word before it, then the one before that.

- Example: you type "ghbdtn yt vbh" in English (US). Three presses turn it into "ghbdtn yt мир", "ghbdtn не мир" and "привет не мир".
- The words after the corrected one, the spaces and the layout you go on typing in stay as they are.
- Navpaky passes over words it already corrected, words you undid and Protected Words. A right word in between is converted like any other: press Ctrl+Z to put it back, and the next press goes on with the word before it.
- Ctrl+Z undoes the latest step, not all of them. Right after an automatic correction, the Hotkey still undoes it.
- Navpaky goes back over at most 10 words of the same line, without a Tab or more than two spaces in a row between them. A click, another window, moving the cursor, a pause of more than 2 seconds while typing, switching the layout yourself, or 10 seconds without a key or a correction ends it. When nothing is left to correct, the press does nothing.
- It works only in apps that let Navpaky read their text. If the text before the cursor is not what you typed, for example because the app changed a word, Navpaky changes nothing.

The default, **Undo the correction**, puts the word back on the second press.

## The tray icon

Navpaky lives in the notification area as a small key showing the language you type in now, such as "EN" or "RU". Windows 11 may hide it under the arrow; to keep it in sight, turn it on under Settings → Personalization → Taskbar → Other system tray icons.

- The key looks different when Navpaky is not correcting: an amber edge while paused, a faded label while Auto Correction is off, and a red edge with a dot when Navpaky paused itself after losing the keyboard. Point at the icon to read the state, including how many minutes of a pause remain or, for a pause with more than 3 hours left, the date and time it ends.
- Click the icon with the left button for the quick panel, described below. Click it with the right button for the menu: turn Auto Correction on or off, pause it for 15 minutes, 30 minutes, 1 hour, 3 hours, 1 day or until Navpaky restarts (or resume), turn Navpaky off or back on in the app you were just typing in, open Settings, Statistics or About, and quit.
- After Navpaky switches the layout, a small key with the new language appears for a moment next to the text cursor, or next to the mouse pointer in apps that draw their own cursor. You can turn it off in Settings → General, and turn on a short sound after each correction there too.

## The quick panel

A left click on the tray icon opens the quick panel; Esc or a click elsewhere closes it. Besides the switches you also find in Settings, it offers:

- **Layout**: with two or more layouts installed, a button for each. Click one, and the app you were typing in switches straight to it. The large key at the top still goes to the next layout.
- **Last word**: "Never correct the last word I typed" makes that word a Protected Word (see below). Navpaky then names the word, and "Take back" undoes it. The button is off when there is no recent word: nothing typed in the last 2 minutes, a password field in between, or a word that is protected already. The word is not shown before you ask.
- **Pause**: 15 or 30 minutes, 1, 3 or 24 hours, or until Navpaky restarts. A 24-hour pause ends at the time shown at the top of the panel, also when you restart Navpaky or the PC meanwhile. "Resume" ends any pause early.
- **Statistics**: today's corrections, then those of the last 7 days and the time they saved. The time is an estimate, not a measurement: 5 seconds for each correction you did not undo. A click opens the Statistics window.

On a low screen the panel scrolls.

## Settings

Settings opens from the tray menu; choosing it again brings the open window forward. Every change applies at once, with no Save button.

- **General**: the interface language, start Navpaky when you sign in to Windows (Task Manager → Startup apps can turn this off too, and Settings shows it), the cursor badge, and the correction sound with a choice of twelve sounds you can play first.
- **Correction**: automatic correction, Sensitivity (Balanced, Cautious, Aggressive), the keys that end a word and trigger a correction (Space, Enter, Tab), fixing typos (three switches, described below), leaving a word alone after you switch the layout yourself, and checking the text before replacing it.
- **Hotkey**: Shift ×2, Ctrl ×2, Alt ×2 (a double tap), Ctrl+Space, Win+Space, or your own combination ("Custom…"). Screen readers read the options as "Double Shift", "Double Ctrl" and so on. When a combination is already Windows' layout shortcut or used by another app, Navpaky says so and keeps the old Hotkey until you choose "Use it anyway" or pick another. "When I press the Hotkey again" chooses between undoing the correction and fixing the previous word, described below.
- **Apps and words**: apps where Navpaky stays off (pick a running app or choose a program), and the Protected and Learned Words described below.
- **Diagnostics and privacy**: reconnecting to the keyboard when Windows stops sending keys, restarting Navpaky when it stops responding twice, keeping statistics, the word-analysis log, and the buttons that show statistics and export diagnostics. Navpaky sends no reports; [What Navpaky sends](privacy.md) has the details.

## Statistics and diagnostics

Navpaky counts, per day and for the last 30 days, the words it analysed, its automatic, manual and typo corrections, your undos (and what share of corrections they are), how each word was judged (corrected, left to wait for the next word, kept, kept as a Protected Word) and how long corrections took. Choose Statistics in the tray menu to see them. The counts never contain words; they are kept in `%LOCALAPPDATA%\Navpaky\stats.json`, and turning statistics off in Settings → Diagnostics and privacy deletes them.

Navpaky also keeps a log of the last 500 moments when it lost or regained the keyboard or stopped itself to stay safe (`incidents.jsonl`): times and codes only, never text or window titles.

For troubleshooting you can turn on the **word-analysis log**. It is off by default because it records the words you type, how they read in your other layouts, what Navpaky decided and what it made of a typo. It stays on this PC in `%LOCALAPPDATA%\Navpaky\analysis`, only your Windows account can open it, each day older than 7 days is deleted, and turning the log off deletes it at once. Navpaky never sends it anywhere.

**Export diagnostics…** shows the exact text Navpaky would export: its version, Windows version, layouts, settings, statistics and incidents, with your profile folder, user name and computer name replaced by placeholders. It contains no typed words, Protected Words, Learned Words or window titles unless you tick "Include word-analysis log". Save it to a file (the Desktop is suggested) or copy it; this button is the only time Navpaky writes to the clipboard.

## Fixing typos

Navpaky can also fix some typos in words typed in the right layout. It is off until you turn on one or more of three switches in Settings → Correction:

- **Fix swapped letters**: "wrold" becomes "world". It works in every language Navpaky knows except Hebrew and Georgian.
- **Fix a letter from a neighbouring key (experimental)**: "wprld" becomes "world". Ukrainian and English only, and not in the last two letters of a word.
- **Fix "е" and "и" mixed up in Ukrainian (experimental)**: "виликий" becomes "великий". Not in the last two letters of a word, so wrong endings stay.

Navpaky would rather leave a typo than spoil a right word, so it fixes only some of them:

- It decides when you press Space or Tab, if that key is chosen in "Correct when I press", and never on Enter.
- It works only while automatic correction does: not when that is off or paused, not in an app where Navpaky stays off, and not in a word you start right after switching the layout yourself.
- The word needs at least 4 letters, all of them small. A word with a capital letter, a digit or a sign such as @ or _ inside is left alone.
- The word before it on the same line must be a common one, such as "the" in "the wrold". A word at the start of a line, or right after a correction, a click or a move of the cursor, stays as typed.
- A word Navpaky knows in any of your layouts' languages or in English is never changed, and neither is a Protected or Learned Word. Its lists come from real text, so they hold a few common misspellings too, such as "becuase"; those stay.
- When more than one word could be meant, Navpaky changes nothing, unless one of them is far more common.

A typo of another kind can turn into another word: with a letter missing or one too many, the nearest match may not be the word you meant. Press Ctrl+Z, or the Hotkey right after the correction, and your text comes back; from then on Navpaky leaves that word alone, because it is now a Protected Word. The layout stays the same all the while, and Navpaky plays no sound for a typo.

Navpaky uses only the word lists it came with. It doesn't record your typos: to see whether the word before was a common one it remembers a yes or a no, not the word.

## Teaching Navpaky

No word list covers every name, brand, slang word or abbreviation you type. Navpaky learns from you in two ways and keeps what it learns in `%APPDATA%\Navpaky\words.json`, so it is still there after a restart.

### Protected Words: words Navpaky leaves alone

A Protected Word is never corrected automatically. If Navpaky corrects a word you meant to type as it was, undo the Correction (Ctrl+Z or the Hotkey right after it): Navpaky restores your text and from then on leaves that word alone.

- Example: you type "ntcn" and Space in English (US) and Navpaky turns it into "тест". You press Ctrl+Z. The next "ntcn" you type stays "ntcn".
- Words shorter than 3 letters are not protected this way, so one Undo of "yt" does not stop Navpaky from correcting "yt" later.
- When several Words were corrected together, each of them with 3 letters or more becomes protected, and a group of Words that contains a Protected Word is not corrected.
- Protection is matched without regard to case or to punctuation around the word.
- The Hotkey still corrects a Protected Word: when you ask explicitly, Navpaky does what you ask. Only when pressing the Hotkey again fixes previous words are Protected Words passed over.

### Learned Words: words Navpaky accepts

When you correct a word with the Hotkey and the result is not a word Navpaky knows in that Language, Navpaky learns it. It also learns a rare word that it knows but would only correct after waiting for the next word (this happens with three or more similar languages). From then on it treats the word as a common word of that Language and corrects it automatically like any other.

- Example: you type "rhby;" in English (US); Navpaky does not know "кринж", so it leaves the word. You press the Hotkey and it becomes "кринж". The next time you type "rhby;" and Space, Navpaky corrects it to "кринж" on its own.
- If Navpaky learned a word by mistake, undo a Correction that typed it: the word is forgotten.
- Converting selected text with the Hotkey teaches Navpaky nothing, since a selection can be a whole sentence.

### Managing the lists

Settings → Apps and words shows both lists, where you can add and remove words; a change takes effect for the next word you type. Each list shows its first 100 words in alphabetical order; type a part of a word into the search box to find any other. Each list holds up to 10,000 words. When a list is full, Navpaky drops the word it learned on its own that was used least recently; words you added yourself are never dropped, and adding one more to a list full of your own words is refused.

**Export…** saves both lists to a file you choose. The file is plain text: anyone who opens it can read your words, so keep it where you would keep other private files. Navpaky never writes such a file on its own and never sends it.

**Import…** adds the words of such a file to your lists, for example on another PC. It removes and replaces nothing. Navpaky reads only a complete word-list file of its own, up to 16 MB and 20,000 words, and skips entries that are not a single word. Afterwards it says how many words were added, were already there, were not valid or found no room; an import never pushes out a word you have. When the file is damaged, cut off or something else, nothing is imported.
