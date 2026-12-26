# Tasks

Every task with logic starts with its failing test. Commit per group.

## 1. Rules

- [x] 1.1 `TypoKinds` and `TypoCorrector.IsCommonWord` (D1, D2). Verify: unit tests with bundled profiles.
- [x] 1.2 `TypoCorrector.Correct`: core, letters, known words, three kinds, clear candidate, disagreement, Languages (D1). Verify: a unit test per scenario of `typo-correction`, and per rejected form.

## 2. Accuracy tool

- [x] 2.1 Typo mode: right text, related Languages, same-kind and other-sort typos, prose sample, all kinds together (D7). Verify: harness tests; the corpus figures match the study or the difference is explained.
- [x] 2.2 Limits in `--check`, CI step. Verify: a test per limit; the CI command passes; its time before and after.
- [x] 2.3 Fresh Ukrainian text, once, after the freeze commit (D8). Verify: result in `docs/accuracy.md`; the download is deleted.

## 3. Engine and data

- [x] 3.1 Three settings (D4). Verify: tests for defaults, saved names, round trip.
- [x] 3.2 The flag about the Word before (D2). Verify: an engine test per clearing case of `keyboard-capture`.
- [x] 3.3 Typo Correction, Undo, Hotkey, learning (D3). Verify: engine tests from the scenarios, three Sensitivities, every switch off.
- [x] 3.4 Counter, totals, diagnostics export, log entry (D5). Verify: tests in Core and Win32; the text form holds no Word.

## 4. App

- [x] 4.1 Card in the Correction section, view model, row in the statistics window (D6). Verify: page, automation and view-model tests.
- [x] 4.2 Texts in 13 languages. Verify: completeness and fit tests; renders looked at.

## 5. Documents and checks

- [x] 5.1 User guide, privacy, accuracy, architecture, glossary, Store text, roadmap N8 and the missing space. Verify: every changed fact matches the code.
- [x] 5.2 Desktop-check set and checks by hand; the set ran on the owner's desktop on 2026-12-26: 13 of 13 at 1f1d607 in 57 s; the checks by hand are deferred to `docs/manual-tests/deferred-by-hand.md`. Verify: it builds, and `docs/manual-tests/correct-typos.md` records the last run.
- [x] 5.3 Security review in guidance mode. Verify: recorded in the PR body.
