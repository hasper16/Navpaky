# Proposal

## Why

Navpaky corrects nine Languages. People who type Polish, Czech, Greek, German, Spanish, French, Italian, Portuguese or Turkish beside Ukrainian, Russian or English get no help. AltGr and dead keys, which these Layouts need, work since N6. The owner approved the word data and the rules below on 2026-12-24.

## What Changes

- Thirteen more Languages: Polish, Czech, Greek, German, Spanish, French, Italian, Portuguese (one Language for Portugal and Brazil) and Turkish, and then Slovak, Hungarian, Romanian and Lithuanian, which meet the same limits.
- Between Latin Layouts Navpaky corrects only as it does between Cyrillic ones: a key types another letter, the result is a common word and the typed text is not. It never adds an accent.
- English counts as typed right in every Layout that has its letters, also when no English Layout is installed, so "the" typed in a German Layout does not become "еру".
- Letters are compared by the rules of their Language: Turkish "ı" and "i", Greek final sigma and accents, German "ß", Romanian "ţ".
- The accuracy limits are stated per script: at most 0.5% false corrections in every stream, at least 95% corrections between different scripts. Corrections between Latin Layouts are reported, not limited. The limits of English, Russian and Ukrainian together do not change. Three pairs with accents on AltGr ship below 95%, each with its own floor (owner's decision).
- A rare word that Navpaky would only defer is learned when the user corrects it with the Hotkey, so next time it is corrected at once.
- A second dead key left waiting in a Word that Navpaky already ignores makes the Word after it uncertain too.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `language-profiles`: the bundled Languages, English read beside any Language with Latin letters, letters compared by Language.
- `wrong-layout-detection`: words typed right in a Layout that has their letters, the accuracy limits.
- `word-learning`: rare words that Navpaky would defer become Learned Words.
- `manual-correction`: the Hotkey teaches such a word.
- `keyboard-capture`: dead keys left waiting in an ignored Word.

## Impact

- `Navpaky.Core`: `Language`, `LanguageSet`, `WordNormaliser`, `RenderingScorer`, `WrongLayoutDetector`, `Decision`, `WordLists`, `Engine`, new profiles.
- `Navpaky.App`: Language names in 13 interface languages.
- `tools/Navpaky.Accuracy`, `data/`, `tests/fixtures/keymaps`, READMEs, the user guide, `GLOSSARY.md` and the other documents that name the Languages.
- One unstable test, `QueuedIncidentLogTests.WriteFailureIsReportedAndLoggingGoesOn`, becomes independent of the time.
- The download grows by the new profiles, and people without an English Layout who type a Latin Language use about 6 MB more memory. The measured figures go in the pull request.

Not in this change: typos (N8), Thai and Korean, new interface languages, words typed with AltGr in another Layout (such a key types nothing there, so the text is not known), any record of typed words.
