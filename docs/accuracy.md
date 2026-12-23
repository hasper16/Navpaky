# Detection accuracy

How well the wrong-layout Decision works on held-out text, measured by `tools/Navpaky.Accuracy` (design D7 of `add-language-scorer`). The spec `wrong-layout-detection` requires, under Balanced Sensitivity, at most 0.5% false corrections and at least 95% corrections.

## Run it

From the repository root:

```bash
dotnet run --project tools/Navpaky.Accuracy -c Release -- data/accuracy tests/fixtures/keymaps
```

Add `--sample <n>` to read only the first `n` sentences per Language, and `--check` to exit with code 1 when Balanced breaks the spec limits. CI checks the full corpus, because a small sample can break the limit of one Language by chance. `--set <name>` measures one set of Layouts, such as `en+he`. The counts are deterministic; the latency figures depend on the machine.

## What it measures

- **Corpus**: 3,000 Tatoeba sentences per Language and a technical, mixed-language set (`data/accuracy/SOURCES.md`). None of it is used to build Language Profiles.
- **Sets of active Layouts** (`tools/Navpaky.Accuracy/LayoutSet.cs`): English (US), Russian and Ukrainian (Enhanced), the set every version has measured; English with each Layout of each further Language; and Languages people have installed together. The Key Maps come from Windows' own layout files.
- **Limits**: each correctly typed stream of a set has at most 0.5% false corrections, so one Language cannot hide behind the others, and the set has at least 95% corrections. In a set of Languages that share a script the typed text is often a word itself, so there the corrections are only reported.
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

The gibberish ceiling (0.35) barely matters: 0.10 gives 95.93%, 0.50 gives 95.64%, with the same false corrections, so it keeps its initial value. Most remaining misses are Russian typed in a Ukrainian Layout (and back), where the typed text is often itself a word ("ті" for "ты"), and short Words whose run the next Word does not confirm.

## Every set, Balanced

"Worst Language" is the highest share of correctly typed Words corrected in one Language's text; "Weakest pair" is the wrong-layout stream corrected least.

| Set | Corrections | False corrections | Worst Language | Technical text | Weakest pair |
|---|---:|---:|---|---:|---|
| en+ru+uk | 95.79% | 0.03% | uk 0.07% | 0.00% | ru typed in uk 57.81% |
| en+be | 97.97% | 0.03% | be 0.07% | 0.00% | be typed in en 96.06% |
| en+bg | 99.20% | 0.02% | en 0.03% | 0.00% | bg typed in en 98.94% |
| en+kk | 95.34% | 0.01% | kk 0.03% | 0.00% | kk typed in en 90.10% |
| en+ka | 96.09% | 0.28% | en 0.35% | 0.00% | ka typed in en 90.51% |
| en+hy | 96.43% | 0.03% | hy 0.09% | 0.00% | hy typed in en 91.67% |
| en+he | 99.08% | 0.02% | he 0.05% | 0.00% | he typed in en 98.71% |
| en+bg(00000402) | 99.20% | 0.02% | en 0.03% | 0.00% | bg typed in en 98.91% |
| en+bg(00020402) | 98.40% | 0.03% | bg 0.05% | 0.00% | bg typed in en 97.82% |
| en+bg(00040402) | 98.06% | 0.02% | bg 0.03% | 0.00% | bg typed in en 97.22% |
| en+ka(00000437) | 98.43% | 0.01% | ka 0.02% | 0.00% | ka typed in en 96.57% |
| en+ka(00020437) | 98.09% | 0.07% | ka 0.21% | 0.00% | ka typed in en 95.61% |
| en+ka(00030437) | 97.55% | 0.12% | ka 0.35% | 0.00% | ka typed in en 93.94% |
| en+hy(0003042B) | 97.76% | 0.04% | hy 0.10% | 0.00% | hy typed in en 95.10% |
| en+hy(0000042B) | 97.90% | 0.02% | hy 0.06% | 0.00% | hy typed in en 96.21% |
| en+hy(0001042B) | 98.08% | 0.03% | hy 0.06% | 0.00% | hy typed in en 96.39% |
| en+he(0000040D) | 99.08% | 0.02% | he 0.05% | 0.00% | he typed in en 98.71% |
| en+he(0003040D) | 99.31% | 0.01% | he 0.02% | 0.27% | he typed in en 98.86% |
| en+ru(00020419) | 96.49% | 0.03% | ru 0.06% | 0.18% | en typed in ru 95.82% |
| en+ru+ka | 96.92% | 0.19% | en 0.35% | 0.00% | ka typed in ru 89.08% |
| en+ru+hy | 97.41% | 0.03% | hy 0.10% | 0.00% | hy typed in en 91.67% |
| en+ru+he | 99.00% | 0.02% | he 0.05% | 0.00% | he typed in en 98.59% |
| en+ru+be | 94.92% | 0.09% | be 0.22% | 0.35% | be typed in ru 59.40% |
| en+ru+uk+be | 90.08% | 0.11% | be 0.27% | 0.26% | ru typed in uk 52.92% |
| en+ru+kk | 90.22% | 0.02% | kk 0.10% | 0.00% | ru typed in kk 10.16% |
| en+ru+uk+kk | 87.97% | 0.03% | kk 0.08% | 0.00% | ru typed in kk 8.58% |
| en+ru+bg | 98.44% | 0.02% | en 0.03% | 0.00% | ru typed in bg 95.84% |
| en+uk+bg | 96.82% | 0.03% | uk 0.07% | 0.00% | uk typed in bg 85.99% |
| en+ru+uk+be+bg+kk+ka+hy+he | 91.14% | 0.16% | en 0.39% | 0.26% | ru typed in kk 7.66% |

