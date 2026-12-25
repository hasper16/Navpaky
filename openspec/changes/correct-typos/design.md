# Design

## Context

A read-only study (2026-12-24) measured four kinds of typos on `data/accuracy` with the bundled word lists. The owner accepted its suggestions on 2026-12-25. The rules below are those of the study and are **frozen**: they were chosen on the same text that CI checks, so they are measured once on fresh Ukrainian sentences (D8) and are not tuned on them.

The engine evaluates a Word in `Engine.Evaluate` on the worker thread while the hook holds the Trigger Key. Everything here runs there. No new Win32 or UIA call: the replacement goes through the existing `ReplaceText` action.

## Goals / Non-Goals

**Goals:** fix clear typos with today's data; never make right text noticeably worse; with all switches off change nothing.

**Non-Goals:** missing space (needs a dictionary), capitals, Enter, е/и in endings, typos of other sorts, Hebrew and Georgian, a dictionary, telemetry about typos.

## Decisions

### D1. One pure class, `TypoCorrector`

`Navpaky.Core/Detection/TypoCorrector` is built from the same `DetectionLayout`s and English profile as `WrongLayoutDetector` and has two methods: `Correct(typed, layout, kinds)` returns the new text or null, `IsCommonWord(typed, layout)` answers the question about the Word before. The engine and the accuracy tool call the same two methods, so what CI measures is what ships. A separate class, because the detector answers another question and is already long.

`Correct`, in order:

1. **Core.** Split the typed text into opening punctuation, letters and closing punctuation. Any symbol or code character (`@ / \ _ # - * & %`), a colon that isn't last, an opening bracket after the letters or a dot before them stops here: `CodeAt` of the detector ignores such characters at the edges, so it can't be reused.
2. **Letters.** At least 4 and at most 40 characters (no listed word is longer, so this changes no result), each a lower-case letter of the Language's alphabet (or one that normalises to it); an apostrophe only in Ukrainian and Belarusian, inside.
3. **Known word?** In any active Language, its Learned Words, or English: stop. Every active Language is asked, not only those the Layout can type in full (`_alsoTypedIn`): the Ukrainian Layout lacks "ы", yet most Russian words can be typed there.
4. **Candidates per kind** by editing the typed letters, then looking up the normalised result:

| Kind | Edit | Rank below | Clear when |
|---|---|---:|---|
| Swapped letters | swap two different neighbouring letters, no apostrophe among them | 20,000 | the only listed one, or the next one's rank is at least 10 × max(best rank, 50) |
| Neighbouring key | one letter → a letter on a neighbouring key, not in the last two letters | 5,000 | English: the same; Ukrainian: the only listed one |
| е/и | one "е" ↔ "и", not in the last two letters | 20,000 | the only listed one |

   The study let a second Ukrainian candidate through for a neighbouring key. It measured 0.55% for "a letter left out" with one random typo per Word, within the accepted 0.6%. Over all possible typos the figure is 0.65%, so the limit broke. Asking for the only candidate gives 0.54% and costs about one point of the typos corrected, which leaves 10.9%. The limit stays, and this was settled on the corpus before the freeze.

   Uniqueness counts all listed candidates, also those in the last two letters and beyond the rank limit. The limit on the last two letters applies to the winner.
5. **Kinds disagree** → null.

"Neighbouring key": same or adjacent letter row and at most one key width apart, with the rows shifted by 0, 0.25 and 0.75 key widths (scan codes 0x10–0x1B, 0x1E–0x28, 0x2C–0x35). The letters come from the Key Map of the Layout, unshifted.

A Greek result with "σ" at its end or "ς" inside is written with the right form of the letter, since normalising hides the difference.

### D2. The Word before: one bool

`_afterCommonWord` is set in `Evaluate` when Space ended a Word that `IsCommonWord` accepts. Each key that ends a Word reads and clears it first, so a Word that was not evaluated can't leave an older value behind. It is also cleared at every place listed in the spec `keyboard-capture`. Every Correction clears it, so the Word right after a Correction gets no Typo Correction: a small loss for one rule less. No text is kept. With all kinds off nothing is computed.

### D3. The engine step

