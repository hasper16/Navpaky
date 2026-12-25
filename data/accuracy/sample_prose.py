"""Draws prose.txt, a fixed sample of technical English, from this repository's own Markdown.

Usage: python -I -X utf8 data/accuracy/sample_prose.py
"""

import pathlib
import random
import re
import subprocess

# A fixed commit, so that the sample stays the same.
COMMIT = "c37d246"
TARGET = pathlib.Path(__file__).with_name("prose.txt")
WORDS = 40_000


def git(*args):
    return subprocess.run(["git", *args], capture_output=True, check=True).stdout.decode("utf-8")


def paragraphs(text):
    text = re.sub(r"```.*?```", "", text, flags=re.S)
    text = re.sub(r"\[([^\]]*)\]\([^)]*\)", r"\1", text)
    text = re.sub(r"https?://\S+|<[^>]+>", "", text)
    for line in text.splitlines():
        # Headings, table rows and lines in other scripts are no English prose.
        if re.match(r"\s*[#|]", line) or re.search(r"[^\x00-\u024f\u2000-\u22ff]", line):
            continue
        line = re.sub(r"^\s*(?:[-*]|\d+\.)\s+(?:\[.\]\s+)?", "", line).replace("**", "")
        # No personal names or paths.
        if len(line.split()) >= 8 and not re.search("hasper?|yeremenko", line, re.I):
            yield " ".join(line.split())


def main():
    files = [f for f in git("ls-tree", "-r", "--name-only", COMMIT).splitlines()
             if f.endswith(".md") and re.fullmatch(r"(?:docs|openspec)/.*|[A-Z]+\.md", f)
             and "THIRD" not in f.upper()]
    found = sorted({p for f in files for p in paragraphs(git("show", f"{COMMIT}:{f}"))})
    random.Random(1).shuffle(found)
    count = 0
    with TARGET.open("w", encoding="utf-8", newline="\n") as out:
        for paragraph in found:
            if count >= WORDS:
                break
            out.write(paragraph + "\n")
            count += len(paragraph.split())


if __name__ == "__main__":
    main()
