"""Trims downloaded word lists to the frequency lists in this folder.

Usage: python -I -X utf8 prepare_lists.py opus <file>.freq.gz <code>
       python -I -X utf8 prepare_lists.py wikipedia <dump>.xml.bz2 <code>
       python -I -X utf8 prepare_lists.py frequencywords <file>_full.txt... <code>

All write "word count" lines, most frequent first, at most 100,000, to standard output:
opus reads a frequency list of the OPUS collection ("count word", punctuation included);
wikipedia counts the words in the articles of a pages-articles dump; frequencywords adds up
lists of the FrequencyWords project ("word count"). Only words made of the
letters in <code>/language.json are kept, with an apostrophe or hyphen between letters.
"""
import bz2
import collections
import gzip
import itertools
import json
import os
import re
import sys

LINES = 100_000
APOSTROPHES = "'’ʼ׳"

# FrequencyWords splits "l'homme" into "l'" and "homme". Navpaky accepts a word with an apostrophe
# when both parts are listed, so the first part loses its apostrophe here.
ELIDED = ("fr", "it")

# English words typed in the Greek Layout ("the", "from"), which the subtitles hold as Greek.
EXCLUDED = {"el": frozenset("τηε φρομ φορ ιτ ψου τιμε ναμε ανυ σαυ αγο λασ ασκ λοστ".split())}


# The Romanian list writes most "ș" and "ț" with a cedilla, as the old Layout does.
REPLACED = {"ro": str.maketrans("şţ", "șț")}


def word_pattern(code):
    folders = os.scandir(os.path.dirname(os.path.abspath(__file__)))
    folder = next(entry.path for entry in folders if entry.name == code)
    with open(os.path.join(folder, "language.json"), encoding="utf-8") as f:
        alphabet = json.load(f)["alphabet"]
    # Armenian marks stand inside a word and are no letters (WordNormaliser removes them).
    inner = "՞՛՜" if code == "hy" else ""
    letters = f"[{re.escape(alphabet + alphabet.upper() + inner)}]+"
    return re.compile(f"{letters}(?:[{APOSTROPHES}-]{letters})*")


def from_opus(path, pattern):
    with gzip.open(path, "rt", encoding="utf-8") as f:
        for line in f:
            count, _, word = line.strip().partition(" ")
            if pattern.fullmatch(word):
                yield word, int(count)


def article_lines(path):
    """The text lines of the articles, without templates, tables, tags and link targets."""
    inside = False
    depth = 0
    with bz2.open(path, "rt", encoding="utf-8") as f:
        for line in f:
            start = line.find("<text")
            if start >= 0:
                inside, depth = True, 0
                line = line[line.find(">", start) + 1:]
            if not inside:
                continue
            end = line.find("</text>")
            if end >= 0:
                line, inside = line[:end], False
            nested = depth > 0
            depth = max(0, depth + line.count("{") - line.count("}"))
            if nested or line.startswith(("{", "|", "!")) or "{{" in line and depth > 0:
                continue
            line = re.sub(r"\{\{.*?\}\}|&lt;.*?&gt;|https?:\S+", " ", line)
            line = re.sub(r"\[\[[^\]|:]*:[^\]]*\]\]|\[\[[^\]|]*\|", " ", line)
            yield line


def from_wikipedia(path, pattern):
    counts = collections.Counter()
    for line in article_lines(path):
        counts.update(pattern.findall(line.lower()))
    return sorted(counts.items(), key=lambda pair: (-pair[1], pair[0]))


def from_frequencywords(paths, pattern, elided, replaced):
    counts = collections.Counter()
    for path in paths:
        with open(path, encoding="utf-8") as f:
            for line in f:
                word, _, count = line.rstrip("\n").translate(replaced).rpartition(" ")
                if elided:
                    word = word.rstrip(APOSTROPHES)
                if pattern.fullmatch(word):
                    counts[word] += int(count)
    return sorted(counts.items(), key=lambda pair: (-pair[1], pair[0]))


def main(kind, *paths, code):
    pattern = word_pattern(code)
    if kind == "frequencywords":
        words = (pair for pair in from_frequencywords(
                     paths, pattern, code in ELIDED, REPLACED.get(code, {}))
                 if pair[0] not in EXCLUDED.get(code, ()))
    else:
        words = {"opus": from_opus, "wikipedia": from_wikipedia}[kind](*paths, pattern)
    for word, count in itertools.islice(words, LINES):
        sys.stdout.buffer.write(f"{word} {count}\n".encode())


if __name__ == "__main__":
    main(*sys.argv[1:-1], code=sys.argv[-1])
