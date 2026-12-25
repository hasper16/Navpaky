# Detection accuracy

How well the wrong-layout Decision works on held-out text, measured by `tools/Navpaky.Accuracy` (design D7 of `add-language-scorer`). The spec `wrong-layout-detection` requires, under Balanced Sensitivity, at most 0.5% false corrections and, between Languages of different scripts, at least 95% corrections.

## Run it

From the repository root:

```bash
dotnet run --project tools/Navpaky.Accuracy -c Release -- data/accuracy tests/fixtures/keymaps
```

Add `--sample <n>` to read only the first `n` sentences per Language, and `--check` to exit with code 1 when Balanced breaks the spec limits. CI checks the full corpus, because a small sample can break the limit of one Language by chance. `--set <name>` measures one set of Layouts, such as `en+he`. The counts are deterministic; the latency figures depend on the machine.

## What it measures

- **Corpus**: 3,000 Tatoeba sentences per Language and a technical, mixed-language set (`data/accuracy/SOURCES.md`). None of it is used to build Language Profiles.
- **Sets of active Layouts** (`tools/Navpaky.Accuracy/LayoutSet.cs`): English (US), Russian and Ukrainian (Enhanced), the set every version has measured; each Layout of each further Language with a Language of another script (English, or Russian and Ukrainian for Latin letters); and Languages people have installed together. The Key Maps come from Windows' own layout files.
- **Limits**: each correctly typed stream of a set has at most 0.5% false corrections, so one Language cannot hide behind the others, and the set has at least 95% corrections. Three pairs have their own floor instead, by the owner's decision: Polish (Programmers) with Ukrainian 94.1%, Czech (Programmers) with Russian 93.2%, Romanian (Programmers) with Russian 94.6%. In a set of Languages that share a script the typed text is often a word itself, so there the corrections are only reported.
- **Correctly typed text** also covers English typed in each other Latin Layout, and texts of the Latin Languages and Greek typed without their accents. The set of all Languages types only such right text.
- **No key**: words with a character the Layout cannot type are left out and counted, such as a Latin "i" in a Kazakh sentence. Armenian "։" is typed as a colon where it has no key.
- **AltGr and dead keys** are typed as a user would type them. A Space that only completes a dead key of the active Layout joins the Word to the next one, as in the app; a user whose own Layout has the dead key types a second Space. A wrong-layout Word with an AltGr key that types nothing in the active Layout is not counted, because that key ends the Word there.
- **Correctly typed Words**: each sentence typed in its own Layout; Latin words of the technical set typed in English (US). A false correction is any Correction of such a Word.
- **Wrong-layout Words**: each sentence typed with its own Layout's keys while another Layout is active. A Word counts only when it reads differently there (most Russian words read the same in Ukrainian). It is corrected when a Correction, direct or through deferral, makes it the intended text.
- **Streams**: each source Language and Layout pair is typed as one continuous stream, so a deferred last Word of a sentence can be confirmed by the next sentence.
- Thresholds live in `DetectionThresholds` and the score calibration in `RenderingScorer`.

## Tuning record

| Run | Balanced corrections | Balanced false corrections |
|---|---:|---:|
| Initial design values | 74.77% | 0.01% |
| Same-script Renderings without evidence dropped before ambiguity | 76.31% | 0.02% |
| Success counted as the intended text | 78.97% | 0.02% |
| Deferred Word confirmed by any Layout it reads in | 81.29% | 0.02% |
| Edge punctuation not code-like; two word Renderings defer | 90.03% | 0.02% |
| Split English contractions are words | 92.36% | 0.03% |
| Valid current word with another word Rendering defers | 95.08% | 0.03% |
| Balanced defers weak letter evidence | 95.80% | 0.03% |
| Letters on digit, slash and Shift keys; six more Languages (`add-typing-languages`) | 95.79% | 0.03% |
| Stricter split contractions, apostrophes and hyphens; 13 more Languages (`add-more-typing-languages`) | 95.94% | 0.02% |

The gibberish ceiling (0.35) barely matters: 0.10 gives 95.93%, 0.50 gives 95.64%, with the same false corrections, so it keeps its initial value. Most remaining misses are Russian typed in a Ukrainian Layout (and back), where the typed text is often itself a word ("ті" for "ты"), and short Words whose run the next Word does not confirm.

## Typos

How well Typo Corrections work (change `correct-typos`, spec `typo-correction`). `--typos` adds these measures, and `--check` then covers them; CI passes both:

```bash
dotnet run --project tools/Navpaky.Accuracy -c Release -- data/accuracy tests/fixtures/keymaps --typos --check
```

Each Language is measured with only its own Layout active, the hardest case for right text, and English known as always. A mistyped Word counts with every typo of its kind it can have, all equally likely. Real typos are not equally likely, so "corrected" compares rules and promises no share to users. The word lists come from subtitles and hold some common misspellings, such as "becuase"; they count as words and are not corrected.

