# Design

## Context

A Language is an enum value, a folder in `data/sources`, a generated profile and one or more Layouts. The detector renders a Word in every active Layout and scores each Rendering. Three things were built for English, Russian and Ukrainian alone: all profiles are read at start, the code-like rule looks at the typed text only, and the accuracy tool has one fixed set of Layouts.

No Win32 or UIA API is added. Detection and profile loading run on the worker thread, as now.

## Evidence: the Windows Layouts

Read from the layout tables of Windows 11 build 26300 (`KbdLayerDescriptor` in `System32\kbd*.dll`), in a script's own process: no Layout was loaded, installed or changed. The same reader gives exactly the five Key Maps already captured in `tests/fixtures/keymaps`. "Default" is the input profile Windows sets up for the Language ([Microsoft Learn](https://learn.microsoft.com/en-us/windows-hardware/manufacture/desktop/default-input-locales-for-windows-language-packs)).

| Language | Layout | KLID | Used | Letters on digit or code keys, or typed with Shift |
|---|---|---|---|---|
| Belarusian | Belarusian (default) | 00000423 | yes | none |
| Bulgarian | Bulgarian (default) | 00030402 | yes | б on `/` |
| Bulgarian | Bulgarian (Typewriter) | 00000402 | yes | б on `/` |
| Bulgarian | Bulgarian (Phonetic) | 00020402 | yes | ь on `\` |
| Bulgarian | Bulgarian (Phonetic Traditional) | 00040402 | yes | ю on `\` |
| Bulgarian | Bulgarian (Latin) | 00010402 | **no** | types Latin letters only (it is the US table) |
| Kazakh | Kazakh (default) | 0000043F | yes | ә і ң ғ ү ұ қ on 2 3 4 5 8 9 0 |
| Georgian | Georgian (QWERTY) (default) | 00010437 | yes | თ ჟ ღ შ ჩ ძ ჭ with Shift |
| Georgian | Georgian | 00000437 | yes | ჰ on `/` |
| Georgian | Georgian (Ergonomic) | 00020437 | yes | წ on `/` |
| Georgian | Georgian Ministry of Education and Science Schools | 00030437 | yes | ძ on `/` |
| Georgian | Georgian (Old Alphabets) | 00040437 | **no** | types the historical alphabets, not modern letters |
| Armenian | Armenian Phonetic (default) | 0002042B | yes | է թ փ ձ ջ և ր չ ճ on 1 2 3 4 5 7 8 9 0, շ on `\` |
| Armenian | Armenian Typewriter (second default) | 0003042B | yes | ֆ ձ օ on 1 2 0, ռ on `/`, և with Shift |
| Armenian | Armenian Eastern | 0000042B | yes | ձ յ օ on 2 3 0, ծ on `/`, և with Shift |
| Armenian | Armenian Western | 0001042B | yes | as Eastern |
| Hebrew | Hebrew (Standard) (default) | 0002040D | yes | none; Shift types Latin capitals |
| Hebrew | Hebrew | 0000040D | yes | as above |
| Hebrew | Hebrew (Standard, 2018) | 0003040D | yes | as above |

Every Layout marked "yes" types the whole modern alphabet of its Language with at most Shift, and none has a dead key. The one gap is "ё" on the Kazakh Layout, which lookups treat as "е". AltGr gives only niqqud, historical letters, currency signs and Latin punctuation, so no ordinary word needs N6.

## Goals / Non-Goals

**Goals:** each shipped Language meets the limits with English; the figures of English, Russian and Ukrainian do not get worse; an inactive Language costs next to nothing.

**Non-Goals:** AltGr and dead keys; Hebrew vowel points and acronyms with a quotation mark inside; a separate profile for Western Armenian spelling; a separate table for Caps Lock with Shift, which Hebrew Layouts have.

## Decisions

### D1. Word data
Requirements: a stated licence that allows GPL-3.0-or-later and the Store, a fixed version, and text of the Language itself.

| Language | First choice | Why |
|---|---|---|
| Bulgarian, Hebrew | FrequencyWords, OpenSubtitles 2018, the commit already pinned | same source as English and Russian, everyday language |
| Belarusian, Kazakh, Armenian, Georgian | OPUS wikimedia v20230407 frequency list | FrequencyWords has no Belarusian, only about 0.1 MB each for Kazakh and Armenian, and a Georgian list broken into word fragments |

OPUS wikimedia holds Wikipedia articles made with the translation tool and is CC BY-SA 4.0 (its `info.yaml`, `README` and `LICENSE`). Its compressed text is 13 MB for Belarusian, 8 MB for Armenian, 5.5 MB for Georgian and 5 MB for Kazakh, against 143 MB for Ukrainian. **This may be too little for languages with many word forms.** The fallback is our own count over the Wikipedia dump of 2026-12-01, made by a script in `data/sources`. It is used only for a Language that misses the gate.

**Result:** Belarusian passed with the OPUS list. Kazakh, Georgian and Armenian missed the gate and use the Wikipedia dump, which covers 5 to 10 points more of the held-out words.

Rejected: Leipzig Corpora, whose server and terms page did not answer, so the licence is not confirmed; wikipedia-word-frequency, which has none of the six Languages; web-crawled lists, whose texts have no clear licence.

`short-words.txt` is drawn from the frequency list and then curated. No native speaker has reviewed it; `SOURCES.md` says so and `deferred-by-hand.md` asks for a review.

### D2. Held-out text
Tatoeba, as for the first three: 14,430 Belarusian, 25,732 Bulgarian, 213,114 Hebrew, 52,231 Eastern Armenian, 7,767 Georgian and 4,596 Kazakh sentences on 2026-12-23. The sampler takes 3,000 of two words or more per Language. It learns to draw one Language at a time, so the English, Russian and Ukrainian samples stay as they are.

### D3. The accuracy gate, fixed before measuring
All under Balanced Sensitivity:

1. **{English, X}** for each new Language X in its default Layout, and in every other Layout of the table: at most 0.5% false corrections and at least 95% corrections, over both directions.
2. **{English, Russian, Ukrainian}**: the existing report; no figure gets worse.
3. **Sets with a shared script**, where two Languages of the set can read the same Word: {en, ru, be}, {en, ru, uk, be}, {en, ru, kk}, {en, ru, bg}, {en, uk, bg}, {en, ru, uk, kk}, and all nine. Each correctly typed stream has at most 0.5% false corrections. The share of corrections is reported, not limited.
4. **Sets with Russian beside another script**: {en, ru, ka}, {en, ru, hy}, {en, ru, he}: as in 1.

Point 3 is not a softer rule for the new Languages. Russian typed in a Ukrainian Layout is corrected 57.8% of the time today and Ukrainian in Russian 73.3%, because the typed text is often a word itself. The present 95.8% comes from pooling these streams with English.

Extra streams: sentences of one Language typed correctly in the Layout of another that has the same letters (Russian in the Kazakh Layout), and the technical set with every new Language active. Words with a character the Layout has no key for are counted and printed; today they vanish. Armenian (Eastern) and (Western) have no key for the full stop "։", so the harness types a colon there, as people do. CI checks points 1 to 4 on a sample.

A Language that misses the gate after the fallback data is reported with its figures and does not ship.

### D4. Code-like Words
The typed text still decides first, but each place that looks like code is checked in the target Layout: a digit may be a letter or punctuation there, one of `@ / \ _ : #` must be a letter, and a capital after a small letter must be a letter that is not a capital. If any place still looks like code, that target is dropped. If a target remains only thanks to this rule, its Rendering must be a common word.

