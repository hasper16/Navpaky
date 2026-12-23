# Language Profile sources

Every file in this folder, where it came from, and its licence. `tools/Navpaky.ProfileBuilder` refuses to run while a file here is missing from this record (see `docs/language-profiles.md`).

## Word-frequency lists

The FrequencyWords and wikipedia-word-frequency files hold the first 100,000 lines of their upstream file (`head -n 100000`). That cut is our only change. The OPUS and Wikipedia files are written by `prepare_lists.py`, as described below.

### English, Russian, Bulgarian and Hebrew: FrequencyWords

From [FrequencyWords](https://github.com/hermitdave/FrequencyWords) by Hermit Dave, built from the [OpenSubtitles 2018](https://opus.nlpl.eu/OpenSubtitles2018.php) corpus, at commit `525f9b560de45753a5ea01069454e72e9aa541c6`. The lists are licensed under [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/); the project's code is MIT.

| File | Upstream file | Upstream SHA-256 | Trimmed SHA-256 |
|---|---|---|---|
| `en/en_full_top100k.txt` | `content/2018/en/en_full.txt` | `7fea67ab954e2c01df6c608c9826e594cf36f8823b3243554f88245fb75dc506` | `bf4d4bed26672cc1817500f798df2986679af45a54c624ebebad247c955cddbb` |
| `ru/ru_full_top100k.txt` | `content/2018/ru/ru_full.txt` | `32dfd94138aea2667ec455dcc8512029e39bd4b8ea70b09410d569b69d511a30` | `bd1e38d4bca71068c494fff73c2185ef0a0f3863a40c51fbfdc46d5b6b679cc1` |
| `bg/bg_full_top100k.txt` | `content/2018/bg/bg_full.txt` | `8c3925e4d4ea9fdef59b7024d42353784a2e381f5ce645b965c6fdb513cac07a` | `ce9c13023bf6a57c5a3f58ee5bf785e472ab159e0b56eea897f0a5af80d0174b` |
| `he/he_full_top100k.txt` | `content/2018/he/he_full.txt` | `a69a3f390eb53183bf191c4eac18282592992aef9ff184c5dcf8919f5ea0f773` | `615abec44516ffab1fa7b904795b3edb404d1d16b235ffed5e1d96c8916d6647` |

### Ukrainian: wikipedia-word-frequency

From [wikipedia-word-frequency](https://github.com/IlyaSemenov/wikipedia-word-frequency) by Ilya Semenov, built from the Ukrainian Wikipedia dump of 2022-08-30, at commit `d11c4fab211156e96ab5943850dd6f98604707fb`. The project's code is MIT; the word counts are derived from [Wikipedia](https://uk.wikipedia.org/) text, licensed under [CC BY-SA](https://creativecommons.org/licenses/by-sa/4.0/). The FrequencyWords Ukrainian list is not used: its tokenizer drops apostrophes and it holds many Russian words.

| File | Upstream file | Upstream SHA-256 | Trimmed SHA-256 |
|---|---|---|---|
| `uk/ukwiki-2022-08-30_top100k.txt` | `results/ukwiki-2022-08-30.txt` | `5bf9a83681d138a6db663b3d618e96e668a7e20a9c9d2812c39c7704d28cd784` | `dcbcb6611427423431ee9f1252463155190b41ee955eec7f61e014f32eaee5fe` |

### Belarusian: OPUS wikimedia

The word-frequency list of the [OPUS wikimedia corpus](https://opus.nlpl.eu/), release v20230407: Wikipedia articles made with the content translation tool, licensed under [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/). OPUS asks to cite J. Tiedemann, 2012, "Parallel Data, Tools and Interfaces in OPUS", LREC 2012. Changes: `prepare_lists.py opus` keeps the words made of Belarusian letters, writes "word count" and stops after 100,000.

| File | Upstream file | Upstream SHA-256 | Trimmed SHA-256 |
|---|---|---|---|
| `be/opus-wikimedia-v20230407_top100k.txt` | `https://object.pouta.csc.fi/OPUS-wikimedia/v20230407/freq/be.freq.gz` | `cf20293923705ee8e12b563d8ae3ae418f0e67fcd36946b285d371958ba1ed38` | `0c03d6f1eca733047df34f2fd08a974403cea8e4e8492d4511f934d120f79828` |

### Kazakh, Georgian and Armenian: Wikipedia

Our own count of the words in the articles of the Wikipedia dumps of 2026-12-01, made by `prepare_lists.py wikipedia`, at most 100,000 words. The text is by the contributors of the [Kazakh](https://kk.wikipedia.org/), [Georgian](https://ka.wikipedia.org/) and [Armenian](https://hy.wikipedia.org/) Wikipedias, licensed under [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/).

| File | Upstream file | Upstream SHA-256 | List SHA-256 |
|---|---|---|---|
| `kk/kkwiki-20261201_top100k.txt` | `https://dumps.wikimedia.org/kkwiki/20261201/kkwiki-20261201-pages-articles.xml.bz2` | `29fa0fccb55e39cbbda3f5e454cdb02647447b9a9f05541ed3be1395a5972f2a` | `f1839979f5795b7e8d1f3863dfdfc90a62a552bd06c8b8f23823730dcbd9da85` |
| `ka/kawiki-20261201_top100k.txt` | `https://dumps.wikimedia.org/kawiki/20261201/kawiki-20261201-pages-articles.xml.bz2` | `7a287517a9bf31eb6a71fa128fd9995208823f088e4281261e6d2bbb20fdb9d8` | `1b1669b977a1cecc6643273c43df903434d407ee8addc9a1d1867d136c86a21a` |
| `hy/hywiki-20261201_top100k.txt` | `https://dumps.wikimedia.org/hywiki/20261201/hywiki-20261201-pages-articles.xml.bz2` | `35b80e047acff585949c47975046718d49bc63313e1b80b75b64040d68f3cc53` | `f640ec4a7b4337153695529e47c6a5af47b27a2948d1c18996bab8ede8b9609a` |

Run it from the repository root, with the dump in a folder of its own:

```bash
python -I -X utf8 data/sources/prepare_lists.py wikipedia <dump>.xml.bz2 kk > data/sources/kk/kkwiki-20261201_top100k.txt
```

## Hand-written files

Written for Navpaky and licensed under [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/), so that each generated profile carries a single licence.

| File | Content |
|---|---|
| `en/language.json` | English name, alphabet, Layout ids, frequency list name |
| `en/short-words.txt` | Curated English one- and two-letter words |
| `ru/language.json` | Russian name, alphabet, Layout ids, frequency list name |
| `ru/short-words.txt` | Curated Russian one- and two-letter words |
| `uk/language.json` | Ukrainian name, alphabet, Layout ids, frequency list name |
| `uk/short-words.txt` | Curated Ukrainian one- and two-letter words |
| `be/language.json` | Belarusian name, alphabet, Layout ids, frequency list name |
| `be/short-words.txt` | Curated Belarusian one- and two-letter words, **not reviewed by a native speaker** |
| `bg/language.json` | Bulgarian name, alphabet, Layout ids, frequency list name |
| `bg/short-words.txt` | Curated Bulgarian one- and two-letter words, **not reviewed by a native speaker** |
| `kk/language.json` | Kazakh name, alphabet, Layout ids, frequency list name |
| `kk/short-words.txt` | Curated Kazakh one- and two-letter words, **not reviewed by a native speaker** |
| `ka/language.json` | Georgian name, alphabet, Layout ids, frequency list name |
| `ka/short-words.txt` | Curated Georgian one- and two-letter words, **not reviewed by a native speaker** |
| `hy/language.json` | Armenian name, alphabet, Layout ids, frequency list name |
| `hy/short-words.txt` | Curated Armenian one- and two-letter words, **not reviewed by a native speaker** |
| `he/language.json` | Hebrew name, alphabet, Layout ids, frequency list name |
| `he/short-words.txt` | Curated Hebrew one- and two-letter words, **not reviewed by a native speaker** |

`prepare_lists.py` is code written for Navpaky, licensed under GPL-3.0-or-later like the repository.

## Generated profiles

`src/Navpaky.Core/Profiles/{en,ru,uk,be,bg,kk,ka,hy,he}.json` are adaptations of the files above and are licensed under [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/). Attribution: English, Russian, Bulgarian and Hebrew word frequencies from FrequencyWords by Hermit Dave (OpenSubtitles 2018); Ukrainian word frequencies from wikipedia-word-frequency by Ilya Semenov (Ukrainian Wikipedia contributors); Belarusian word frequencies from the OPUS wikimedia corpus (Wikipedia contributors; J. Tiedemann, 2012); Kazakh, Georgian and Armenian word frequencies counted from Wikipedia (Wikipedia contributors). CC BY-SA 4.0 is one-way compatible with GPLv3, so the profiles ship inside the GPL-3.0-or-later app as separate data files.