| Limit | Value |
|---|---|
| Right Words changed, and right Words of technical English prose (`data/accuracy/prose.txt`) | at most 0.05% |
| Right Words of a related Language that is not active, typed in this Layout | at most 0.25% |
| Typos of the same kind changed to another word | at most 0.2% |
| Typos of other sorts changed to another word | at most 0.6% in Ukrainian, 2.5% in English |
| Swapped letters corrected | at least 30% in Ukrainian, 42% in English |
| English, Russian and Ukrainian with every kind on | the limits of the wrong-layout Decision |

| Language | Kind | Right Words changed | Worst related Language | Typos corrected | Changed to another word |
|---|---|---:|---|---:|---:|
| en | swapped letters | 0.00% | cs 0.19% | 46.46% | 0.00% |
| en | neighbouring key | 0.00% | ro 0.08% | 22.01% | 0.02% |
| ru | swapped letters | 0.00% | bg 0.12% | 51.93% | 0.00% |
| uk | swapped letters | 0.02% | ru 0.06% | 33.63% | 0.02% |
| uk | neighbouring key | 0.01% | ru 0.03% | 10.89% | 0.01% |
| uk | "е" and "и" | 0.00% | ru 0.04% | 16.57% | 0.00% |
| be | swapped letters | 0.01% | ru 0.01% | 30.87% | 0.03% |
| bg | swapped letters | 0.01% | ru 0.09% | 47.52% | 0.00% |
| kk | swapped letters | 0.00% | bg 0.01% | 36.64% | 0.04% |
| hy | swapped letters | 0.01% | – | 36.71% | 0.01% |
| pl | swapped letters | 0.00% | tr 0.04% | 50.41% | 0.00% |
| cs | swapped letters | 0.01% | pl 0.16% | 47.63% | 0.00% |
| el | swapped letters | 0.01% | – | 49.17% | 0.01% |
| de | swapped letters | 0.00% | pl 0.06% | 46.71% | 0.01% |
| es | swapped letters | 0.00% | ro 0.14% | 47.30% | 0.01% |
| fr | swapped letters | 0.01% | pt 0.20% | 45.21% | 0.00% |
| it | swapped letters | 0.00% | ro 0.12% | 51.72% | 0.00% |
| pt | swapped letters | 0.00% | es 0.16% | 52.23% | 0.02% |
| tr | swapped letters | 0.01% | ro 0.05% | 47.98% | 0.02% |
| sk | swapped letters | 0.00% | lt 0.11% | 40.97% | 0.00% |
| hu | swapped letters | 0.01% | pt 0.05% | 45.40% | 0.01% |
| ro | swapped letters | 0.00% | pt 0.12% | 48.63% | 0.01% |
| lt | swapped letters | 0.01% | it 0.03% | 50.20% | 0.02% |

Technical prose: 3 of 40,021 Words changed by swapped letters, 1 by the neighbouring key.

Typos of other sorts, changed to another word:

| Language | Kind | Letter left out | Doubled | Any other letter | Extra letter |
|---|---|---:|---:|---:|---:|
| en | swapped letters | 0.83% | 0.98% | 1.03% | 1.97% |
| en | neighbouring key | 0.80% | 0.75% | 1.58% | 1.16% |
| uk | swapped letters | 0.31% | 0.43% | 0.11% | 0.25% |
| uk | neighbouring key | 0.54% | 0.15% | 0.29% | 0.16% |
| uk | "е" and "и" | 0.08% | 0.00% | 0.04% | 0.01% |

With every kind on, English, Russian and Ukrainian together still have 95.94% corrections and 0.03% false corrections. A Decision with the typo search has a p99 of about 0.012 ms.

**Ukrainian neighbouring key.** The first draft of the rule also took the more common of two candidates, as in English. Over all possible typos it turned 0.65% of the Words with a letter left out into another word, above the 0.6% limit. Only a single candidate counts now: 0.54%. That costs about one point of the typos corrected, which leaves 10.9%.

### Fresh Ukrainian text

The rules were chosen on the corpus above, so commit 7fc0547 froze them and they were measured once on text they had never seen: the Tatoeba export of Ukrainian sentences of 2026-12-19 (CC BY 2.0 FR, SHA-256 `60140988f498a433ffb03e5e17c80047e480d0e72ebfcef8e7d33d7096801aae`). Of its 188,981 sentences, 3,000 were left out because they are in `data/accuracy` by id, 66 by text, 1,481 because they have one Word and 1,927 because they repeat; 182,507 sentences with 904,382 Words remained. The file is not in the repository and was deleted afterwards.

| Kind | Right Words changed | Typos corrected | Changed to another word | Letter left out | Doubled | Any other letter | Extra letter |
|---|---:|---:|---:|---:|---:|---:|---:|
| swapped letters | 0.047% | 33.71% | 0.03% | 0.33% | 0.43% | 0.12% | 0.25% |
| neighbouring key | 0.02% | 11.07% | 0.01% | 0.54% | 0.15% | 0.28% | 0.17% |
| "е" and "и" | 0.01% | 16.45% | 0.00% | 0.07% | 0.00% | 0.04% | 0.01% |

