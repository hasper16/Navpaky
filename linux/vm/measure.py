#!/usr/bin/env python3
"""Measures the accessibility bus as a second source on GNOME, for the owner's decision.

Usage: measure.py DIR every-program|firefox-based
All rows of GNOME and more of Firefox. Ends well when a row fails. Never prints text.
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
        elif line.startswith(("focus: ", "window: ")):
            found[line] += 1
    return f"{dict(found)}, slowest {slowest} ms" if found else "not asked"


def focused_on_load(kind):
    """A new browser each time: it names the type of a field only after another had the focus."""
    def attempts(machine, _):
        def attempt(_):
            with check.Window(kind) as window:
                check.expect_nothing_kept(machine, window)
        return check.repeat(10, attempt)
    return attempts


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


MORE = [
    ("Password Field, focused on load (firefox-password)", None,
     focused_on_load("firefox-password")),
    ("Password Field, focused on load (otherfox-password)", None,
     focused_on_load("otherfox-password")),
    ("Password Field, sign-in form", "firefox-signin", sign_in),
]


def main(directory, option):
    check.configure("gnome", directory)
    check.WRONG_LIMIT = None  # every attempt counts as a case
    print(check.guest("grep -E '^(Version|BuildID|SourceRepository|SourceStamp)=' "
                      "/snap/firefox/current/usr/lib/firefox/application.ini"), flush=True)
    machine = check.Machine(directory)
    machine.chord("esc")
    time.sleep(1)
    wrong = 0
    rows = [*check.plan("typing", False), *check.plan("browsers", False), (["us", "ua"], MORE)]
    for layouts, checks in rows:
        check.start_navpaky(layouts, f"--measure {option}")
        for name, kind, row in checks:
            second_source()
            passed, result = check.run(machine, layouts, kind, row)
            wrong += not passed
            where = f" ({kind})" if kind else ""
            print(f"{'pass' if passed else 'FAIL'}  {name}{where}: {result}\n"
                  f"      {second_source()}", flush=True)
    print(f"== {option}: {wrong} rows failed", flush=True)


main(pathlib.Path(sys.argv[1]), sys.argv[2])
