# Tasks

Failing test first in every group. Tests use invented words where the test does not need real ones. No test loads a Layout into the session of the development PC; those that must load one run in CI only.

## 1. Accuracy check

- [x] 1.1 `--check` applies the 0.5% limit to each correctly typed stream of every set. Verify: a test with one stream over the limit fails before the change; the figures stay

## 2. Key Map content (design D1)

- [x] 2.1 `KeyMapEntry`, `DeadKey` and `KeyMapJson` hold AltGr, Caps Lock texts and combinations. Verify: round-trip tests; a file without the new fields reads and writes as before
- [x] 2.2 `read_layout_tables.py` captures them; fixtures regenerated, and new ones for Polish (Programmers), Czech, Greek, German, Spanish, French and US-International. Verify: the direct characters of the old fixtures are unchanged

## 3. Rendering (design D3)

- [x] 3.1 `KeyMap` renders AltGr, Caps Lock texts and dead keys, per Keystroke. Verify: tests per rule of D3 on the fixtures
- [x] 3.2 `KeyMap.Type` returns keys with AltGr and dead keys. Verify: every letter of each alphabet types and renders back, Russian - Mnemonic included

## 4. Reading Layouts (design D2)

- [x] 4.1 Layout file reader. Verify: it gives the fixtures' tables from this PC's files; truncated, corrupted, path-carrying, Arm64 and 32-bit cases return a cause and never throw or loop
- [x] 4.2 `KeyMapReader` reads AltGr and Caps Lock, compares, and reports `LayoutFileUnreadable`. Verify: fixture tests for loaded Layouts; tests for the new Layouts in CI, with Windows' real answers for dead key + letter, Space, Backspace and another dead key

## 5. The Word as keys (design D4, D6)

- [x] 5.1 Space, Backspace, waiting dead keys and AltGr shortcuts in the engine. Verify: a test per scenario of `keyboard-capture` and `text-replacement`
- [x] 5.2 Detector: code by Keystroke, joined Words, Layouts that type their Language with dead keys. Verify: a test per scenario; the accuracy figures of the present sets stay
- [x] 5.3 Selection conversion and Manual Correction. Verify: scenarios of `manual-correction`; Undo and earlier Words with combined characters

## 6. Hook (design D6)

- [x] 6.1 `RawInputTranslator` and `HoldGate`: AltGr letters are typing, the added left Ctrl is not a shortcut, a custom Hotkey leaves AltGr letters alone. Verify: tests with recorded key orders; no allocation in `Judge`

## 7. Measurement (design D8)

- [x] 7.1 Accuracy tool joins Words over a dead key; Russian - Mnemonic measured with English. Verify: `docs/accuracy.md` updated; the present sets do not get worse
- [x] 7.2 Decision speed, memory and Key Map reading time before and after. Verify: figures in the pull request

## 8. Verification

- [x] 8.1 User guide, architecture, language profiles, roadmap, ADR 0006; by-hand checks in `deferred-by-hand.md`. Verify: no document says AltGr or dead keys get no Rendering
- [ ] 8.2 `openspec validate support-altgr-and-dead-keys --strict`, Release build and full Release tests, security review, ponytail review. Verify: recorded in the pull request