Every limit for typos holds. Swapped letters come close to one: 425 right Words changed, 0.047% against 0.05%. Of these Words, 0.02% change in the Belarusian Layout.

The same run also printed the corrections of English, Russian and Ukrainian together as 89.85%, below the 95% of the wrong-layout Decision. That is the mix of this text, not the typo rules: almost all of it is Ukrainian, and Ukrainian typed in the Russian Layout is corrected least. Per stream the shares match the corpus (Ukrainian typed in English 93.22% against 93.51%, in Russian 74.17% against 73.26%), and only 29 Typo Corrections fell on wrong-layout Words. False corrections were 0.14%.

## Every set, Balanced

"Worst Language" is the highest share of correctly typed Words corrected in one Language's text; "Weakest pair" is the wrong-layout stream corrected least.

| Set | Corrections | False corrections | Worst Language | Technical text | Weakest pair |
|---|---:|---:|---|---:|---|
| en+ru+uk | 95.94% | 0.02% | uk 0.06% | 0.00% | ru typed in uk 61.35% |
| en+be | 98.02% | 0.03% | be 0.07% | 0.00% | be typed in en 96.18% |
| en+bg | 99.22% | 0.02% | en 0.03% | 0.00% | bg typed in en 98.97% |
| en+kk | 95.34% | 0.01% | kk 0.03% | 0.00% | kk typed in en 90.10% |
| en+ka | 96.11% | 0.26% | en 0.33% | 0.00% | ka typed in en 90.50% |
| en+hy | 96.44% | 0.03% | hy 0.08% | 0.00% | hy typed in en 91.72% |
| en+he | 99.07% | 0.02% | he 0.05% | 0.00% | he typed in en 98.68% |
| en+el | 98.85% | 0.02% | el (no accents) 0.06% | 0.27% | el typed in en 98.45% |
| ru+pl | 95.74% | 0.00% | pl (no accents) 0.01% | 0.00% | pl typed in ru 89.44% |
| ru+cs | 98.15% | 0.02% | cs (no accents) 0.08% | 0.00% | cs typed in ru 97.29% |
| ru+de | 99.30% | 0.00% | ru 0.00% | 0.00% | ru typed in de 99.03% |
| ru+es | 98.88% | 0.00% | ru 0.00% | 0.00% | es typed in ru 98.80% |
| ru+fr | 97.09% | 0.00% | ru 0.01% | 0.00% | fr typed in ru 95.82% |
| ru+it | 99.26% | 0.00% | ru 0.00% | 0.00% | ru typed in it 98.84% |
| ru+pt | 99.01% | 0.00% | pt (no accents) 0.00% | 0.00% | ru typed in pt 98.86% |
| ru+tr | 98.85% | 0.00% | tr (no accents) 0.01% | 0.00% | tr typed in ru 98.67% |
| ru+sk | 97.04% | 0.00% | sk 0.01% | 0.00% | sk typed in ru 94.73% |
| ru+hu | 97.63% | 0.02% | hu (no accents) 0.04% | 0.00% | hu typed in ru 96.40% |
| ru+ro | 99.45% | 0.00% | ru 0.00% | 0.00% | ru typed in ro 99.41% |
| ru+lt | 97.97% | 0.00% | ru 0.00% | 0.00% | lt typed in ru 96.50% |
| uk+pl | 94.13% | 0.00% | uk 0.01% | 0.00% | pl typed in uk 89.51% |
| uk+cs | 97.12% | 0.02% | cs (no accents) 0.07% | 0.00% | uk typed in cs 96.97% |
| uk+de | 98.53% | 0.00% | uk 0.03% | 0.00% | uk typed in de 96.99% |
| uk+es | 98.08% | 0.00% | uk 0.03% | 0.00% | uk typed in es 97.06% |
| uk+fr | 95.94% | 0.01% | uk 0.03% | 0.00% | fr typed in uk 95.79% |
| uk+it | 98.13% | 0.01% | uk 0.03% | 0.00% | uk typed in it 96.23% |
| uk+pt | 97.99% | 0.01% | uk 0.04% | 0.00% | uk typed in pt 96.23% |
| uk+tr | 98.36% | 0.00% | uk 0.02% | 0.00% | uk typed in tr 97.08% |
| uk+sk | 95.88% | 0.00% | sk 0.01% | 0.00% | sk typed in uk 94.71% |
| uk+hu | 96.97% | 0.01% | hu (no accents) 0.04% | 0.00% | uk typed in hu 96.90% |
| uk+ro | 98.55% | 0.01% | uk 0.03% | 0.00% | uk typed in ro 97.22% |
| uk+lt | 96.82% | 0.00% | uk 0.00% | 0.00% | lt typed in uk 96.51% |
| en+pl | – | 0.00% | en 0.00% | 0.00% | en typed in pl 0.00% |
| en+cs | 81.03% | 0.02% | cs (no accents) 0.08% | 0.00% | en typed in cs 71.42% |
| en+de | 70.53% | 0.00% | en 0.00% | 0.00% | de typed in en 65.46% |
| en+es | 58.91% | 0.01% | es 0.04% | 0.00% | es typed in en 53.19% |
| en+fr | 79.04% | 0.00% | fr (no accents) 0.00% | 0.00% | en typed in fr 77.95% |
| en+it | 43.70% | 0.00% | it 0.01% | 0.00% | it typed in en 23.92% |
| en+pt | 68.48% | 0.00% | pt 0.00% | 0.00% | pt typed in en 66.76% |
| en+tr | 76.45% | 0.00% | en 0.00% | 0.00% | en typed in tr 74.52% |
| en+sk | 76.83% | 0.01% | sk 0.04% | 0.00% | en typed in sk 71.54% |
| en+hu | 77.06% | 0.04% | hu (no accents) 0.14% | 0.00% | en typed in hu 73.02% |
| en+ro | 75.08% | 0.01% | ro 0.03% | 0.00% | ro typed in en 70.64% |
| en+lt | 74.14% | 0.01% | lt 0.04% | 0.00% | en typed in lt 40.48% |
| en+bg(00000402) | 99.22% | 0.02% | en 0.03% | 0.00% | bg typed in en 98.95% |
| en+bg(00020402) | 98.40% | 0.03% | bg 0.05% | 0.00% | bg typed in en 97.82% |
| en+bg(00040402) | 98.06% | 0.02% | bg 0.03% | 0.00% | bg typed in en 97.22% |
| en+ka(00000437) | 98.43% | 0.01% | ka 0.02% | 0.00% | ka typed in en 96.57% |
| en+ka(00020437) | 98.18% | 0.05% | ka 0.13% | 0.00% | ka typed in en 95.85% |
| en+ka(00030437) | 97.57% | 0.10% | ka 0.29% | 0.00% | ka typed in en 94.00% |
| en+hy(0003042B) | 98.15% | 0.01% | hy 0.03% | 0.00% | hy typed in en 96.16% |
| en+hy(0000042B) | 97.89% | 0.02% | hy 0.06% | 0.00% | hy typed in en 96.18% |
| en+hy(0001042B) | 98.07% | 0.03% | hy 0.06% | 0.00% | hy typed in en 96.36% |
| en+he(0000040D) | 99.07% | 0.02% | he 0.05% | 0.00% | he typed in en 98.68% |
| en+he(0003040D) | 99.30% | 0.01% | he 0.02% | 0.27% | he typed in en 98.83% |
| en+ru(00020419) | 97.24% | 0.03% | ru 0.05% | 0.00% | ru typed in en 95.87% |
| en+el(00010408) | 98.69% | 0.02% | el (no accents) 0.06% | 0.27% | el typed in en 98.32% |
| en+el(00020408) | 98.83% | 0.02% | el (no accents) 0.06% | 0.27% | el typed in en 98.43% |
| en+el(00060408) | 98.83% | 0.02% | el (no accents) 0.05% | 0.27% | el typed in en 98.39% |
| ru+pl(00010415) | 98.99% | 0.00% | ru 0.00% | 0.00% | pl typed in ru 98.94% |
| ru+cs(00010405) | 98.14% | 0.01% | cs (no accents) 0.05% | 0.00% | cs typed in ru 97.27% |
| ru+cs(00020405) | 93.22% | 0.01% | cs (no accents) 0.05% | 0.00% | cs typed in ru 82.28% |
| ru+de(00010407) | 99.30% | 0.00% | ru 0.00% | 0.00% | ru typed in de 99.03% |
| ru+de(00020407) | 99.30% | 0.00% | ru 0.00% | 0.00% | ru typed in de 99.03% |
| ru+de(00030407) | 98.83% | 0.00% | ru 0.00% | 0.00% | de typed in ru 98.68% |
| ru+de(00000807) | 99.16% | 0.00% | ru 0.00% | 0.00% | ru typed in de 99.02% |
| ru+es(0001040A) | 99.10% | 0.00% | ru 0.00% | 0.00% | es typed in ru 98.88% |
| ru+es(0000080A) | 98.88% | 0.00% | ru 0.00% | 0.00% | es typed in ru 98.80% |
| ru+fr(0001040C) | 96.93% | 0.00% | ru 0.01% | 0.00% | fr typed in ru 95.68% |
| ru+fr(0002040C) | 95.82% | 0.00% | ru 0.00% | 0.00% | fr typed in ru 93.39% |
| ru+fr(0000080C) | 97.18% | 0.00% | ru 0.01% | 0.00% | fr typed in ru 95.98% |
| ru+fr(0001080C) | 97.18% | 0.00% | ru 0.01% | 0.00% | fr typed in ru 95.98% |
| ru+fr(0000100C) | 97.73% | 0.00% | ru 0.00% | 0.00% | fr typed in ru 96.72% |
| ru+fr(00000C0C) | 98.12% | 0.00% | ru 0.00% | 0.00% | fr typed in ru 97.13% |
| ru+fr(00001009) | 97.79% | 0.00% | ru 0.00% | 0.00% | fr typed in ru 96.68% |
| ru+fr(00011009) | 97.97% | 0.00% | ru 0.00% | 0.00% | fr typed in ru 97.14% |
| ru+it(00010410) | 99.26% | 0.00% | ru 0.00% | 0.00% | ru typed in it 98.84% |
| ru+pt(00000416) | 98.69% | 0.00% | pt (no accents) 0.00% | 0.00% | pt typed in ru 98.20% |
| ru+pt(00010416) | 98.69% | 0.00% | pt (no accents) 0.00% | 0.00% | pt typed in ru 98.20% |
| ru+tr(0001041F) | 98.56% | 0.01% | tr (no accents) 0.02% | 0.00% | ru typed in tr 97.70% |
| ru+sk(0001041B) | 97.04% | 0.00% | sk 0.01% | 0.00% | sk typed in ru 94.71% |
| ru+hu(0001040E) | 97.98% | 0.02% | hu (no accents) 0.04% | 0.00% | hu typed in ru 96.94% |
| ru+ro(00000418) | 97.16% | 0.00% | ru 0.00% | 0.00% | ro typed in ru 95.44% |
| ru+ro(00020418) | 94.67% | 0.00% | ru 0.00% | 0.00% | ro typed in ru 88.92% |
| ru+lt(00000427) | 98.67% | 0.02% | en in lt 0.06% | 0.19% | ru typed in lt 98.02% |
| ru+lt(00020427) | 99.18% | 0.00% | ru 0.00% | 0.00% | ru typed in lt 98.95% |
| en+cs+sk | 77.75% | 0.01% | sk 0.04% | 0.00% | en typed in sk 71.13% |
| en+hu+ro | 75.53% | 0.01% | hu 0.06% | 0.00% | ro typed in en 69.65% |
| en+ru+ka | 96.94% | 0.18% | en 0.33% | 0.00% | ka typed in ru 89.08% |
| en+ru+hy | 97.42% | 0.02% | hy 0.09% | 0.00% | hy typed in en 91.71% |
| en+ru+he | 99.01% | 0.02% | he 0.05% | 0.00% | he typed in en 98.56% |
| en+ru+be | 95.05% | 0.09% | be 0.21% | 0.35% | be typed in ru 59.42% |
| en+ru+uk+be | 90.35% | 0.10% | be 0.25% | 0.26% | ru typed in uk 56.50% |
| en+ru+kk | 90.20% | 0.02% | kk 0.10% | 0.00% | ru typed in kk 10.03% |
| en+ru+uk+kk | 88.06% | 0.02% | kk 0.08% | 0.00% | ru typed in kk 9.41% |
| en+ru+bg | 98.45% | 0.01% | en 0.03% | 0.00% | ru typed in bg 95.86% |
| en+uk+bg | 96.84% | 0.03% | uk 0.05% | 0.00% | uk typed in bg 85.99% |
| en+pl+uk | 96.79% | 0.01% | uk 0.04% | 0.00% | en typed in pl 0.00% |
| en+pl+ru+uk | 95.08% | 0.01% | uk 0.06% | 0.00% | en typed in pl 0.00% |
| en+de+ru | 96.78% | 0.00% | en 0.00% | 0.00% | de typed in en 65.46% |
| en+de+uk | 95.89% | 0.01% | uk 0.05% | 0.00% | de typed in en 65.46% |
| en+tr+ru | 94.17% | 0.00% | tr (no accents) 0.01% | 0.00% | en typed in tr 74.51% |
| en+el+ru | 98.67% | 0.02% | el (no accents) 0.06% | 0.18% | el typed in ru 96.52% |
| en+de+fr | 76.34% | 0.00% | fr (no accents) 0.00% | 0.00% | de typed in en 64.07% |
| en+es+pt | 65.13% | 0.01% | es 0.04% | 0.00% | es typed in en 52.27% |
| en+pl+cs | 79.46% | 0.01% | cs (no accents) 0.06% | 0.00% | en typed in pl 0.00% |
| en+de+fr+es+it | 73.21% | 0.01% | es 0.03% | 0.00% | it typed in en 20.95% |
| en+ru+uk+be+bg+kk+ka+hy+he | 91.29% | 0.15% | en 0.36% | 0.26% | ru typed in kk 8.47% |
| all 22 Languages | – | 0.18% | ka 0.47% | 0.39% | – |