What the figures say:

- With English alone, every Language meets both limits in every Layout.
- Since `support-altgr-and-dead-keys`, words with AltGr or dead keys are typed too, such as an Armenian one that ends with a colon, so "No key" fell and slightly more correctly typed Words are counted. In Russian - Mnemonic "с", "й", "ц" and "ы" are dead keys, and that Layout meets the limits.
- Between Languages with a shared alphabet, many wrong-layout Words are words as typed and stay. Russian typed in the Kazakh Layout is corrected least: that Layout has every Russian letter, so most such text is right as typed or differs only in punctuation. Correctly typed text stays below 0.5% in every Language.
- With three or more Languages of one script active, a rare word waits for the next Word (design D13 of `add-typing-languages`). This brings the technical text of the two sets with Belarusian beside Russian and Ukrainian from 0.52% to 0.26% and costs at most 0.55 points of corrections. The words that wait include everyday ones: the Ukrainian list comes from Wikipedia, where "привіт" is rare.
- The rules for letters on digit, slash and Shift keys were chosen while watching these figures, so the held-out text is not fully unseen by the rules. The word lists do not contain it.

## Latest report: English, Russian and Ukrainian

### Cautious

False corrections: 1 of 55610 correctly typed Words (0.00 %)
Corrections: 79880 of 84160 wrong-layout Words (94.91 %)
Decision latency: p50 0.009 ms, p99 0.088 ms

| Stream | Words | Corrected | Share | No key |
|---|---:|---:|---:|---:|
| en typed correctly | 23050 | 0 | 0.00 % | 22 |
| en typed in ru | 23025 | 22911 | 99.50 % | 22 |
| en typed in uk | 23025 | 22894 | 99.43 % | 22 |
| ru typed correctly | 16963 | 0 | 0.00 % | 130 |
| ru typed in en | 16889 | 16698 | 98.87 % | 130 |
| ru typed in uk | 2740 | 1394 | 50.88 % | 130 |
| uk typed correctly | 14826 | 1 | 0.01 % | 124 |
| uk typed in en | 14790 | 13792 | 93.25 % | 124 |
| uk typed in ru | 3691 | 2191 | 59.36 % | 124 |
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
   35  miss   ru typed in uk: "Мєри" kept, meant "Мэри"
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
   17  miss   ru typed in uk: "Мєри." kept, meant "Мэри."
   16  miss   uk typed in en: "Oj" kept, meant "Що"
   14  miss   uk typed in en: "Nb" kept, meant "Ти"
   14  miss   uk typed in en: "db" kept, meant "ви"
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
   10  miss   ru typed in en: "c" kept, meant "с"
   10  miss   uk typed in en: "dsl" kept, meant "від"
   10  miss   uk typed in en: "e" kept, meant "у"
   10  miss   uk typed in ru: "знаэте," kept, meant "знаєте,"
