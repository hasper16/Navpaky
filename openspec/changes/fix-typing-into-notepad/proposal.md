# Proposal

## Why

Text that Navpaky types into Notepad can lose letters. Desktop runs for 1.1.0 showed two cases, and a longer test on 2027-01-02 (0e1c9f4, a new Notepad for each round) showed that Navpaky's typing causes both, not the way the checks read the text:

- **Going back over three Words** with the double tap of Shift and "Fix the previous word": in 3 of 11 rounds the whole middle part was missing, while the first and the last part were right. With Ctrl+Alt+K 40 of 40 rounds were right, but the check set lost a Word with it once, so the Hotkey is not the cause.
- **Ctrl+Z after an Auto Correction** in Greek, after Hebrew in the same Notepad: in 6 of 11 rounds the letter before the final space came out as a space. The same line failed in all three desktop runs.

Since `add-manual-correction` a text with spaces goes out in parts with a 50 ms pause after each space. That made the fault rarer and did not remove it. A further run on 2027-01-02 (9d628b7) showed the second case with a Tab instead of the Space, in a text without any space: the burst is the cause, not the space. Auto Correction and Undo are on by default, and a converted selection of several Words goes through the same code, although no selection was damaged in 6 rounds.

## What Changes

- A text that Navpaky types (a Correction, an Undo or a converted selection) arrives complete and in order, also in an app that loses text typed in one burst, such as Notepad.
- In Notepad every text goes out one letter at a time, with a short wait after each: a Word of ten letters takes about 0.16 seconds. Every other app stays as fast as it is.
- One more desktop test, which also covers a Tab and a Word without a space, decides whether that is enough.
- When a click or another window stops an Undo half-way, the Ctrl+Z is not passed on, as it could undo something in that window. So far this held only for the Undo of an earlier Word.
- The 5 seconds for Ctrl+Z count from the moment the text is typed, not from the key that asked for it.
- A long text in Notepad keeps the other promises: later keys wait, a click or another window stops it, and Navpaky does not take its own typing for a freeze.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `text-replacement`: a new requirement that typed text arrives complete and in order; the Undo Window starts when the text is typed; no Undo that was stopped half-way passes its Ctrl+Z on.

## Impact

- `src/Navpaky.Win32/Replacement` (`TextReplacer`, `InputBuilder`, how the foreground window takes text) and the pause function in `InputWorker`; the Undo Window in `Navpaky.Core`. This code injects keys, so the PR needs a security review.
- No new dependency, setting or interface text. The clipboard stays untouched.
- A selection of 500 characters takes about 8 seconds or more in Notepad.
- `add-typing-desktop-checks` (PR 138) waits for this change: one of its checks fails because of this fault.
