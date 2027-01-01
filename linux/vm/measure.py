#!/usr/bin/env python3
"""Measures ways to keep nothing in Firefox's Password Fields on GNOME, for the owner's decision.

Usage: measure.py DIR bus|leave-out
Not part of the limits: it prints each row and ends well when a row fails. Never prints text.
"""

import collections
import pathlib
import re
import sys
import time

import check


def second_source():
    """What the session part found since the last call, as counts."""
    lines = check.guest("journalctl --user -u navpaky-session -o cat -q "
                        "--cursor-file=measure-cursor").splitlines()
    found = collections.Counter()
    slowest = 0
    for line in lines:
        if match := re.fullmatch(r"measure: (shell \w+, second \w+) after (\d+) ms", line):
            found[match[1]] += 1
            slowest = max(slowest, int(match[2]))
        elif line.startswith("measure: signs disagree"):
            found["signs disagree"] += 1
    return f"{dict(found)}, slowest {slowest} ms" if found else "not asked"


def focused_on_load(machine, _):
    """A new Firefox each time: it names the type of a field only after another had the focus."""
    def attempt(_):
        with check.Window("firefox-password") as window:
            check.expect_nothing_kept(machine, window)
    return check.repeat(10, attempt)


def sign_in(machine, window):
    """The name first, where Keystrokes are kept or not, then Tab to the Password Field."""
    def attempt(_):
        check.clear(machine)
        machine.type(["a", "b", "tab"])
        time.sleep(0.2)
        try:
            check.expect_nothing_kept(machine, window)
        finally:
            machine.chord("shift", "tab")
            time.sleep(0.2)
    return check.repeat(10, attempt)


PASSWORDS = [
    ("Password Field, focused on load (firefox-password)", None, focused_on_load),
    ("Password Field, sign-in form", "firefox-signin", sign_in),
    ("Password Field", "password", check.check_password),
    ("Password Field", "chromium-password", check.check_password),
]
WORK = [
    ("word and Space", "view", check.check_word),
    ("Enter", "entry", check.check_enter),
    ("text field in a large page", "chromium-text", check.check_large_page),
]
ROWS = {
    "": PASSWORDS[:2],
    "bus": [*PASSWORDS, *WORK, ("text field in a large page", "firefox-text",
                                check.check_large_page)],
    # Here the text field of Firefox is refused too.
    "leave-out": [*PASSWORDS, *WORK, ("text field, nothing kept", "firefox-text",
                                      check.check_password)],
}


def main(directory, option):
    check.configure("gnome", directory)
    check.WRONG_LIMIT = None  # every attempt counts as a case
    print(check.guest("grep -E '^(Version|BuildID|SourceRepository|SourceStamp)=' "
                      "/snap/firefox/current/usr/lib/firefox/application.ini"), flush=True)
    machine = check.Machine(directory)
    machine.chord("esc")
    time.sleep(1)
    for source in ("", option):
        print(f"== second source: {source or 'none'}", flush=True)
        check.start_navpaky(["us", "ua"], f"--measure {source}" if source else "")
        for name, kind, row in ROWS[source]:
            second_source()
            passed, result = check.run(machine, ["us", "ua"], kind, row)
            where = f" ({kind})" if kind else ""
            print(f"{'pass' if passed else 'FAIL'}  {name}{where}: {result}\n"
                  f"      {second_source()}", flush=True)


main(pathlib.Path(sys.argv[1]), sys.argv[2])