What the figures say:

- With English alone, or with Russian and Ukrainian for the Languages with Latin letters, every Language meets both limits in every Layout, except three: Polish (Programmers) with Ukrainian, Czech (Programmers) and Romanian (Programmers) with Russian. These type their accents with AltGr. A Word with such a letter cannot be corrected, so it cannot confirm the short Word before it either. Without the Words typed with AltGr the three reach 98.06%, 99.04% and 99.34%.
- Between English and another Language with Latin letters 44% to 81% of the wrong-layout Words are corrected; the others are often words as typed or lack only an accent. English (US) and Polish (Programmers) put every letter on the same key, so there is nothing to correct.
- Since `support-altgr-and-dead-keys`, words with AltGr or dead keys are typed too, such as an Armenian one that ends with a colon, so "No key" fell and slightly more correctly typed Words are counted. In Russian - Mnemonic "с", "й", "ц" and "ы" are dead keys, and that Layout meets the limits.
- Between Languages with a shared alphabet, many wrong-layout Words are words as typed and stay. Russian typed in the Kazakh Layout is corrected least: that Layout has every Russian letter, so most such text is right as typed or differs only in punctuation. Correctly typed text stays below 0.5% in every Language.
- With three or more Languages of one script active, a rare word waits for the next Word (design D13 of `add-typing-languages`). This brings the technical text of the two sets with Belarusian beside Russian and Ukrainian from 0.52% to 0.26% and costs at most 0.55 points of corrections. The words that wait include everyday ones: the Ukrainian list comes from Wikipedia, where "привіт" is rare.
- The rules for letters on digit, slash and Shift keys were chosen while watching these figures, so the held-out text is not fully unseen by the rules. The word lists do not contain it.

