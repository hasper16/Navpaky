# Design

## Context

- `Engine.OnManualCorrection` first undoes the last Correction while the Undo Window is open, then converts the selection, the current Word or `_recent` (the Word before one Space or Tab), else switches to the next Layout.
- `ReplaceText(Expected, Replacement)` replaces the text just before the caret. `TextReplacer` checks it through UI Automation's TextPattern where it can, then selects and types over it or sends Backspaces and types (`SendInput`), all on the worker thread while the hook holds later keys. A text with spaces goes out in parts with 50 ms between them.
- Where a control gives no text, or after two strikes in an app, `TextReplacer` retypes without a check.
- `_lastWord` (the quick panel's Word) deliberately survives a click. It can't serve here and isn't touched.

## Goals / Non-Goals

**Goals:** the specs' behavior; the default mode keeps today's behavior and remembers nothing new; never change text Navpaky isn't sure of.

**Non-Goals:** typing languages (N5), AltGr (N6), typos (N8); several Undos in a row; going back over a line break; moving the caret.

## Decisions

### D1. One on/off setting under a new name

`Settings.RepeatedHotkeyFixesPreviousWord`, `false` by default, saved as `repeatedHotkeyFixesPreviousWord`. Version 1.0.0 skips a property it doesn't know and discards the file only over an unknown value of a property it does know. A bool can't get such a value in a later version either, so no converter like the one for `interfaceLanguage` is needed. The two radio buttons are two views of it.

### D2. The engine keeps the text before the caret as Words

A new internal class `EarlierWords` holds up to **10 Words, the last one included**, each with its Keystrokes, the Layout it was typed in, its text on screen now, the spaces after it, and whether it is settled. Invariant: joined, they are exactly the text before the current Word. Anything that might break that clears them all:

| Event | Result |
|---|---|
| Space after a Word | the Word is added with its Space |
| a second Space | added to the spaces after the Word; a third clears, since every space costs 50 ms when retyped |
| Enter, Tab | clear: a line start or a Tab is never crossed. A Word followed by Tab can still be corrected itself, as today |
| arrows, Home, End, Delete, Escape, a shortcut, keys Navpaky doesn't know (text expanders send them) | clear |
| Backspace inside a Word | that Word gets shorter; Backspace beyond it clears |
| click, focus change or loss, lost input, unconfirmed key, Password Field, elevated window | clear |
| more than 2 s between two Keystrokes | clear |
| the user switches Layout | clear, as for the Deferred Words |
| a Word that can't be read in one Layout | clear |
| a replacement that wasn't applied | clear: it may have stopped half-way |

They are also dropped **10 s** after the last key or the last press that corrected a Word (design decision): long enough to look up from the keyboard and press several times, short enough that a Hotkey pressed later means something new. The worker's poll sends `TimePassed` when the time is up, as for `_lastWord`. Waiting before the first press is no typing gap, since the existing spec corrects the last Word after 5 s.

They are filled only while the setting is on, and turning it off clears them, so the default mode keeps no more typed text than before.

Alternative: extend `_recent` or `_lastWord`. Rejected: `_recent` decides what the first press does, which must not change, and `_lastWord` outlives a click.

### D3. Going back reuses the Manual Correction

A step is a `CorrectionRecord` for one Word whose text after it (`TextAfter`, until now the Trigger Key's character) is everything up to the caret: `ReplaceText(word + after, rendering + after)`. Undo, `UndoPerformed`, statistics and learning work on `Typed` and `Rendering`, so each step counts as one Manual Correction of one Word with no code of its own.

The next Word is the nearest one before the caret that isn't settled, isn't protected, and has a Rendering different from its text. A Word is settled once a Correction or an Undo touched it.

- **Corrected automatically**: passed over, because converting it would break a right Word.
- **Protected Word**: passed over. The user said it is right as typed, and a press aimed at the Words around it must not damage it. Pressed right after typing it, the Hotkey still corrects it, as specified.
- **Undone**: passed over, so the user can undo a Word that was right and go on with the ones before it.
- **Right already but never touched** (such as "hello" between two wrong Words): converted, as the owner's rule says one Word per press; Ctrl+Z puts it back and the next press goes on.
- **Nothing left**: nothing happens, also no Layout Switch, so one press too many does no harm. Such a press doesn't extend the 10 s, after which the Hotkey switches Layout again.

Pressing after an Auto Correction or a converted selection undoes it in both modes: a selection has no known Word before it.

If the control reports a selection during the chain, the press is a new request for that selection. If the selection can't be read in time, nothing happens.

### D4. The Layout stays the one of the text at the caret

The first press switches to the target Layout, as today. The steps back keep it, even when an earlier Word turns out to belong to another Layout, because the user goes on typing after the last Word. The engine still returns `SwitchLayout` with that Layout, so the sound and the cursor indicator answer each step; it is remembered in the chain, since `CurrentLayout` follows a switch only later. Undoing a step keeps the Layout too; undoing the first press restores the Layout from before it.

### D5. Ctrl+Z undoes the latest step

One step, within the 5-second Undo Window; the steps before it stay, and a second Ctrl+Z goes to the application, as today after any Undo. The record of a step holds the text after its Word, so it is dropped together with the earlier Words: after the user switches Layout, a step can't be undone by Navpaky any more. A press that changed nothing counts as another key, so Ctrl+Z then goes to the application. Undoing several steps would need the hook to hold Ctrl+Z after an Undo, for little gain.

An Undo protects the Word and a step learns an unknown Rendering, as for any Manual Correction.

### D6. No check, no change

`ReplaceText` gets `MustMatch`, set for a step back and for its Undo. With it, `TextReplacer` always reads the text, whatever the setting "Verified replacement" and the app's strikes say, and changes something only when the text before the caret ends with what it expects. A control that gives no text, or a wider stretch than asked (cut to its beginning, so its end need not be at the caret), yields the new result `Unread` and nothing changes. A mismatch is cancelled and recorded as today, but is no strike: a longer text differs more easily (the app may have changed any Word in it), and two strikes would turn the check off for every later Correction in that app.

Consequence: going back works only in apps that expose their text through UI Automation. Alternative: retype without a check, as for a single Word. Rejected: an app that autocorrected or completed something in between would get wrong text, and the owner asked to do nothing then.

The worker clears the text it read and expected (`ForgetTexts`) once a mismatch is described, so no copy outlives the replacement. If a click or focus change stops the Undo of a step half-way, its Ctrl+Z is not passed on: it could undo something in another window. For every other Undo that stays as today.

`TextPattern` calls and `SendInput` stay on the worker thread, within the existing 50 ms budget and 100 ms landing limit.

### D7. The setting's place

A label, two pill radio buttons and a hint under the Hotkey choices, in Settings only; the welcome window, which shows the same page without its card, leaves them out. Each button's help text is the label, so a screen reader says what the choice is about. The buttons share a panel, not a `GroupName`: WPF treats same-named buttons of all windows that aren't open as one group, so opening First steps could change the choice through a closed Settings window.

## Risks / Trade-offs

- [The text after the Word is typed again: with 9 Words after it, that takes about half a second] → keys typed meanwhile wait and follow in order. A click or a focus move in that time stops the typing half-way, as for a long selection today, and part of that text is then missing; the app's own undo brings it back. The limit of 10 Words bounds it.
- [Retyped text takes the formatting at the start of the replaced stretch, and an editor that closes brackets by itself may add one] → same as for a single Word today; by-hand checks cover Word and a browser.
- [A right Word on the way is converted and its Rendering learned] → Ctrl+Z restores the text, protects the Word and forgets the learned Rendering.
- [Win+Space as the Hotkey: within 10 s after a Manual Correction it goes back instead of switching Layout] → only for users who chose it; after a key is typed it switches again.

## Migration Plan

None: the setting is absent in existing files and off. Version 1.0.0 skips it and drops it when it next saves its settings.

## Open Questions

None.
