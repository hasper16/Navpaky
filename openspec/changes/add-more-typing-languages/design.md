# Design

## Context

N5 (`add-typing-languages`) made a Language a folder in `data/sources`, a generated profile and a list of Layouts. N6 made AltGr and dead keys part of a Rendering. Eight of the nine new Languages share the Latin script with English and with each other, which no Language did before.

No Win32 or UIA API is added. Detection and profile loading run on the worker thread, as now.

## Evidence

**Layouts**, read from the layout tables of Windows 11 build 26300 without loading a Layout (`tools/Navpaky.KeyMapCapture/read_layout_tables.py`):

| Language | Default | Others | How its letters are typed |
|---|---|---|---|
| Polish | 00000415 Programmers | 00010415 (214) | Programmers: all nine accents with AltGr. 214: own keys, y and z swapped |
| Czech | 00000405 | 00010405 QWERTY, 00020405 Programmers | 8 letters on the digit row, ď ň ó ť with a dead key; Programmers: AltGr |
| Greek | 00000408 | 00010408, 00020408, 00060408 | accents with dead keys |
| German | 00000407 | 00010407, 00020407, 00030407, 00000807 Swiss | own keys, y and z swapped; Swiss has no ß |
| Spanish | 0000040A | 0001040A, 0000080A Latin American | accents with a dead key |
| French | 0000040C | 0001040C, 0002040C, 0000080C, 0001080C, 0000100C, 00000C0C, 00001009, 00011009 | é è ç à on the digit row; a q w z m moved |
| Italian | 00000410 | 00010410 | own keys |
| Portuguese | 00000816 (Portugal), 00000416 (Brazil) | 00010416 | accents with dead keys |
| Turkish | 0000041F Q | 0001041F F | own keys; "ı" on the I key |

**What there is to correct.** Share of tokens whose letters change when the keys are read in English (US), on small samples of our own texts: Polish (Programmers) 0%, Italian 6%, Spanish 12%, Portuguese 17%, German 19%, French 53%, Czech 58%, Turkish 71%, Greek 93%. The value of most of these Languages is the pair with Russian or Ukrainian.

**The main risk.** English typed in another Latin Layout reads as a listed Ukrainian word for 4.2 to 4.4% of the tokens, almost all of it "the", which reads "еру". Today the English Layout protects such words, because there they are words as typed.

## Goals / Non-Goals

**Goals:** the limits of D3 hold for every Language that ships; no figure of {en, ru, uk} gets worse; a word learned from the Hotkey is corrected next time.

**Non-Goals:** adding accents; the Windows input language of a plain Layout; Words with AltGr in another Layout; one Language with two scripts.

## Decisions

### D1. Word data
FrequencyWords (OpenSubtitles 2018, CC BY-SA 4.0) at the commit N5 pinned, for all. The two Portuguese lists are added up, so one profile serves both countries. Held-out text: 3,000 Tatoeba sentences per Language (CC BY 2.0 FR). `SOURCES.md` records URL, licence and SHA-256 of each file.

Thirteen English words are left out of the Greek list: they are typed in the Greek Layout there, such as "τηε" for "the".

The lists split French and Italian elisions ("l'", "c'", "dell'"). The generator drops a token that ends in an apostrophe, so the preparation step writes it without one. The rule for split contractions then accepts "l'homme" as it accepts "don't".

Fallback for a Language that misses the limits: Wikipedia counts. Not approved; it needs the owner's word first.

### D2. Letters by Language
`WordNormaliser.Normalise` takes the Language:
- Turkish: "I" is "ı" and "İ" is "i". Invariant lower case gives "i" for the first and leaves the second.
- Greek: "ς" is "σ", and the tonos is dropped, because capitals are written without it. The dialytika goes with it.
- German: "ß" is "ss", which covers capitals and Swiss spelling.
- French: "œ" and "æ" are "oe" and "ae", because most French Layouts do not type them.
- Romanian: "ş" and "ţ" are "ș" and "ț". Romanian (Legacy) types the first pair, and most of the list is written with it.
- All other accents stay: "ano" and "año" are different words.

Protected Words and the search in Settings belong to no Language and keep today's form. Whether two Renderings show the same text is also asked without a Language, so "TITLE" typed in the Turkish Layout is no evidence for English.

### D3. The accuracy gate, fixed before measuring
Balanced Sensitivity:

1. Every stream of correctly typed text of every set: at most 0.5% false corrections. This includes three new kinds: English typed in each Latin Layout, text of a Latin Language typed without its accents, and the technical text in a set without English.
2. At least 95% corrections in {ru, X} and {uk, X} for each new Latin Language, in {en, el}, and in every other Layout of the table together with Russian (Greek: with English).
3. {en, ru, uk}: every figure stays as it is or gets better.
4. Corrections between Latin Layouts ({en, X}, {en, de, fr} and so on) are printed, not limited: much of the text is the same, and much of the rest is a word as typed.
5. Sets people have: {pl, uk}, {en, pl, uk}, {en, pl, ru, uk}, {en, de, ru}, {en, de, uk}, {en, de, fr}, {en, es, pt}, {en, pl, cs}, {en, de, fr, es, it}, {en, tr, ru}, {en, el, ru} and all Languages: as in 1. The set of all Languages types only right text, because each pair of its Layouts would take minutes and no limit is on them.

