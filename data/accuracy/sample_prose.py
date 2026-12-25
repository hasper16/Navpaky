"""Draws prose.txt, a fixed sample of technical English, from this repository's own Markdown.

Usage: python -I -X utf8 sample_prose.py <commit> <output file>
"""

import random
import re
import subprocess
import sys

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


def main(commit, target):
    files = [f for f in git("ls-tree", "-r", "--name-only", commit).splitlines()
             if f.endswith(".md") and re.match(r"docs/|openspec/|[A-Z]+\.md$", f)
             and "THIRD" not in f.upper()]
    found = sorted({p for f in files for p in paragraphs(git("show", f"{commit}:{f}"))})
    random.Random(1).shuffle(found)
    count = 0
    with open(target, "w", encoding="utf-8", newline="\n") as out:
        for paragraph in found:
            if count >= WORDS:
                break
            out.write(paragraph + "\n")
            count += len(paragraph.split())


if __name__ == "__main__":
    main(*sys.argv[1:])
