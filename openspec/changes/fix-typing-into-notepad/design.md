# Design

## Context

`TextReplacer.SendInParts` types every replacement: `Replace` (Corrections, runs of Deferred Words, Undo, earlier Words) and `TypeOver` (converted selections). `InputBuilder.ReplacementParts` splits the text after each space. Each part is one `SendInput` call with Unicode key events, and 50 ms pass before the next part. All of this runs on the worker thread while the hook holds later keys.

### What D4 of add-manual-correction says, and what is wrong with it

D4 introduced the parts because Notepad "garbled or dropped what follows a space when it arrives in the same burst", while "key by key it took everything". The second observation still holds. The conclusion, that a pause after each space is enough, does not:

- The middle part of three went missing although it had 50 ms before it and 50 ms after it.
- The text of the Greek Undo has one space, at its end. That is a single part, so no pause applies, and the damaged letter stands *before* the space.

So the fault is in the burst, not in the space. A Greek Undo that ends in a Tab, without any space, was damaged in the same way. This design replaces that bullet of D4. Its remark that keys may pass the 150 ms valve meanwhile was settled earlier by `add-final-acceptance`: the pause reports progress, and the keys wait.

What happens inside Notepad is not known. The evidence:

| First test, 2027-01-02, at 0e1c9f4 | Damaged rounds |
|---|---|
| Three Words, double tap of Shift, text read 800 ms after each move | 3 of 11 |
| Three Words, Ctrl+Alt+K | 0 of 40 (once in a run of 2027-01-01) |
| Hebrew, then Greek, Ctrl+Z after an Auto Correction | 6 of 11 |
| The Greek case, one letter at a time | 0 of 12 |

The second test ran the product at 9d628b7, which typed only a text with a space one letter at a time. Every round had a new Notepad and read the text once, 600 ms after the typing ended.

| Second test, 2027-01-02, at 9d628b7 | Damaged, typed as before | Damaged, as typed at 9d628b7 |
|---|---|---|
| Ten Words, going back one by one, double tap of Shift | 3 of 3 | 0 of 5 |
| Hebrew, then Greek, Space, with Ctrl+Z | 2 of 7 | 0 of 6 |
| Ten Words selected, double tap of Shift (not reproduced) | 0 of 6 | 0 of 7 |
| Hebrew, then Greek, Enter (no Undo after Enter) | not run | 0 of 3 |
| Hebrew, then Greek, Tab, with Ctrl+Z | not run | 2 of 3 |

Both Tab failures were the Undo of the Greek Word: its last letter showed as the Tab. That text has no space, so it still went out in one burst. The Enter rounds have no Undo, so they say nothing about a Word without a Space or Tab. The longest typing, all ten Words, took 1.3 s.

The Greek test at 0e1c9f4 also gave the replacer another text reader. That does not weaken it: the product's reader looks at another element only while an autocomplete list holds the focus, so in Notepad both read the same.

## Goals / Non-Goals

- Goal: the text arrives whole in Notepad for every caller of `SendInParts`.
- Goal: other apps get their text as fast as before. Only the Ctrl+Z of a stopped Undo (D1) and the start of the Undo Window (D3) change there, too.
- Non-goal: other apps with the same fault. None is known; one more would be a further window class.
- Non-goal: another way to replace text, such as setting it through UI Automation or the clipboard.

## Decisions

### D1. Every text goes into Notepad one letter at a time

Each letter's press and release go out in a `SendInput` call of their own, followed by a wait.