Words with a key that types nothing in the other Layout (AltGr) are left out of the correction share, as since N6, and the report prints how many.

Three pairs miss 95% and ship by the owner's decision of 2026-12-24, each with its own floor in the check just under its figure: Polish (Programmers) with Ukrainian 94.13% (floor 94.1%), Czech (Programmers) with Russian 93.22% (93.2%), Romanian (Programmers) with Russian 94.67% (94.6%). A Word with an AltGr letter has no Rendering in the other Layout, so it does not confirm the short Word before it.

Any other Language that misses the gate is reported and does not ship. A Latin pair above 0.5% is left to the Hotkey.

### D4. Between Latin Layouts: the rule Cyrillic has
`SharesScript` and `IsEvidence` already say it: another letter, a listed word, and the typed text no word. With three Languages of the script a rare word waits (D13 of N5). Its two numbers were tuned on Cyrillic, so they are measured again here and change only if a limit breaks.

They hold. One rule was added: with ten or more active Languages the rare word may be of another script. With all 22 Languages, Hungarian typed without accents was 0.69% false (limit 0.5%), because "eleg" reads as Greek "ελεγ" and "megis" as Georgian "მეგის"; now it is 0.43%. The sets people have are smaller, and there the rule would only cost corrections.

### D5. Typed right in this Layout
N5 asked whether the alphabet of the Language typed in contains the alphabet of the other. That worked for Russian in the Kazakh Layout. It fails for English in the Polish Layout, because Polish has no "q", "v" and "x" while its Layout does.

Now: a Word counts as a word as typed when its text is a word of an active Language and the current Layout types every letter of that Language, dead keys and AltGr included. The question goes to the text itself, not to the Rendering of the other Layout, because the user need not have that Layout.

English is asked in every such Layout, installed or not. It becomes a target only through its own Layout. `Engine` gives its profile to the detector when a Language with Latin letters is active.

Two more cases came up while measuring:
- "lower-case" and "save-dev": the Italian "-" key is the English apostrophe. A text joined by hyphens is right as typed when each part is a word of the same Language.
- "ß" is two letters for lookups and one on screen. The rule for short Words counts the letters on screen.

Alternative: protect only the hundred most common English words. Rejected: brand names and technical words are the typical English in a German text.

### D6. Which Language a Layout means
The Language of its KLID, as now. Navpaky does not see the Windows input language of a plain Layout, so Portuguese typed with United States-International counts as the English Layout, and D5 keeps its words there. Canadian French has an English language id and is listed by name.

### D7. Split contractions
The rule accepted "a'b" when both parts are listed, and Turkish made it a source of errors: "bir" typed in Turkish reads "b'r" in English (US). Now a split contraction has exactly two parts, one of them is a word by itself, and the shorter one is among the 5,000 most common entries. Greek, Georgian and Armenian have no apostrophe inside a word, so there the rule does not hold at all.

First plan: a list of the Languages whose word lists are split. Dropped after measuring, because Belarusian, Ukrainian and Hebrew got worse.

Between two Layouts of one script a letter must not become an apostrophe when the other Language has that letter too: "beni" in Turkish is no English "ben'". A letter that the other Language lacks may: "donät" in German is "don't". Between scripts this rule is not used, because there it lost English contractions typed in Ukrainian.

A capital letter may stand where the other Layout has an apostrophe: in Canadian French it is typed with Shift.

### D8. Learning a rare word
`Decision` says whether the Word waits only because its target may be a coincidence (D13 of N5). That depends on the typed text, both Layouts and the active Languages, so only the detector can answer. On a Manual Correction the engine asks the detector, and when the Word would have waited for that reason and towards that Layout, its Rendering is learned.

A Correction to a Learned Word refreshes it also when the profile has the word. Today such words are skipped there, so they would be the first to leave a full list. Undo already removes a Learned Word and needs no change.

### D9. Version 1.0.0
`learnedMore` and the skip per entry (D9 of N5) already cover new Languages. A test holds it for one of them.

### D10. Leftovers of N6
- An ignored Word keeps no Keystrokes, so a dead key left waiting in it was not seen. The engine follows whether a dead key waits by the last keys, not by the Keystrokes the Word keeps.
- The Incident log test waits for the log itself instead of two seconds.

### D11. The optional Ukrainian list
The FrequencyWords list of Ukrainian is about 40% Russian and drops apostrophes. It may only raise words that the Wikipedia list already has. It is kept only when no figure of {en, ru, uk} gets worse, in any stream.

Result: not kept. Raising the counts of the words that the Russian list does not have adds 80 Corrections under Balanced and breaks nothing there, but under Cautious Russian typed in the Ukrainian Layout loses 8 of 1,492.

## Risks / Trade-offs

- [Word lists from subtitles hold English and names] → the same source passed for Bulgarian and Hebrew; the gate decides.
- [Languages with many word forms: Czech, Greek, Turkish] → the gate, then a question to the owner about Wikipedia data.
- [Two Latin Languages with the same word on different keys] → such a Word is ambiguous and waits, as now.
- [A learned rare word is corrected where the original was right] → one Undo removes it and protects the typed text.
- [No native speaker has reviewed short words and names] → stated, with a by-hand check.
