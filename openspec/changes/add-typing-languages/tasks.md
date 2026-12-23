# Tasks

Failing test first in every group. Tests use invented words where the test does not need real ones.

## 1. Unstable tests

- [x] 1.1 Quick panel tests do not depend on the focus; the Decision speed test reads the median. Verify: with the focus loss forced the old tests fail and the new ones pass; a control without a name and a Decision slowed by 6 ms fail them

## 2. Detection rules, no new data (design D4, D5, D6)

- [x] 2.1 Layout table reader in `tools/Navpaky.KeyMapCapture` and the new Key Map fixtures. Verify: it reproduces the five captured fixtures; a test finds every letter of each alphabet in each used Layout
- [x] 2.2 Code-like rule per target. Verify: tests for a digit key, a slash key and a Shift letter that become a word, and for "user@example.com", "getValue", "mp3" and "x64", which stay, and for digits alone, which wait
- [x] 2.3 Same-script evidence by letters. Verify: a test with a comma typed in the Kazakh Layout fails before the change
- [x] 2.4 Layouts that do not type their Language. Verify: tests for Bulgarian (Latin), Georgian (Old Alphabets) and Russian - Mnemonic

## 3. Compatibility and loading, no new data (design D8, D9)

- [x] 3.1 `learnedMore` in `words.json` and the export; unknown Languages skipped per entry. Verify: a reader with 1.0.0's rules reads the new file and keeps every word it knows; load, peek, import with its limits, and the Store import are covered
- [x] 3.2 `index.json` and profiles read on activation; Incident when one fails; telemetry by the index. Verify: a test opens only the profiles of installed Layouts; the generator stays byte-stable
- [x] 3.3 The Incident log with a new Language; settings and statistics name no Language. Verify: a test reads the entry, and the log reader has not changed since 1.0.0

## 4. Accuracy tool (design D3)

- [x] 4.1 Sets of Layouts, limits per set and per stream, uncounted Words printed. Verify: {en, ru, uk} gives the figures of `docs/accuracy.md` unchanged; a broken limit exits with code 1

## 5. Data, after the owner approves the downloads (design D1, D2)

- [x] 5.1 Word lists, held-out samples, `language.json`, short words, both `SOURCES.md` files with licence, version and SHA-256. Verify: the generator accepts the record, and sampling again gives the same files
- [x] 5.2 Normalising. Verify: tests for ё, ѝ, և, the Armenian marks and the Hebrew apostrophe
- [x] 5.3 `Language` values and profiles. Verify: profile tests per Language; generation is byte-stable
- [x] 5.4 Measure, use the fallback data where the gate fails, tune. Verify: the accuracy tool passes for every shipped Language; the others are reported
- [x] 5.5 Accuracy sets in CI. Verify: the CI command passes locally on its sample

## 6. User-facing places

- [x] 6.1 Language names in Settings in 13 interface languages, and the Georgian Layout name. Verify: the text checker and the fit tests pass
- [x] 6.2 READMEs, user guide, `store-submission.md`, `language-profiles.md`, `accuracy.md`, `GLOSSARY.md`, `openspec/config.yaml`, roadmap; by-hand checks for right-to-left text and native-speaker review. Verify: no document still names three Languages as the whole list

## 7. Verification

- [x] 7.1 Package size, memory and start-up before and after; Decision speed with nine Languages. Verify: figures in the pull request
- [x] 7.2 `openspec validate add-typing-languages --strict`, Release build and full Release tests, security review, ponytail review. Verify: recorded in the pull request
