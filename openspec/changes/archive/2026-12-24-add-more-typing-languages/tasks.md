# Tasks

Failing test first in every group. Tests use invented words where the test does not need real ones.

## 1. Leftovers of N6 (design D10)

- [x] 1.1 A second dead key left waiting in an ignored Word. Verify: a test with two clicks fails before the change
- [x] 1.2 `WriteFailureIsReportedAndLoggingGoesOn` does not depend on the time. Verify: with a slowed writer the old test fails and the new one passes
- [x] 1.3 `GLOSSARY.md`: Trigger Key and the Space that completes a dead key. Verify: it says what `keyboard-capture` says

## 2. Detection rules, no new data (design D2, D5, D7)

- [x] 2.1 Normalising by Language. Verify: tests for Turkish, Greek and German; the profiles of the nine Languages are unchanged
- [x] 2.2 A Word typed right asks the keys of the Layout; English in every Layout with its letters. Verify: tests with "the" in a Latin Layout without English; {en, ru, uk} gives the same figures
- [x] 2.3 Split contractions, apostrophes and hyphens (design D7). Verify: a test per rule; the figures of N5's sets do not get worse
- [x] 2.4 English read beside Languages with Latin letters. Verify: a test of the profiles read

## 3. Rare words the user corrects (design D8)

- [x] 3.1 `Decision` tells a rare word from the other reasons to wait. Verify: detector tests
- [x] 3.2 The Hotkey teaches it, use refreshes it, Undo removes it. Verify: engine tests, also for an earlier Word
- [x] 3.3 `GLOSSARY.md`: Learned Word. Verify: it matches `word-learning`

## 4. Data (design D1)

- [x] 4.1 Preparation and sampling scripts, lists, samples, `language.json`, short words, both `SOURCES.md`. Verify: the generator accepts the record; sampling again gives the same files
- [x] 4.2 Key Map fixtures. Verify: a test types every letter of each alphabet in each Layout
- [x] 4.3 `Language` values and profiles. Verify: profile tests per Language; generation is byte-stable; `learnedMore` test

## 5. Accuracy (design D3, D4, D11)

- [x] 5.1 Streams and sets of the gate. Verify: {en, ru, uk} unchanged; a broken limit exits with code 1
- [x] 5.2 Measure and tune. Verify: the gate passes for every Language that ships, three pairs with their own floors (owner's decision); the others are reported
- [x] 5.3 The optional Ukrainian list. Verify: kept only when no figure of {en, ru, uk} gets worse
- [x] 5.4 Slovak, Hungarian, Romanian, Lithuanian. Verify: figures reported; those that pass ship, or a split is proposed

## 6. User-facing places

- [x] 6.1 Language names in 13 interface languages. Verify: the text checker and the fit tests pass
- [x] 6.2 READMEs, user guide with the AltGr limitation, `store-submission.md`, `language-profiles.md`, `accuracy.md`, `openspec/config.yaml`, roadmap, by-hand checks. Verify: a search finds no list of only nine Languages

## 7. Verification

- [x] 7.1 Installer size, memory, start and Decision time before and after. Verify: figures in the pull request
- [x] 7.2 Release build, all tests, accuracy check, strict validation, reviews. Verify: all pass
