# Tasks

Every task starts with its failing test. Commit per group.

## 1. Word lists in the core

- [x] 1.1 `WordListFile.Read`: size and count limits, whole-file refusals, per-entry checks (D7). Verify: tests for a truncated file, wrong version, missing list, 16 MiB + 1, 20,001 entries, BOM, lone surrogate, line break, direction mark, unknown language and source, numbers as enums.
- [x] 1.2 `WordListFile.Write` in the `words.json` format without use times (D9). Verify: tests that 1.0.0's parser (`WordListsJson.Parse`) reads it and that two full lists of 100-character words round-trip.
- [x] 1.3 `WordLists.Import`, `WordListsImported`, `WordListsMerged` (D8). Verify: tests for added / present / no room, a full list keeping every entry with its source and time, one `WordListsChanged`, no text in text forms.

## 2. Word lists in Settings

- [x] 2.1 `InputWorker` accepts an import and raises its result. Verify: worker test with a fake queue or, where the worker can't run in a test, the build plus the by-hand check in 6.3.
- [x] 2.2 `WordsViewModel`: search, 100-word cap, "more" and "nothing found" texts, result texts (D10, D12). Verify: view-model tests, incl. 10,000 words and a new snapshot under a filter.
- [x] 2.3 Apps and words page: search box, Import, Export, status, plain-text hint, unavailable state. Verify: page and automation-name tests; fit tests in all languages.

## 3. Last Word

- [x] 3.1 Engine keeps, renders, drops and expires the last Word; `TimePassed`, `OffersLastWord` (D1). Verify: engine tests for every ending and every dropping reason; existing Hotkey and Undo tests unchanged.
- [x] 3.2 `LeaveLastWordAlone` and `LastWordLeftAlone` (D2). Verify: tests for a corrected Word, a corrected run, expiry, a full list, redacted text form.
- [x] 3.3 Worker request, poll and events; quick panel button, named Word, Take back, disabled state. Verify: view-model and automation tests.

## 4. Layouts, statistics and pause

- [x] 4.1 Names of Layouts and `SwitchWindowLayout` (D3). Verify: naming tests for one Layout, two Languages, two Layouts of one Language; view-model test for the active chip.
- [x] 4.2 The estimate of the time saved and the second row of the strip with accessible figures (D4, D5). Verify: core tests from the spec's scenarios; view-model tests.
- [x] 4.3 `PausePreset.OneDay` in panel and tray menu, end as date and time, Resume (D6). Verify: view-model tests at 24 h, 3 h 1 min, 3 h, after a restart; a settings file with it read back.

## 5. Panel size and texts

- [x] 5.1 Panel scrolls within the work area and is placed again when it grows (D11). Verify: fit tests with a low work area in every language.
- [x] 5.2 Every new text in 13 languages. Verify: completeness, plural, access-key and fit tests; renders looked at in English, Ukrainian, German, Greek and Kazakh.

## 6. Documents and checks

- [x] 6.1 User guide, privacy, architecture, experience, glossary ("last Word"), translation terms if new. Verify: every changed fact matches the code.
- [x] 6.2 Release build without warnings, all tests, `openspec validate --strict`.
- [x] 6.3 Desktop checks in `docs/manual-tests/deferred-by-hand.md`. Verify: one entry per behavior no test covers.