## Latest report: English, Russian and Ukrainian

### Cautious

False corrections: 1 of 55610 correctly typed Words (0.00 %)
Corrections: 79999 of 84160 wrong-layout Words (95.06 %)
Decision latency: p50 0.012 ms, p99 0.060 ms

| Stream | Words | Corrected | Share | No key |
|---|---:|---:|---:|---:|
| en typed correctly | 23050 | 0 | 0.00 % | 22 |
| en typed in ru | 23025 | 22911 | 99.50 % | 22 |
| en typed in uk | 23025 | 22894 | 99.43 % | 22 |
| ru typed correctly | 16963 | 0 | 0.00 % | 130 |
| ru typed in en | 16889 | 16715 | 98.97 % | 130 |
| ru typed in uk | 2740 | 1492 | 54.45 % | 130 |
| uk typed correctly | 14826 | 1 | 0.01 % | 124 |
| uk typed in en | 14790 | 13795 | 93.27 % | 124 |
| uk typed in ru | 3691 | 2192 | 59.39 % | 124 |
| technical | 771 | 0 | 0.00 % | 0 |

Most frequent problems:

```text
  110  miss   ru typed in uk: "Ті" kept, meant "Ты"
  110  miss   ru typed in uk: "ті" kept, meant "ты"
   98  miss   uk typed in en: "oj" kept, meant "що"
   87  miss   ru typed in uk: "Ві" kept, meant "Вы"
   80  miss   ru typed in uk: "бі" kept, meant "бы"
   80  miss   uk typed in ru: "Меры" kept, meant "Мері"
   70  miss   ru typed in uk: "ві" kept, meant "вы"
   69  miss   ru typed in uk: "Мі" kept, meant "Мы"
   58  miss   uk typed in en: "p" kept, meant "з"
   57  miss   uk typed in en: "Z" kept, meant "Я"
   52  miss   ru typed in uk: "біл" kept, meant "был"
   44  miss   ru typed in uk: "е'" kept, meant "её"
   41  miss   ru typed in uk: "біло" kept, meant "было"
   41  miss   uk typed in ru: "мены" kept, meant "мені"
   37  miss   ru typed in uk: "ещ'" kept, meant "ещё"
   37  miss   uk typed in en: "yt" kept, meant "не"
   36  miss   ru typed in uk: "мі" kept, meant "мы"
   35  miss   uk typed in ru: "э" kept, meant "є"
   33  miss   uk typed in ru: "ы" kept, meant "і"
   32  miss   uk typed in ru: "Мены" kept, meant "Мені"
   31  miss   uk typed in ru: "Меры." kept, meant "Мері."
   30  miss   uk typed in ru: "тобы" kept, meant "тобі"
   28  miss   ru typed in uk: "біла" kept, meant "была"
   28  miss   uk typed in ru: "выд" kept, meant "від"
   25  miss   uk typed in ru: "подобаэться" kept, meant "подобається"
   20  miss   uk typed in ru: "хотыла" kept, meant "хотіла"
   18  miss   uk typed in en: "]]" kept, meant "її"
   18  miss   uk typed in en: "nb" kept, meant "ти"
   18  miss   uk typed in en: "z" kept, meant "я"
   18  miss   uk typed in ru: "мый" kept, meant "мій"
   18  miss   uk typed in ru: "ъъ" kept, meant "її"
   16  miss   uk typed in en: "Oj" kept, meant "Що"
   14  miss   uk typed in en: "Nb" kept, meant "Ти"
   13  miss   uk typed in en: "db" kept, meant "ви"
   13  miss   uk typed in en: "wt" kept, meant "це"
   13  miss   uk typed in en: "yf" kept, meant "на"
   12  miss   uk typed in en: "Vths" became "Меры", meant "Мері"
   12  miss   uk typed in ru: "Бостоны." kept, meant "Бостоні."
   12  miss   uk typed in ru: "зы" kept, meant "зі"
   11  miss   uk typed in en: "'" became "э", meant "є"
   11  miss   uk typed in en: "Vths/" became "Меры.", meant "Мері."
   11  miss   uk typed in en: "w." kept, meant "цю"
   10  miss   en typed in uk: "еру" kept, meant "the"
   10  miss   ru typed in en: "b" kept, meant "и"
   10  miss   uk typed in en: "dsl" kept, meant "від"
   10  miss   uk typed in en: "e" kept, meant "у"
   10  miss   uk typed in ru: "знаэте," kept, meant "знаєте,"
   10  miss   uk typed in ru: "ыз" kept, meant "із"
    9  miss   en typed in uk: "ещ" kept, meant "to"
    9  miss   ru typed in en: "c" kept, meant "с"
```