```

### Balanced

False corrections: 16 of 55610 correctly typed Words (0.03 %)
Corrections: 80621 of 84160 wrong-layout Words (95.79 %)
Decision latency: p50 0.008 ms, p99 0.053 ms

| Stream | Words | Corrected | Share | No key |
|---|---:|---:|---:|---:|
| en typed correctly | 23050 | 0 | 0.00 % | 22 |
| en typed in ru | 23025 | 22911 | 99.50 % | 22 |
| en typed in uk | 23025 | 22894 | 99.43 % | 22 |
| ru typed correctly | 16963 | 5 | 0.03 % | 130 |
| ru typed in en | 16889 | 16702 | 98.89 % | 130 |
| ru typed in uk | 2740 | 1584 | 57.81 % | 130 |
| uk typed correctly | 14826 | 11 | 0.07 % | 124 |
| uk typed in en | 14790 | 13827 | 93.49 % | 124 |
| uk typed in ru | 3691 | 2703 | 73.23 % | 124 |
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
   35  miss   ru typed in uk: "Мєри" kept, meant "Мэри"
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
   16  miss   ru typed in uk: "Мєри." kept, meant "Мэри."
   16  miss   uk typed in en: "Oj" kept, meant "Що"
   14  miss   uk typed in en: "Nb" kept, meant "Ти"
   14  miss   uk typed in en: "db" kept, meant "ви"
   13  miss   uk typed in en: "wt" kept, meant "це"
   12  miss   uk typed in en: "Vths" became "Меры", meant "Мері"
   12  miss   uk typed in en: "yf" kept, meant "на"
   12  miss   uk typed in ru: "зы" kept, meant "зі"
   11  miss   uk typed in en: "'" became "э", meant "є"
   11  miss   uk typed in en: "Vths/" became "Меры.", meant "Мері."
   10  miss   en typed in uk: "еру" kept, meant "the"
   10  miss   ru typed in en: "b" kept, meant "и"
   10  miss   ru typed in en: "c" kept, meant "с"
   10  miss   uk typed in en: "dsl" kept, meant "від"
   10  miss   uk typed in en: "e" kept, meant "у"
   10  miss   uk typed in en: "w." kept, meant "цю"
   10  miss   uk typed in ru: "ыз" kept, meant "із"
    9  miss   en typed in uk: "ещ" kept, meant "to"
    9  miss   uk typed in en: "s" kept, meant "і"
    8  miss   ru typed in en: "d" kept, meant "в"
    8  miss   ru typed in uk: "не'" kept, meant "неё"
    8  miss   uk typed in ru: "Всы" kept, meant "Всі"
    8  miss   uk typed in ru: "ъм" kept, meant "їм"
```

### Aggressive

False corrections: 51 of 55610 correctly typed Words (0.09 %)
Corrections: 81429 of 84160 wrong-layout Words (96.75 %)
Decision latency: p50 0.007 ms, p99 0.049 ms

| Stream | Words | Corrected | Share | No key |
|---|---:|---:|---:|---:|
| en typed correctly | 23050 | 5 | 0.02 % | 22 |
| en typed in ru | 23025 | 22851 | 99.24 % | 22 |
| en typed in uk | 23025 | 22836 | 99.18 % | 22 |
| ru typed correctly | 16963 | 11 | 0.06 % | 130 |
| ru typed in en | 16889 | 16663 | 98.66 % | 130 |
| ru typed in uk | 2740 | 2000 | 72.99 % | 130 |
| uk typed correctly | 14826 | 29 | 0.20 % | 124 |
| uk typed in en | 14790 | 14261 | 96.42 % | 124 |
| uk typed in ru | 3691 | 2818 | 76.35 % | 124 |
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
   35  miss   ru typed in uk: "Мєри" kept, meant "Мэри"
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
   15  miss   ru typed in uk: "Мєри." kept, meant "Мэри."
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
    6  miss   ru typed in uk: "ч'м" kept, meant "чём"
    6  miss   uk typed in ru: "Меры," kept, meant "Мері,"
    6  miss   uk typed in ru: "Меры?" kept, meant "Мері?"
    5  miss   en typed in ru: "Яшкшэы" kept, meant "Ziri's"
    5  miss   en typed in uk: "Яшкшєі" kept, meant "Ziri's"
    5  miss   ru typed in en: "V'hb" kept, meant "Мэри"
    5  miss   ru typed in uk: "н'м" kept, meant "нём"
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
```
