# Navpaky

Navpaky (Ukrainian «навпаки», "vice versa") watches what the user types and, when a word was typed in the wrong keyboard layout, retypes it in the right one and switches the layout.

## Typing

**Layout**:
A keyboard layout installed for the user, on Windows, macOS or Linux, mapping physical keys to characters (e.g. "English (US)", "Russian").
_Avoid_: input source, keyboard, input language

**Keystroke**:
One physical key press recorded by key position, independent of the layout that was active.
_Avoid_: key code, key event

**Word**:
The keystrokes typed since the last word boundary, still known to Navpaky and still on screen.
_Avoid_: token, buffer

**Rendering**:
The text a Word produces when its keystrokes are read in a given Layout ("ghbdtn" in English (US) is "привет" in Russian).
_Avoid_: translation, conversion

**Trigger Key**:
A key that ends a Word and makes Navpaky evaluate it automatically: Space, Enter or Tab, as configured. Space, Enter and Tab end a Word even when they are not Trigger Keys, but then Navpaky does not evaluate it. A Space that only completes a dead key waiting for the next character does not end the Word.
_Avoid_: delimiter, terminator

**Password Field**:
A focused text control that hides what is typed; Navpaky never reads or changes text there.
_Avoid_: secure input

## Languages

**Language**:
A natural language Navpaky can recognise (English, Russian, Ukrainian, Belarusian, Bulgarian, Kazakh, Georgian, Armenian, Hebrew, Greek, Polish, Czech, Slovak, German, Spanish, French, Italian, Portuguese, Turkish, Hungarian, Romanian, Lithuanian).
_Avoid_: locale, culture

**Language Profile**:
The recognition data for one Language: common words, valid one- and two-letter words, letter-pair and letter-triple frequencies, and the Layouts that type it.
_Avoid_: dictionary file, model

**Score**:
How plausible a Rendering is as text in a Language.
_Avoid_: confidence, probability

**Ambiguous Word**:
A Word whose Renderings are valid words in more than one Language, so Navpaky waits for the next Word to show which Layout the user is typing in.
_Avoid_: conflict word

**Sensitivity**:
How much evidence Navpaky needs before correcting: Cautious, Balanced (default) or Aggressive.
_Avoid_: aggressiveness, mode

## Corrections

**Correction**:
Replacing a Word on screen with its Rendering in another Layout and switching to that Layout.
_Avoid_: switch, fix, conversion

**Layout Switch**:
Changing the active Layout without changing any text.
_Avoid_: switch (alone), toggle

**Auto Correction**:
A Correction Navpaky makes on its own when a Trigger Key ends a wrong-layout Word.
_Avoid_: auto-switch

**Manual Correction**:
A Correction the user asks for with the Hotkey, applied to the last Word or, when the Hotkey is pressed again and the user chose so, to an Earlier Word.
_Avoid_: manual switch, forced switch

**Typo Correction**:
Replacing a mistyped Word with the word it was most likely meant to be, in the same Layout and without a Layout Switch, when Space or Tab ends it. Three kinds, each with its own switch: swapped letters, a neighbouring key, and the Ukrainian "е" and "и".
_Avoid_: autocorrect, spell check

**Hotkey**:
The user-chosen gesture that asks for a Manual Correction, such as a double tap of Shift.
_Avoid_: shortcut, combo

**Decision**:
The outcome of evaluating a Word: correct it, keep it, or defer it.
_Avoid_: verdict, result

**Deferred Word**:
A Word whose Decision waits until the next Word shows which Layout the user is typing in.
_Avoid_: pending word

**Undo**:
The user reverting the last Correction or Typo Correction with Ctrl+Z or the Hotkey within the Undo Window, which restores the typed text and the previous Layout.
_Avoid_: revert, rollback

**Undo Window**:
The time after a Correction during which Ctrl+Z is treated as an Undo (5 seconds, as in the original).

## User control

**Last Word**:
The Word that ended most recently, as it was typed. Navpaky remembers it for up to 2 minutes so the user can make it a Protected Word.
_Avoid_: current Word (still being typed), previous word

**Earlier Word**:
A Word on the current line whose text on screen Navpaky still knows, so that a repeated Hotkey can correct it. Kept in memory only, at most 10 Words and 10 seconds, and only when the user chose "Fix the previous word".
_Avoid_: previous Word (except in user-facing texts), history

**Protected Word**:
A word Navpaky never auto-corrects, added by the user or learned after repeated Undos of the same Correction.
_Avoid_: no-switch word, ignored word, exception

**Learned Word**:
A word Navpaky accepts as valid in a Language although its Language Profile lacks it or has it only as a rare word.
_Avoid_: custom word, user dictionary

**Excluded App**:
An application in which Auto Correction is off.
_Avoid_: blacklisted app, ignored app

**Pause**:
Auto Correction turned off everywhere until a set time.
_Avoid_: snooze, disable

## Distribution

**Store Copy**:
The Navpaky installed from the Microsoft Store as an MSIX package for one Windows user.
_Avoid_: packaged app, MSIX copy

**Installer Copy**:
The Navpaky that NavpakySetup installs, for one user or for all users of the PC. User-facing texts call it "the installer copy" («копія з інсталятора»); code and specs about the release channel may still say GitHub copy.
_Avoid_: GitHub copy (in user-facing texts)

## Linux

**Helper**:
The privileged part of Navpaky for Linux: it holds the keyboards, keeps the Word and types Corrections. It passes no Keystrokes to the Session Part.
_Avoid_: daemon, service, root process

**Session Part**:
The part of Navpaky for Linux that runs in the user's desktop session without privileges: it switches the Layout and tells the Helper whether the focused control is a Password Field.
_Avoid_: agent, client

## Health

**Incident**:
A recorded moment when Navpaky lost or recovered its view of the keyboard, or stopped itself to stay safe.
_Avoid_: error, crash

**Usage Digest**:
A daily set of counters (Words analysed, Corrections, Undos) the user may agree to send; it never contains typed text.
_Avoid_: analytics, report