### Balanced

False corrections: 10 of 55610 correctly typed Words (0.02 %)
Corrections: 80739 of 84160 wrong-layout Words (95.94 %)
Decision latency: p50 0.008 ms, p99 0.029 ms

| Stream | Words | Corrected | Share | No key |
|---|---:|---:|---:|---:|
| en typed correctly | 23050 | 0 | 0.00 % | 22 |
| en typed in ru | 23025 | 22911 | 99.50 % | 22 |
| en typed in uk | 23025 | 22894 | 99.43 % | 22 |
| ru typed correctly | 16963 | 1 | 0.01 % | 130 |
| ru typed in en | 16889 | 16719 | 98.99 % | 130 |
| ru typed in uk | 2740 | 1681 | 61.35 % | 130 |
| uk typed correctly | 14826 | 9 | 0.06 % | 124 |
| uk typed in en | 14790 | 13830 | 93.51 % | 124 |
| uk typed in ru | 3691 | 2704 | 73.26 % | 124 |
| technical | 771 | 0 | 0.00 % | 0 |

Most frequent problems:

```text
  110  miss   ru typed in uk: "ті" kept, meant "ты"
  109  miss   ru typed in uk: "Ті" kept, meant "Ты"
   98  miss   uk typed in en: "oj" kept, meant "що"
   84  miss   ru typed in uk: "Ві" kept, meant "Вы"
   80  miss   ru typed in uk: "бі" kept, meant "бы"
   79  miss   uk typed in ru: "Меры" kept, meant "Мері"
   69  miss   ru typed in uk: "ві" kept, meant "вы"
   68  miss   ru typed in uk: "Мі" kept, meant "Мы"
   58  miss   uk typed in en: "p" kept, meant "з"
   52  miss   uk typed in en: "Z" kept, meant "Я"
   48  miss   ru typed in uk: "біл" kept, meant "был"
   44  miss   ru typed in uk: "е'" kept, meant "её"
   41  miss   ru typed in uk: "біло" kept, meant "было"
   36  miss   ru typed in uk: "ещ'" kept, meant "ещё"
   36  miss   ru typed in uk: "мі" kept, meant "мы"
   35  miss   uk typed in en: "yt" kept, meant "не"
   34  miss   uk typed in ru: "э" kept, meant "є"
   33  miss   uk typed in ru: "ы" kept, meant "і"
   29  miss   uk typed in ru: "тобы" kept, meant "тобі"
   28  miss   ru typed in uk: "біла" kept, meant "была"
   28  miss   uk typed in ru: "Меры." kept, meant "Мері."
   28  miss   uk typed in ru: "выд" kept, meant "від"
   18  miss   uk typed in en: "]]" kept, meant "її"
   18  miss   uk typed in en: "nb" kept, meant "ти"
   18  miss   uk typed in en: "z" kept, meant "я"
   18  miss   uk typed in ru: "ъъ" kept, meant "її"
   16  miss   uk typed in en: "Oj" kept, meant "Що"
   14  miss   uk typed in en: "Nb" kept, meant "Ти"
   13  miss   uk typed in en: "db" kept, meant "ви"
   13  miss   uk typed in en: "wt" kept, meant "це"
   12  miss   uk typed in en: "Vths" became "Меры", meant "Мері"
   12  miss   uk typed in en: "yf" kept, meant "на"
   12  miss   uk typed in ru: "зы" kept, meant "зі"
   11  miss   uk typed in en: "'" became "э", meant "є"
   11  miss   uk typed in en: "Vths/" became "Меры.", meant "Мері."
   10  miss   en typed in uk: "еру" kept, meant "the"
   10  miss   ru typed in en: "b" kept, meant "и"
   10  miss   uk typed in en: "dsl" kept, meant "від"
   10  miss   uk typed in en: "e" kept, meant "у"
   10  miss   uk typed in en: "w." kept, meant "цю"
   10  miss   uk typed in ru: "ыз" kept, meant "із"
    9  miss   en typed in uk: "ещ" kept, meant "to"
    9  miss   ru typed in en: "c" kept, meant "с"
    9  miss   uk typed in en: "s" kept, meant "і"
    8  miss   ru typed in uk: "не'" kept, meant "неё"
    8  miss   uk typed in ru: "Всы" kept, meant "Всі"
    8  miss   uk typed in ru: "ъм" kept, meant "їм"
    7  miss   en typed in ru: "ещ" kept, meant "to"
    7  miss   en typed in ru: "шт" kept, meant "in"
    7  miss   en typed in uk: "шт" kept, meant "in"
```

