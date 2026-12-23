# Proposal

## Why

A Word with an AltGr Keystroke or a dead key has no Rendering today, so Navpaky can neither correct nor undo it. The Languages planned next need both for ordinary words: Polish types ą, ć, ę, ł, ń, ó, ś, ź and ż with AltGr, and Czech, Greek, Spanish, French and Portuguese use dead keys. The owner approved this preparation (N6) on 2026-12-23.

## What Changes

- The Key Map of a Layout also holds what keys type with AltGr and Shift+AltGr, what they type with Caps Lock where that differs from Shift, and what each dead key gives with the next character.
- A Word typed with AltGr or dead keys gets a Rendering in each Layout that can type its keys, and is detected, corrected, converted and undone like any other Word.
- Two keys can now stand for one character: Backspace, the check for code inside a Word and the conversion of a selection follow the characters on screen.
- A Space that only completes a dead key belongs to the Word. Navpaky never replaces text while it knows a dead key is waiting.
- AltGr with a key that types nothing in the current Layout counts as the shortcut it is, Ctrl+Alt.
- A Word that ends with an AltGr letter can be corrected automatically: its Trigger Key is held like any other.
- A custom Hotkey with Ctrl+Alt no longer takes a letter typed with AltGr.
- Russian - Mnemonic, which types letters with dead keys, is corrected from and to, if it meets the accuracy limits.
- `Navpaky.Accuracy --check` applies the 0.5% limit to every Language of every set, as the spec asks.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `layout-management`: what a Key Map holds, and how the Layout's own file is read safely.
- `keyboard-capture`: which keys build and end a Word with AltGr and dead keys; Backspace.
- `wrong-layout-detection`: Renderings with AltGr and dead keys; Words joined by a dead key.
- `language-profiles`: a Layout that types its Language with AltGr or dead keys takes part in Corrections.
- `text-replacement`: no replacement while a dead key waits.
- `manual-correction`: a selection is converted as a run of keys; a custom Hotkey against AltGr.

## Impact

- `Navpaky.Core`: `KeyMap`, `KeyMapEntry`, `KeyMapJson`, `WordTracker`, `Engine`, `WrongLayoutDetector`, `SelectionConversion`, `ManualTarget`, a new `IncidentType`.
- `Navpaky.Win32`: `KeyMapReader`, a new reader of Layout files, `RawInputTranslator`, `HoldGate`. The hook callback still only copies the event and returns.
- `tools/Navpaky.KeyMapCapture`, `tools/Navpaky.Accuracy`, `tests/fixtures/keymaps`.
- On disk: the Incident log can hold one new kind of entry, which version 1.0.0 skips. Nothing else changes.

Not in this change: new Languages (N7), typos (N8), new interface elements, chained dead keys.