Two additions come from the measurements:
- One last digit that is punctuation in the target needs no common word. The full stop is on a digit key in Kazakh, Armenian and two Georgian Layouts, and a sentence end that is kept would drop the Words waiting before it. This gives Georgian 4 points.
- A number whose keys type a word waits for the next Word and is never corrected alone, at any Sensitivity. "է" ("is") is on the 1 key of Armenian Phonetic and is one of the most common words. A number becomes a word only together with the wrong-layout Word after it. This gives Armenian Phonetic 3 points.

Alternative: drop the rule when a Language with letters on the digit row is active. Rejected: "mp3" and "x64" need it then too.

### D5. Evidence between same-script Layouts
The current check compares the whole Renderings. The comma key of the Kazakh Layout types "6" in Russian, so a Russian word typed correctly there would become "привет6". The check compares the letters after trimming and normalising.

Russian is also typed in the Kazakh Layout, which has all its letters. Such a Word counts as a word as typed, so it is not corrected to an English word on the same keys. The rule needs the whole alphabet: applied to any same-script pair it costs English, Russian and Ukrainian 0.02 points. It brings the false corrections of that stream from 1.9% to under 0.1% with all nine Languages.

### D6. Which Layouts belong to a Language
A Layout maps to a profile by its KLID, or by its language id when unlisted. It is used only when its Key Map types at least half of the profile's alphabet without AltGr or a dead key (design decision). This leaves out both Layouts marked "no", and any home-made Latin Layout for such a Language. Russian - Mnemonic types 24 of 33 letters and stays as it is today.