### Aggressive

False corrections: 45 of 55610 correctly typed Words (0.08 %)
Corrections: 81542 of 84160 wrong-layout Words (96.89 %)
Decision latency: p50 0.009 ms, p99 0.035 ms

| Stream | Words | Corrected | Share | No key |
|---|---:|---:|---:|---:|
| en typed correctly | 23050 | 5 | 0.02 % | 22 |
| en typed in ru | 23025 | 22851 | 99.24 % | 22 |
| en typed in uk | 23025 | 22836 | 99.18 % | 22 |
| ru typed correctly | 16963 | 7 | 0.04 % | 130 |
| ru typed in en | 16889 | 16677 | 98.74 % | 130 |
| ru typed in uk | 2740 | 2096 | 76.50 % | 130 |
| uk typed correctly | 14826 | 27 | 0.18 % | 124 |
| uk typed in en | 14790 | 14263 | 96.44 % | 124 |
| uk typed in ru | 3691 | 2819 | 76.37 % | 124 |
| technical | 771 | 6 | 0.78 % | 0 |

Most frequent problems:

```text
  110  miss   ru typed in uk: "ті" kept, meant "ты"
  105  miss   ru typed in uk: "Ті" kept, meant "Ты"
   79  miss   uk typed in ru: "Меры" kept, meant "Мері"
   65  miss   en typed in ru: "Яшкш" kept, meant "Ziri"
   65  miss   en typed in uk: "Яшкш" kept, meant "Ziri"
   46  miss   ru typed in uk: "біл" kept, meant "был"
   39  miss   ru typed in uk: "біло" kept, meant "было"
   36  miss   ru typed in uk: "ещ'" kept, meant "ещё"
   34  miss   uk typed in ru: "э" kept, meant "є"
   29  miss   uk typed in ru: "тобы" kept, meant "тобі"
   28  miss   ru typed in uk: "біла" kept, meant "была"
   28  miss   uk typed in ru: "Меры." kept, meant "Мері."
   26  miss   uk typed in ru: "выд" kept, meant "від"
   25  miss   uk typed in en: "Vths" became "Меры", meant "Мері"
   18  miss   uk typed in en: "Vths/" became "Меры.", meant "Мері."
   18  miss   uk typed in en: "]]" kept, meant "її"
   18  miss   uk typed in ru: "ъъ" kept, meant "її"
   15  miss   en typed in ru: "Ылгкф" kept, meant "Skura"
   15  miss   en typed in uk: "Ілгкф" kept, meant "Skura"
   13  miss   en typed in uk: "еру" kept, meant "the"
   12  miss   uk typed in en: "'" became "э", meant "є"
   11  miss   uk typed in en: "dsl" kept, meant "від"
    9  miss   uk typed in en: "nj,s" became "тобы", meant "тобі"
    8  miss   ru typed in en: ",sk" became "біл", meant "был"
    8  miss   ru typed in en: "to`" kept, meant "ещё"
    8  miss   ru typed in uk: "не'" kept, meant "неё"
    7  miss   ru typed in en: "Ns" became "Ті", meant "Ты"
    7  miss   uk typed in en: "levf'i?" became "думаэш,", meant "думаєш,"
    7  miss   uk typed in ru: "Всы" kept, meant "Всі"
    7  miss   uk typed in ru: "думаэш," kept, meant "думаєш,"
    6  miss   ru typed in en: "ns" became "ті", meant "ты"
    6  miss   uk typed in ru: "Меры," kept, meant "Мері,"
    6  miss   uk typed in ru: "Меры?" kept, meant "Мері?"
    5  miss   en typed in ru: "Яшкшэы" kept, meant "Ziri's"
    5  miss   en typed in uk: "Яшкшєі" kept, meant "Ziri's"
    5  miss   ru typed in uk: "новій" kept, meant "новый"
    5  miss   uk typed in en: "Levf'nt?" became "Думаэте,", meant "Думаєте,"
    5  miss   uk typed in en: "levf'nt?" became "думаэте,", meant "думаєте,"
    5  miss   uk typed in en: "}]" kept, meant "Її"
    5  miss   uk typed in ru: "Думаэте," kept, meant "Думаєте,"
    5  miss   uk typed in ru: "Тобы" kept, meant "Тобі"
    5  miss   uk typed in ru: "Усы" kept, meant "Усі"
    5  miss   uk typed in ru: "Ъъ" kept, meant "Її"
    5  miss   uk typed in ru: "всы" kept, meant "всі"
    5  miss   uk typed in ru: "думаэте," kept, meant "думаєте,"
    4  miss   en typed in ru: "Ькю" kept, meant "Mr."
    4  miss   en typed in uk: "Ькю" kept, meant "Mr."
    4  miss   ru typed in en: ",skj" became "біло", meant "было"
    4  miss   ru typed in en: ";bd`n" became "жив'т", meant "живёт"
    4  miss   ru typed in uk: "жив'т" kept, meant "живёт"
```
