# Language Profile sources

Every file in this folder, where it came from, and its licence. `tools/Navpaky.ProfileBuilder` refuses to run while a file here is missing from this record (see `docs/language-profiles.md`).

## Word-frequency lists

The English, Russian, Bulgarian, Hebrew and Ukrainian files hold the first 100,000 lines of their upstream file (`head -n 100000`). That cut is our only change. The other files are written by `prepare_lists.py`, as described below.

### English, Russian, Bulgarian and Hebrew: FrequencyWords

From [FrequencyWords](https://github.com/hermitdave/FrequencyWords) by Hermit Dave, built from the [OpenSubtitles 2018](https://opus.nlpl.eu/OpenSubtitles2018.php) corpus, at commit `525f9b560de45753a5ea01069454e72e9aa541c6`. The lists are licensed under [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/); the project's code is MIT.

| File | Upstream file | Upstream SHA-256 | Trimmed SHA-256 |
|---|---|---|---|
| `en/en_full_top100k.txt` | `content/2018/en/en_full.txt` | `7fea67ab954e2c01df6c608c9826e594cf36f8823b3243554f88245fb75dc506` | `bf4d4bed26672cc1817500f798df2986679af45a54c624ebebad247c955cddbb` |
| `ru/ru_full_top100k.txt` | `content/2018/ru/ru_full.txt` | `32dfd94138aea2667ec455dcc8512029e39bd4b8ea70b09410d569b69d511a30` | `bd1e38d4bca71068c494fff73c2185ef0a0f3863a40c51fbfdc46d5b6b679cc1` |
| `bg/bg_full_top100k.txt` | `content/2018/bg/bg_full.txt` | `8c3925e4d4ea9fdef59b7024d42353784a2e381f5ce645b965c6fdb513cac07a` | `ce9c13023bf6a57c5a3f58ee5bf785e472ab159e0b56eea897f0a5af80d0174b` |
| `he/he_full_top100k.txt` | `content/2018/he/he_full.txt` | `a69a3f390eb53183bf191c4eac18282592992aef9ff184c5dcf8919f5ea0f773` | `615abec44516ffab1fa7b904795b3edb404d1d16b235ffed5e1d96c8916d6647` |

### The other thirteen: FrequencyWords

From the same project, commit and licence as the English list. Changes: `prepare_lists.py frequencywords` keeps the words made of the letters of the Language, writes "word count" and stops after 100,000. The Portuguese list adds up the lists of Portugal and Brazil. The French and Italian lists hold the first part of an elision without its apostrophe ("l" for "l'"). In the Romanian list "ş" and "ţ" become "ș" and "ț". Thirteen English words typed in the Greek Layout are left out of the Greek list.

| File | Upstream file | Upstream SHA-256 | List SHA-256 |
|---|---|---|---|
| `pl/pl_full_top100k.txt` | `content/2018/pl/pl_full.txt` | `8b69a097e502a32a42db6ca37a74781f66ddc4027fe5d66b6d98b6467abae3cf` | `16cdbff7c5cd2e02f3eaf10c04a8d8cc949bed68fc0738483b48651808d3c172` |
| `cs/cs_full_top100k.txt` | `content/2018/cs/cs_full.txt` | `3080cc08fec2afddfdcea07c0e80de414ae7ad850fc6d646e43367b238004bb8` | `fefab4e5c4cc060eaa26e4d34b83852e8f254c893ae66fe153e7142a9870df3d` |
| `el/el_full_top100k.txt` | `content/2018/el/el_full.txt` | `7cad3ec81acd202137b6aa997e642b9456e353c3f27b29b6deffdad22ea5d6f5` | `18997e6091761b55fab10fd18d19ec39d0e40465d7dc8ac02c4e3c077c2ffa9e` |
| `de/de_full_top100k.txt` | `content/2018/de/de_full.txt` | `a5fc13f4efaaf70fd9226d11295fd3cd4c2264852ee1fad22c0abaf64acec8dc` | `0e795f8f8149ba6763b392ecc2d82e42c133e3ed241599f037553e69ca54260c` |
| `es/es_full_top100k.txt` | `content/2018/es/es_full.txt` | `b4794c425f3500c21a0ff9367175e36795a978c928a36670e9ad6ae206fb7728` | `4f3e38b1b2dd9fd79754c6650ff8fe2ef0a060737e9c6901c85de1467e26da0c` |
| `fr/fr_full_top100k.txt` | `content/2018/fr/fr_full.txt` | `dda23c3025fc195b3a7996af26371dcf3abd1aa2cd7218dbbb7c92a49780ab0c` | `7edae572c7dd3125d0446dd395d7e89dd290ace58476459c3a9214f4f1e84b09` |
| `it/it_full_top100k.txt` | `content/2018/it/it_full.txt` | `b23b0c6a3f59c1da1c7caa667b9df5699e95323fee20a05f343c7d7dae73c4be` | `b15e2b464ad4b3f59e20f4b2346bbadd52ebed3f8643b259b2586a2cd20d08e0` |
| `pt/pt_full_top100k.txt` | `content/2018/pt/pt_full.txt`, `content/2018/pt_br/pt_br_full.txt` | `21ac5ba5840001d522f2a7b91cc7cd0b25d24a8dcea3ecf997277662859b8f2f`, `533b3abaab3b1ea9cec7a150fc8aaf8d428c6f241979cc2224b7ee82f8a369b2` | `1c34c896b068a9de2165fedd91dca66a75cb9e5dbcb123c93ffc0e56ac409969` |
| `tr/tr_full_top100k.txt` | `content/2018/tr/tr_full.txt` | `62fed3d295a3250920f8a151f597cb28208633b6ff6e7bff90faed51ee86a9a5` | `3e07ee302e751c48f0824861540fac7094dda57cec182fd57ece68c0f4d7c4f5` |
| `sk/sk_full_top100k.txt` | `content/2018/sk/sk_full.txt` | `83e57bd891ba644afee82cddcb8cdc209df2b69bdb6c6771a83907f490348632` | `2cd5790079b82a05e18c2429979dcd54e780446ea41a0e27cc8522b364cee658` |
| `hu/hu_full_top100k.txt` | `content/2018/hu/hu_full.txt` | `d97b4e6017f16b1c0fc5c9bbb8a89e013adffd966c258951ed9067e0e0439689` | `f1dce74cde025f9a5d6b0716521827f35eb654ad13f5a33ea12342c342b0f268` |
| `ro/ro_full_top100k.txt` | `content/2018/ro/ro_full.txt` | `a0d0993701e251e91b9047753b6032be751217a5aaba36ed879163e020e33ded` | `382786188ff52c5c1eff26d5012d530739a13895c981b9e7d0554f418058135b` |
| `lt/lt_full_top100k.txt` | `content/2018/lt/lt_full.txt` | `7a210877f07bc5e25b192a33c845fbeca389b1c13bb8a3861d4f9aeec772ba8f` | `fa3b7eafba4d5599193fd4e5e31cccc9265166eff0daa028e587c6e07b4f39a9` |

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

Run it from the repository root, with each downloaded file in a folder of its own:

```bash
python -I -X utf8 data/sources/prepare_lists.py frequencywords <pt>/pt_full.txt <pt_br>/pt_br_full.txt pt > data/sources/pt/pt_full_top100k.txt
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
| `pl/language.json` | Polish name, alphabet, Layout ids, frequency list name |
| `pl/short-words.txt` | Curated Polish one- and two-letter words, **not reviewed by a native speaker** |
| `cs/language.json` | Czech name, alphabet, Layout ids, frequency list name |
| `cs/short-words.txt` | Curated Czech one- and two-letter words, **not reviewed by a native speaker** |
| `el/language.json` | Greek name, alphabet, Layout ids, frequency list name |
| `el/short-words.txt` | Curated Greek one- and two-letter words, **not reviewed by a native speaker** |
| `de/language.json` | German name, alphabet, Layout ids, frequency list name |
| `de/short-words.txt` | Curated German one- and two-letter words, **not reviewed by a native speaker** |
| `es/language.json` | Spanish name, alphabet, Layout ids, frequency list name |
| `es/short-words.txt` | Curated Spanish one- and two-letter words, **not reviewed by a native speaker** |
| `fr/language.json` | French name, alphabet, Layout ids, frequency list name |
| `fr/short-words.txt` | Curated French one- and two-letter words, **not reviewed by a native speaker** |
| `it/language.json` | Italian name, alphabet, Layout ids, frequency list name |
| `it/short-words.txt` | Curated Italian one- and two-letter words, **not reviewed by a native speaker** |
| `pt/language.json` | Portuguese name, alphabet, Layout ids, frequency list name |
| `pt/short-words.txt` | Curated Portuguese one- and two-letter words, **not reviewed by a native speaker** |
| `tr/language.json` | Turkish name, alphabet, Layout ids, frequency list name |
| `tr/short-words.txt` | Curated Turkish one- and two-letter words, **not reviewed by a native speaker** |
| `sk/language.json` | Slovak name, alphabet, Layout ids, frequency list name |
| `sk/short-words.txt` | Curated Slovak one- and two-letter words, **not reviewed by a native speaker** |
| `hu/language.json` | Hungarian name, alphabet, Layout ids, frequency list name |
| `hu/short-words.txt` | Curated Hungarian one- and two-letter words, **not reviewed by a native speaker** |
| `ro/language.json` | Romanian name, alphabet, Layout ids, frequency list name |
| `ro/short-words.txt` | Curated Romanian one- and two-letter words, **not reviewed by a native speaker** |
| `lt/language.json` | Lithuanian name, alphabet, Layout ids, frequency list name |
| `lt/short-words.txt` | Curated Lithuanian one- and two-letter words, **not reviewed by a native speaker** |

`prepare_lists.py` is code written for Navpaky, licensed under GPL-3.0-or-later like the repository.

## Generated profiles

`src/Navpaky.Core/Profiles/{en,ru,uk,be,bg,kk,ka,hy,he,pl,cs,el,de,es,fr,it,pt,tr,sk,hu,ro,lt}.json` are adaptations of the files above and are licensed under [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/). Attribution: English, Russian, Bulgarian, Hebrew, Polish, Czech, Greek, German, Spanish, French, Italian, Portuguese, Turkish, Slovak, Hungarian, Romanian and Lithuanian word frequencies from FrequencyWords by Hermit Dave (OpenSubtitles 2018); Ukrainian word frequencies from wikipedia-word-frequency by Ilya Semenov (Ukrainian Wikipedia contributors); Belarusian word frequencies from the OPUS wikimedia corpus (Wikipedia contributors; J. Tiedemann, 2012); Kazakh, Georgian and Armenian word frequencies counted from Wikipedia (Wikipedia contributors). CC BY-SA 4.0 is one-way compatible with GPLv3, so the profiles ship inside the GPL-3.0-or-later app as separate data files.
