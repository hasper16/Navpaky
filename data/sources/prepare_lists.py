"""Trims downloaded word lists to the frequency lists in this folder.

Usage: python -I -X utf8 prepare_lists.py opus <file>.freq.gz <code>
       python -I -X utf8 prepare_lists.py wikipedia <dump>.xml.bz2 <code>

Both write "word count" lines, most frequent first, at most 100,000, to standard output:
opus reads a frequency list of the OPUS collection ("count word", punctuation included);
wikipedia counts the words in the articles of a pages-articles dump. Only words made of the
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


def word_pattern(code):
    folder = os.path.dirname(os.path.abspath(__file__))
    with open(os.path.join(folder, code, "language.json"), encoding="utf-8") as f:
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


def main(kind, path, code):
    read = {"opus": from_opus, "wikipedia": from_wikipedia}[kind]
    for word, count in itertools.islice(read(path, word_pattern(code)), LINES):
        sys.stdout.buffer.write(f"{word} {count}\n".encode())


if __name__ == "__main__":
    main(*sys.argv[1:])
