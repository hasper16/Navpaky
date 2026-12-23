# Proposal

## Why

Navpaky corrects only between English, Russian and Ukrainian. People who type Belarusian, Bulgarian, Kazakh, Georgian, Armenian or Hebrew beside English have the same problem and get no help. The owner confirmed these six Languages as the first batch of 1.1.0 on 2026-12-22, subject to real Windows Layouts and suitable licences.

## What Changes

- Navpaky corrects Words between English, Russian, Ukrainian and six more Languages: Belarusian, Bulgarian, Kazakh, Georgian, Armenian and Hebrew. A Language ships only when it passes the accuracy gate below.
- A letter that shares its key with a digit, with `/` or `\`, or with a capital no longer makes a Word look like code when the Word reads as a common word in the other Layout. Kazakh and Armenian have letters on the digit row, Bulgarian has "б" on the slash key, and Georgian (QWERTY) types seven letters with Shift.
- A Layout that does not type the letters of its Language is left alone: Bulgarian (Latin) and Georgian (Old Alphabets).
- Between Layouts that share a script, only different letters count as evidence. Different punctuation on the same key does not.
- Only the Language Profiles of installed Layouts are read, so Languages the user does not type cost almost no memory or start-up time.
- Learned Words of the new Languages are saved so that version 1.0.0 still reads the word lists.
- The accuracy tool measures sets of Layouts, not one fixed set, and CI checks each of them.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `language-profiles`: nine Languages, profiles read when their Language becomes active, Layouts that do not type the Language, further letter variants.
- `wrong-layout-detection`: the code-like rule, evidence between same-script Layouts, Decision speed with more Languages, the accuracy limits per set of Layouts.
- `word-learning`: Learned Words in Languages that an older or a later version does not know.

## Impact

- `Navpaky.Core`: `Language`, `LanguageSet`, `WordNormaliser`, `WrongLayoutDetector`, `WordListsJson`, `WordListFile`, new profiles.
- `Navpaky.App`: Language names in Settings → Apps and words in 13 interface languages; telemetry counts covered Languages without reading the profiles.
- `tools/Navpaky.Accuracy`, `tools/Navpaky.ProfileBuilder`, `data/`, `tests/fixtures/keymaps`, `ci.yml`.
- READMEs, the user guide and the other documents that name the Languages.
- The download grows by the new profiles; the measured figure goes in the pull request.

Not in this change: AltGr and dead keys (N6), further Languages (N7), typos (N8), new interface languages. There is no Belarusian or Russian interface.