- It belongs in `SendInParts`, so `Replace`, `TypeOver` and runs of Deferred Words are all covered.
- It applies only while Notepad is in front, and to every text there. At 9d628b7 it was limited to a text with a space, and the Undo with a Tab was still damaged. A Word without a Space or Tab, such as the Undo after the Hotkey, goes out in the same kind of burst, and no repeated rounds had covered it.
- A Word of ten letters takes about 0.16 s, as a Word with its Space already did. No requirement sets a limit that this breaks.
- The wait follows every letter, the last one included. The Layout Switch is a posted message and could overtake keys that are still queued. The held modifiers are pressed again after that last wait.
- The wait is `Thread.Sleep(10)`, which really takes 15.5 to 15.6 ms on the test PC, whatever work came before it. That is the spacing the test had: it asked for 5 ms and got 15.5 ms. `Thread.Sleep(15)` took 21 to 31 ms, since it often waits for a second timer tick. Nothing shorter than 15.5 ms is tested. Asking Windows for a finer timer had no effect in a process without a visible window.
- It waits through the pause function the worker passes in, so the progress note keeps the 150 ms valve shut.
- `betweenParts` is asked before every letter, because a part now lasts 100 ms and more, and a click must stop it. The UI Automation focus query stays once per part: it can take up to 50 ms.
- An Undo that is stopped half-way keeps its Ctrl+Z, whatever it undoes: the key could undo something in the window that came to the front. Until now only the Undo of an earlier Word did so, as a Word in one burst could hardly be stopped. The cost is one more Ctrl+Z for the app's own undo. The Space, Tab or Enter of a stopped Correction still goes on.
- A surrogate pair goes out in one call, as half of it is no character.
- The 50 ms pause after a space stays. The test had it, so leaving it out would be untested.

**Rejected: each part confirmed before the next one goes out.** Navpaky would read the text before the caret after each part and go on once the part is there.

- It does not help inside a part, where the Greek letter was lost.
- It would have to decide what to do when the part is not there: typing it again can double the text if it was only late.
- It needs readable text. Without an answer within the 50 ms budget it would fall back to guessing.

Rejected too: a longer pause between the parts, since the Greek case has one part only.

**Open:** the last desktop run, with every text typed one letter at a time. It repeats the rounds of the second test and also covers the Tab and a Word without a space, each with Ctrl+Z. Its result goes here; anything more comes on top, in this change.

### D2. How Notepad is recognised

`ConsoleWindows.ForegroundTarget` already reads the class of the foreground window (`GetForegroundWindow`, `GetClassName`, worker thread) at the start of every replacement. Notepad's top-level window has the class `Notepad`. A new `TextTarget` value for it costs no further call. It must select and check text as `Editable` does; the two places that compare with `Editable` or `Unsupported` are in `TextReplacer`. To confirm on the desktop: the Store Notepad of Windows 11 has this class too.

Rejected: the app id, which differs between the Store Notepad and the classic one.

### D3. Long texts

A text of 500 characters, the longest selection Navpaky converts, takes about 8 seconds plus about 50 ms for each space. This is a known cost, in Notepad only. Two things in today's code assume that a replacement is short:

- **The freeze watchdog.** The heartbeat is written once per input, and a stall counts while input waits in the queue. Someone who types during an 8-second replacement would cause a freeze Incident after 5 seconds, and the second one within an hour restarts Navpaky in the middle of the text. So the pause function writes the heartbeat as well. It runs on the worker thread, which stays the only writer.
- **The Undo Window.** The 5 seconds counted from the key that asked for the Correction. After a selection that takes longer than that to type, Ctrl+Z would go to Notepad instead of undoing the conversion, and 100 characters would use up half of the time. Nobody can react to a text that is still being typed, so the engine counts from the end of the typing (`ReplacementFinished`). For every other Correction the difference is a fraction of a second. The time of the Correction itself, used for the statistics, stays as it is.

The hook's queue holds 4096 events, which is enough for a key that repeats for 8 seconds.

## Risks / Trade-offs

- [A finer timer on another PC makes the wait 10 ms, which is not tested] → still far from a burst; the desktop runs print the real wait.
- [A click can now stop the typing inside a Word, not only between Words] → today's rule is the same for parts: nothing more is typed, and the app's own undo brings the text back.
- [Another app loses text in the same way] → unchanged for it; its window class can be added once it is known.
- [Notepad changes its window class] → typing goes back to today's way, which is wrong only now and then. The desktop check would show it.