### D7. Normalising
One form for data and lookups, as now, with:
- "ё" as "е" in every Language: Belarusian and Kazakh have it too, and the Kazakh Layout lacks it;
- Bulgarian "ѝ" as "и";
- Armenian "և" and "եւ" as "եվ", because capitals are written "ԵՎ", and the marks ՞ ՛ ՜, which stand inside a word, removed;
- Hebrew "׳" as an apostrophe.

Only characters that are no letters are dropped at the edges before scoring, as the spec always said; the code also dropped letters the Language lacks. English, Russian and Ukrainian Layouts have none, but the Bulgarian Layout types "э" and "ы", and one Georgian Layout keeps "J", so "Jira" read as "ირა".

Hebrew final letters are letters of their own on the keyboard and in the lists, so they need nothing. Case conversion is invariant; Georgian has no capitals in use, and a test makes sure that the name of the Georgian Layout does not get one.

The rule that accepts a split English contraction ("don" + "t") applies to every profile. The key W types an apostrophe in Hebrew, so the rule moves to the profiles whose list splits at the apostrophe, unless the measurements show that it does no harm.

### D8. Reading profiles when they are needed
The generator also writes `index.json`: each Language with its KLIDs. `LanguageSet` maps Layouts by the index and reads a profile the first time its Language becomes active, on the worker thread, and keeps it. A profile that fails is skipped with an Incident at that moment. Telemetry uses the index alone; today it reads all profiles a second time to count Languages.

Alternative: read everything, as now. Rejected: start-up work and memory would roughly triple for people who type two Languages.

### D9. Version 1.0.0
Version 1.0.0 throws the whole of `words.json` away over an unknown Language.
- `learned` keeps to `en`, `ru` and `uk`. Learned Words of other Languages go to a new optional list, `learnedMore`, which 1.0.0 skips. The same writer makes the export file.
- Entries of a Language this version does not know are skipped one by one, in both lists, so N7 needs nothing new.
- The import reads both lists, and its limits count both.
- What remains: 1.0.0 drops `learnedMore` when it next saves its word lists. Its own settings and words are not affected.

Settings and statistics name no Language. Incidents keep it as text, which 1.0.0 reads. Tests hold the word lists and the Incident log.

### D10. Right-to-left text
A Correction deletes as many characters as were typed and sends the new ones in typing order, which is also how Hebrew text is stored. Nothing in the replacement depends on the direction on screen. What cannot be tested here, the look of the caret mark and of mixed lines in real apps, goes to `deferred-by-hand.md`.

### D11. Size and speed
Measured before and after: installer and Store package, memory with two and with nine active Languages, time from start to the first usable Decision, and the Decision itself. The Decision speed test uses all nine.

### D12. Key Map fixtures
The script that read the tables goes to `tools/Navpaky.KeyMapCapture` with a check against a captured Key Map, and writes the new fixtures. The C# tool cannot do it here: it loads the Layout into the session, which would touch this PC's Layouts.

### D13. A rare word of a same-script Language waits
A right word that its own list lacks can be a rare word of another Language with the same script. The Word is then corrected wrongly at once. With each further such Language this gets likelier: before this rule, the technical text of {en, ru, uk, be} and of all nine was at 0.52%, over the limit of D3.

When the typed text is no word but reads as plausible text, and the target shares its script, the Word waits for the next one if all of this holds:
- the active Layouts type at least three Languages of that script;
- the target word is at place 20,000 or later in its list and is no Learned Word;
- the target reads better than the typed text by less than 0.5 in the mean log share of letter groups.

