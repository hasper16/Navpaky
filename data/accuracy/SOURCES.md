# Accuracy corpus sources

Held-out text for `tools/Navpaky.Accuracy`. None of it is used to generate Language Profiles.

| File | Origin | Licence |
|---|---|---|
| `en.tsv` | Tatoeba English sentences, export `eng_sentences.tsv.bz2` of 2026-11-07, SHA-256 `1a2d75ac07aa5d035bff4e2bf053139dfd3b1f1645f6fd3d76fc852cc9ef6020` | CC BY 2.0 FR |
| `ru.tsv` | Tatoeba Russian sentences, export `rus_sentences.tsv.bz2` of 2026-11-07, SHA-256 `fe81d065a2fe60789ab359a6f680e7b623e45d70215e3e877dd8bb1f9be96c0a` | CC BY 2.0 FR |
| `uk.tsv` | Tatoeba Ukrainian sentences, export `ukr_sentences.tsv.bz2` of 2026-11-07, SHA-256 `072ed7636fc9c4e3c6ded52a46891d671d41e58c7c3e1667e4ef46826bf8bff5` | CC BY 2.0 FR |
| `be.tsv` | Tatoeba Belarusian sentences, export `bel_sentences.tsv.bz2` of 2026-12-19, SHA-256 `af8184fa18c6a8ba115e18d38deb4209e1a60c381c7899bed92f61bb81b1cc85` | CC BY 2.0 FR |
| `bg.tsv` | Tatoeba Bulgarian sentences, export `bul_sentences.tsv.bz2` of 2026-12-19, SHA-256 `b858b06ef9d2a99d791b8d93636617e1499cc8e3776e389a36b6cf14e51fe9b1` | CC BY 2.0 FR |
| `kk.tsv` | Tatoeba Kazakh sentences, export `kaz_sentences.tsv.bz2` of 2026-12-19, SHA-256 `2e68c4a1b15f69f7ed5e528d5468e054b141b4bd1fb85988cf1df694f2c212c5` | CC BY 2.0 FR |
| `ka.tsv` | Tatoeba Georgian sentences, export `kat_sentences.tsv.bz2` of 2026-12-19, SHA-256 `b77623b884cd95d3418bc086229557cf1dfbfda56a5edacae11dc2fd545f606f` | CC BY 2.0 FR |
| `hy.tsv` | Tatoeba Armenian sentences, export `hye_sentences.tsv.bz2` of 2026-12-19, SHA-256 `3dbd82dd3e36a9961aad3911182b2775a381263f76a4ca1a680f169aa01b2dad` | CC BY 2.0 FR |
| `he.tsv` | Tatoeba Hebrew sentences, export `heb_sentences.tsv.bz2` of 2026-12-19, SHA-256 `eb67c4ae546e003cc7f509fb65ac652453d034c729a68637da8c66ea9f3a446d` | CC BY 2.0 FR |
| `technical.tsv` | Written for this project: technical and mixed-language text | GPL-3.0-or-later, as the repository |
| `sample_tatoeba.py` | Written for this project: draws the Tatoeba samples | GPL-3.0-or-later, as the repository |

Tatoeba exports come from `https://downloads.tatoeba.org/exports/per_language/<code>/`. Attribution: sentences from Tatoeba (https://tatoeba.org), each line starting with its Tatoeba sentence id, so the author is found at `https://tatoeba.org/sentences/show/<id>`.

`sample_tatoeba.py` keeps sentences of two or more words and draws 3,000 per language with a fixed seed, sorted by id. The same exports give the same files. Name the codes to draw only those Languages:

```bash
python -I -X utf8 data/accuracy/sample_tatoeba.py <export folder> data/accuracy [<code>...]
```

## File format

- `<code>.tsv`: `<Tatoeba id>` tab `<sentence>`, one per line.
- `technical.tsv`: `<code>` tab `<text>`, where the code names the Language of the Cyrillic words; Latin words are typed in English (US).