After the wrong-layout Decision, only when it is Keep and `DeferredWords.Add` gave no Correction, the trigger is Space or Tab, a kind is on and the flag was yes. The result is a `CorrectionRecord` of a new kind `Typo` with the same source and target Layout.

- `OnReplacementFinished`: no `SwitchLayout` for this kind, on the Correction and on its Undo. The worker doesn't depend on that action: the held key is released by the result of the replacement. The switch sound, the cursor indicator and the first-Correction tip hang on the switch, so a Typo Correction has none of them.
- Undo by Ctrl+Z or the Hotkey: as after an Auto Correction. The typed Word becomes Protected. `LearnFromUndo` skips the unlearning, `LearnFromCorrection` does nothing.
- Earlier Words: the record covers the last one, so it is settled and passed over.
- A Decision of Keep never hides a word of another Layout for the Words of D1.2: a listed Rendering is corrected or deferred at every Sensitivity. A test pins it.

### D4. Settings: three bools

`CorrectSwappedLetters`, `CorrectNeighbouringKey`, `CorrectUkrainianEAndY`, constructor parameters with the default false, saved in fields of their own. Not one flags field like `triggerKeys`: a kind added later would make version 1.1.0 refuse the whole file. `Settings.TypoKinds` combines them for the engine and is not saved.

### D5. Statistics and the log

`StatCounter.TypoCorrections`, a row of its own in the window and the diagnostics export. Undos count typo Undos too, so Typo Corrections are part of `StatsTotals.Corrections`; otherwise the undo share could pass 100%. The Decision breakdown still says Keep. Version 1.0.0 leaves an unknown counter out. The Usage Digest keeps its fields: no server exists, and its Undos then include typo Undos, which `docs/privacy.md` needn't mention because nothing is sent.

`LogAnalysis.Typo` is the new text or null. Only the opt-in log writes it; `PrintMembers` shows only whether it is there.

### D6. Settings page

A card under the Auto Correction card: three `SettingRow`s with switches and a text over the whole width. "Experimental" is part of the label, so a screen reader reads it.

### D7. Accuracy tool

`--typos` adds the typo measures; `--check` then covers them. CI passes it. Per Language the harness activates only that Language's Layout (English known as always), the hardest case for right text. Each Word gets every typo it can have, all equally likely, so no limit is met or broken by the luck of a draw. The measures and limits are those of the two requirements "Limits for right text" and "Limits for typos". The technical prose is a committed sample of this repository's English Markdown (`data/accuracy/prose.txt`), so later edits of documents don't move the figure. The baseline set also runs with all kinds on, wrong-layout streams included.

### D8. Fresh text, once

After the rules are in C# and match the study's figures on the corpus, that commit is the freeze. The Tatoeba Ukrainian export then goes through the same tool from a temporary corpus folder, without the sentences of `data/accuracy/uk.tsv` by id and by text. The result goes into `docs/accuracy.md` whatever it is. A broken limit stops the change until the owner decides.

## Security and privacy

- No new record of typed text: the flag is a bool. The typo result lives in the pending Correction, as other Corrections do.
- An Undo saves the typed Word as Protected on disk, as today. With typos on, more ordinary words and typos reach that list; the settings text says so.
- A lower-case passphrase in a field not marked as a password could be changed. The rules make it rare, off by default helps, Ctrl+Z restores it.
- A key held down can fill a Word with thousands of letters, and the search grows with the square of the length while Space waits. The 40 characters of D1 bound it.
- A command in a terminal is never changed at the Enter that runs it.
- No file, network call or dependency is added to the app.

## Risks / Trade-offs

- [Typos of other sorts become another word: up to 0.6% in Ukrainian, 2.5% in English] → limits in CI, said in Settings.
- [Text of a similar Language that isn't active: up to 0.25%] → the common word before; an active Language protects its words.
- [Rules chosen on the text CI checks] → D8.
- [Real typos are not equally likely] → "corrected" compares rules and doesn't promise a share to users.

## Migration Plan

None: the switches are off, the new fields and the counter are skipped by version 1.0.0. Rollback is a revert.

## Open Questions

None. Which of the 18 further Languages stay follows from the check in C#.