It is corrected if the next Word is corrected to the same Layout. The rule holds at every Sensitivity: between same-script Layouts, evidence never depended on it.

Both numbers are new. D4 calls every listed word common, so it had no cut-off to reuse. They were chosen on text outside the accuracy corpus: Tatoeba sentences that the corpus does not hold (for English, Russian and Ukrainian, random words of the source lists) and 5,000 words per Language that stand in the source list below the part the profile keeps. The choice was the cheapest point of the grid with at most 0.5% false corrections of such missing words in {en, ru, uk, be}. With all nine active that artificial text stays at 0.81% (0.95% before), mostly from pairs that share no script; it is a stress test, not a limit.

Candidates on the accuracy corpus, Balanced, corrections / false corrections in points. All but the last apply whenever two Languages share a script:

| Set | Before | Rare target dropped | Every target waits | Rare target waits | Target that reads no better waits | Rare and not clearly better waits | The same, from three Languages (chosen) |
|---|---|---|---|---|---|---|---|
| en+ru+uk | 95.79 / 0.03 | 95.13 / 0.01 | 91.88 / 0.01 | 95.24 / 0.01 | 94.98 / 0.02 | 95.54 / 0.01 | 95.79 / 0.03 |
| en+ru+be | 94.92 / 0.09 | 93.81 / 0.05 | 89.79 / 0.03 | 93.95 / 0.05 | 94.11 / 0.05 | 94.64 / 0.06 | 94.92 / 0.09 |
| en+ru+uk+be | 90.63 / 0.16 | 88.47 / 0.07 | 80.55 / 0.04 | 88.86 / 0.07 | 89.03 / 0.08 | 90.08 / 0.09 | 90.08 / 0.11 |
| en+ru+kk | 90.22 / 0.02 | 89.93 / 0.01 | 88.98 / 0.01 | 90.06 / 0.01 | 90.00 / 0.02 | 90.19 / 0.02 | 90.22 / 0.02 |
| en+ru+uk+kk | 88.19 / 0.04 | 87.14 / 0.03 | 83.48 / 0.01 | 87.52 / 0.02 | 87.40 / 0.03 | 87.97 / 0.03 | 87.97 / 0.03 |
| en+ru+bg | 98.44 / 0.02 | 98.26 / 0.02 | 97.64 / 0.02 | 98.42 / 0.02 | 98.40 / 0.02 | 98.43 / 0.02 | 98.44 / 0.02 |
| en+uk+bg | 96.82 / 0.03 | 96.46 / 0.03 | 95.84 / 0.03 | 96.78 / 0.03 | 96.71 / 0.03 | 96.81 / 0.03 | 96.82 / 0.03 |
| all nine | 91.08 / 0.19 | 90.49 / 0.15 | 88.65 / 0.12 | 90.69 / 0.15 | 90.74 / 0.15 | 90.97 / 0.16 | 90.97 / 0.16 |
| technical, en+ru+uk+be | 4 of 771 | 0 | 0 | 0 | 2 | 2 | 2 |

The limit to three Languages came after the first look at the corpus, when a test showed that "привыт" no longer became "привіт" in {en, ru, uk}. The Ukrainian list comes from Wikipedia, so everyday words stand low in it ("привіт" at 43,482). That set meets its limits without the rule, and D3.2 lets none of its figures get worse. Neither number changed.

What remains: with three such Languages active, words like "привіт" wait, and stay as typed when nothing follows. A Ukrainian list of everyday language would remove most of that cost. The case the rule came from is only half solved: typed in the Russian Layout the technical word now stays, but typed in the Ukrainian one it reads clearly better as Belarusian (by 1.0) and is still corrected, two Words of 771.

## Risks / Trade-offs

- [Too little text for Kazakh, Armenian and Georgian] → the fallback of D1, then the gate.
- [Belarusian or Bulgarian with Russian and Ukrainian corrects words that are right] → the per-stream limit of D3.3.
- [Common words that look like code, such as "2e"] → only common words count, and short Words wait for the next Word.
- [No native speaker has reviewed the short words or the Language names] → stated, with a by-hand check.
- [Western Armenian spelling is less often recognised] → stated in the user guide; Learned Words help.
