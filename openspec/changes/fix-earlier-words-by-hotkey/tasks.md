# Tasks

Every task starts with its failing test. Commit per group.

## 1. Setting and data shape

- [ ] 1.1 `Settings.RepeatedHotkeyFixesPreviousWord`, off by default (D1). Verify: tests for the default, a round trip, and the saved name that 1.0.0 doesn't know.
- [ ] 1.2 `EarlierWords`: add, spaces, limit of 10, clear, the text after a Word (D2). Verify: covered through the engine's tests in 2.

## 2. Engine

- [ ] 2.1 Fill and clear the earlier Words while the setting is on; expire them (D2). Verify: engine tests for every row of D2's table, the default mode keeping none, and the expiry.
- [ ] 2.2 Going back: next Word, texts after it, passed-over Words, nothing left, selection in between (D3). Verify: engine tests from the specs' scenarios; existing Hotkey and Undo tests unchanged.
- [ ] 2.3 Layout, Undo of the latest step, statistics and learning (D4, D5). Verify: engine tests, incl. a second press before `LayoutChanged` arrives.

## 3. Replacement

- [ ] 3.1 `ReplaceText.MustMatch`, honored by `TextReplacer` and `VerifiedReplacement`: always read, `Unread`, no strike (D6). Verify: replacer tests with the check off, a struck-out app, no text, a mismatch, a match.
- [ ] 3.2 The worker's poll expires the earlier Words. Verify: build and the engine's expiry test; seen on a desktop in 5.2.

## 4. Settings page

- [ ] 4.1 View model and Hotkey section: two options, hint, not in the welcome window (D7). Verify: view-model, page and automation tests.
- [ ] 4.2 Texts in 13 languages. Verify: completeness and fit tests; renders looked at in English, Ukrainian, German, Greek and Kazakh.

## 5. Documents and checks

- [ ] 5.1 User guide, privacy, architecture, glossary, roadmap row N4. Verify: every changed fact matches the code.
- [ ] 5.2 Desktop checks in `docs/manual-tests/deferred-by-hand.md`. Verify: one entry per behavior no test covers.
- [ ] 5.3 Release build without warnings, all tests, `openspec validate --strict`.
