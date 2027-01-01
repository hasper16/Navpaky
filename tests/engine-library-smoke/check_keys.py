"""Compares the key table of docs/engine-library.md with the system's own header.

Usage: check_keys.py docs/engine-library.md HEADER
HEADER is HIToolbox/Events.h on macOS and linux/input-event-codes.h on Linux.
"""

import re
import sys

ROW = re.compile(r"^\| .+ \| (\d+) \| `(kVK_\w+)` \| (\d+) \| `(KEY_\w+)` \|$", re.MULTILINE)
KEYS_IN_TABLE = 52


def main():
    with open(sys.argv[1], encoding="utf-8") as document:
        rows = ROW.findall(document.read())
    # Apple's header has a stray non-UTF-8 byte in a comment.
    with open(sys.argv[2], encoding="latin-1") as header:
        text = header.read()

    found = {name: int(number, 0) for name, number in re.findall(
        r"^(?:#define)?\s*(kVK_\w+|KEY_\w+)\s*=?\s*(0x[0-9A-Fa-f]+|\d+)\b", text, re.MULTILINE)}
    mac = any(name.startswith("kVK_") for name in found)
    expected = [(row[1], int(row[2])) if mac else (row[3], int(row[0])) for row in rows]
    wrong = [f"{name}: {number} here, {found.get(name)} in the header"
             for name, number in expected if found.get(name) != number]
    names = len({name for name, _ in expected})
    if len(rows) != KEYS_IN_TABLE or names != KEYS_IN_TABLE or wrong:
        sys.exit("\n".join([f"{len(rows)} keys in the table, {names} names", *wrong]))
    print(f"{len(expected)} keys match {sys.argv[2]}")


main()
