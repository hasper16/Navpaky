#!/usr/bin/env python3
"""Presses keys on the virtual machine's keyboard and checks the limits of "Pass and fail".

Usage: check.py gnome|plasma DIR typing|browsers [--baseline] [--only TEXT]
Prints the name and result of each check, never the text: it says how many characters differ.
"""

import argparse
import json
import pathlib
import random
import re
import socket
import subprocess
import sys
import time

OUT = "/home/tester/navpaky-check"
KDE = "busctl --user call org.kde.keyboard /Layouts org.kde.KeyboardLayouts "

# Invented words, typed with the English Layout active and expected in the Ukrainian one.
# A capital letter means the key is pressed with Shift.
SHORT = ["G", "k", "dot", "v", "comma", "f"]
SHORT_TEXT, SHORT_WRONG = "Плюмба", "Gk.v,f"
LONG = [*"comma e h v j k s n f bracket_left f y t r j g k dot d f".split()]
LONG_TEXT = "бурмолітаханекоплюва"
AFTER, AFTER_TEXT = ["r", "f", "r"], "как"

FOCUS_LIMIT_MS, SWITCH_LIMIT_MS = 300, 500
WRONG_LIMIT = 3
LOG_LINE = re.compile(
    r"keyboards: \d+|(focus|switch): (yes|no) after \d+ ms"
    r"|delay of 1000 keys: median \d+ us, 99% within \d+ us")


class Failed(Exception):
    """A check that did not pass. The message holds no typed text."""


class Machine:
    def __init__(self, directory):
        self.socket = socket.socket(socket.AF_UNIX)
        self.socket.connect(str(directory / "qmp.sock"))
        self.replies = self.socket.makefile("r")
        self.replies.readline()
        self.random = random.Random(1)
        self.qmp("qmp_capabilities")

    def qmp(self, command, **arguments):
        request = {"execute": command, "arguments": arguments}
        self.socket.sendall(json.dumps(request).encode())
        while True:
            reply = json.loads(self.replies.readline())
            if "error" in reply:
                raise RuntimeError(reply["error"])
            if "return" in reply:
                return

    def key(self, name, down):
        """A key event and the 5 to 20 ms until the next one."""
        key = {"type": "qcode", "data": name}
        event = {"type": "key", "data": {"down": down, "key": key}}
        self.qmp("input-send-event", events=[event])
        time.sleep(self.random.uniform(0.005, 0.020))

    def type(self, names, overlap=False):
        """Overlapping keys: each goes up only after the next went down, as in fast typing."""
        previous = None
        for name in names:
            shift = len(name) == 1 and name.isupper()
            if shift:
                self.key("shift", True)
            self.key(name.lower(), True)
            if previous:
                self.key(previous, False)
                previous = None
            if overlap and not shift:
                previous = name
            else:
                self.key(name.lower(), False)
            if shift:
                self.key("shift", False)
        if previous:
            self.key(previous, False)

    def chord(self, *names):
        for name in names:
            self.key(name, True)
        for name in reversed(names):
            self.key(name, False)


def guest(command, check=True):
    environment = "export XDG_RUNTIME_DIR=/run/user/$(id -u); "
    result = subprocess.run(
        ["ssh", "-F", str(DIR / "ssh_config"), "guest", environment + command],
        capture_output=True, text=True, encoding="utf-8", timeout=90,
    )
    if check and result.returncode:
        raise RuntimeError(f"guest command failed: {command}\n{result.stderr}")
    return result.stdout


def until(condition, seconds):
    end = time.monotonic() + seconds
    while time.monotonic() < end:
        if condition():
            return True
        time.sleep(0.05)
    return False


def read(path):
    return guest(f"cat {path} 2>/dev/null", check=False)


def expect(path, expected, seconds=3):
    """The text must arrive, and must still be there a moment later."""
    until(lambda: read(path) == expected, seconds)
    time.sleep(0.2)
    actual = read(path)
    if actual != expected:
        same = 0
        while same < min(len(actual), len(expected)) and actual[same] == expected[same]:
            same += 1
        raise Failed(f"{len(actual)} characters instead of {len(expected)}, first {same} right")


def expect_layout(index):
    if active_layout() != index:
        raise Failed("the wrong Layout is active")


def shell(method, *arguments):
    signature = "u" * len(arguments)
    numbers = " ".join(map(str, arguments))
    return guest(
        "busctl --user call org.gnome.Shell /io/github/hasper16/Navpaky "
        f"io.github.hasper16.Navpaky {method} {signature} {numbers}"
    ).split()[1]


def active_layout():
    if DESKTOP == "gnome":
        return int(shell("Active"))
    return int(guest(KDE + "getLayout").split()[1])


def set_layout(index):
    if active_layout() == index:
        return
    if DESKTOP == "gnome":
        shell("Switch", active_layout(), index)
    else:
        guest(KDE + f"setLayout u {index}")
    if not until(lambda: active_layout() == index, 2):
        raise RuntimeError("the Layout could not be reset")


def new_log_lines():
    """What the helper wrote since the last call."""
    return guest("sudo journalctl _COMM=navpaky-keys -o cat -q "
                 "--cursor-file=/root/navpaky-cursor").splitlines()


def unclear_lines():
    """Why the session part had to say "no" since the last call: errors of D-Bus, no text."""
    lines = guest("journalctl --user -u navpaky-session -o cat -q "
                  "--cursor-file=unclear-cursor").splitlines()
    return [line for line in lines if line.startswith("focus: ")]


def unclear_answers():
    return len(unclear_lines())


def focus_times():
    """The focus answers since the last look at the log, and the slowest of them."""
    focus = answers(new_log_lines(), "focus")
    slowest = max((ms for _, ms in focus), default=0)
    refused = sum(yes == "no" for yes, _ in focus)
    times = f"{len(focus)} focus answers, {refused} no, slowest {slowest} ms"
    print(f"      {times}", flush=True)
    return slowest, times


def answers(lines, kind):
    """The answers in the log as (yes or no, milliseconds)."""
    found = [re.fullmatch(kind + r": (yes|no) after (\d+) ms", line) for line in lines]
    return [(match[1], int(match[2])) for match in found if match]


def kept():
    return int(guest("sudo cat /run/navpaky/kept"))


class Window:
    """An app in the guest that writes what it receives to self.out."""

    def __init__(self, kind):
        self.kind = kind
        self.out = f"{OUT}/{kind}"

    def __enter__(self):
        guest(f"mkdir -p {OUT}; rm -f {self.out}*")
        if self.kind == "terminal":
            reader = f"sh -c 'touch {self.out}.active; exec cat >> {self.out}'"
            program = {"gnome": "gnome-terminal --wait --", "plasma": "konsole --nofork -e"}
            command = f"{program[DESKTOP]} {reader}"
        elif self.kind == "qt-password":
            command = f"sh -c 'touch {self.out}.active; exec kdialog --password : > {self.out}'"
        else:
            command = f"navpaky-target {self.kind} {self.out}"
        guest(f"systemd-run --user --quiet --collect --unit=target {command}")
        if not until(lambda: guest(f"ls {self.out}.active 2>/dev/null", check=False), 60):
            self.__exit__()
            raise RuntimeError(f"the {self.kind} window did not get the keyboard")
        time.sleep(3 if self.kind in ("qt-password", "terminal") else 1)
        return self

    def __exit__(self, *_):
        # A snap moves itself out of the unit that started it.
        guest("systemctl --user stop target 'snap.firefox*' 'snap.chromium*'", check=False)
        guest("systemctl --user reset-failed 2>/dev/null", check=False)
        time.sleep(0.5)


def clear(machine):
    set_layout(0)
    machine.chord("ctrl", "a")
    machine.chord("backspace")


def repeat(times, attempt):
    """Stops early after some wrong attempts: the limits allow none."""
    wrong = []
    for index in range(times):
        try:
            attempt(index)
        except Failed as failure:
            wrong.append(str(failure))
        if len(wrong) == WRONG_LIMIT:
            break
    if wrong:
        raise Failed(f"{len(wrong)} of {index + 1} wrong; first: {wrong[0]}")
    return f"{times} of {times}"


def correct_word(machine, window, index):
    clear(machine)
    word, text = (SHORT, SHORT_TEXT) if index % 2 else (LONG, LONG_TEXT)
    machine.type([*word, "spc"])
    expect(window.out, text + " ")
    expect_layout(TARGET)


def expect_switches(lines, count):
    switches = answers(lines, "switch")
    slowest = max((ms for _, ms in switches), default=0)
    refused = [yes for yes, _ in switches if yes == "no"]
    if len(switches) != count or refused or slowest > SWITCH_LIMIT_MS:
        raise Failed(f"{len(switches)} switches, {len(refused)} refused, slowest {slowest} ms")
    return f"slowest switch {slowest} ms"


def check_word(machine, window):
    result = repeat(50, lambda index: correct_word(machine, window, index))
    return f"{result}, {expect_switches(new_log_lines(), 50)}"


def check_loaded(machine, window):
    """Twice as many busy programs as processors, so that the desktop answers late."""
    guest("systemd-run --user --quiet --collect --unit=load sh -c "
          "'for i in $(seq $((2 * $(nproc)))); do yes > /dev/null & done; wait'")
    try:
        return check_word(machine, window)
    finally:
        guest("systemctl --user stop load")


def check_typing_on(machine, window):
    """No pause after the Word: the next keys arrive while the Correction runs."""
    def attempt(_):
        clear(machine)
        machine.type([*LONG, "spc", *AFTER, "spc", *AFTER])
        expect(window.out, f"{LONG_TEXT} {AFTER_TEXT} {AFTER_TEXT}")
    return repeat(30, attempt)


def check_overlap(machine, window):
    def attempt(_):
        clear(machine)
        machine.type([*LONG, "spc", *AFTER], overlap=True)
        expect(window.out, f"{LONG_TEXT} {AFTER_TEXT}")
    return repeat(10, attempt)


def check_enter(machine, window):
    def attempt(_):
        clear(machine)
        guest(f"rm -f {window.out}.enter")
        machine.type([*SHORT, "ret"])
        expect(window.out + ".enter", SHORT_TEXT)
    return repeat(10, attempt)


def check_terminal(machine, window):
    def attempt(_):
        guest(f"truncate -s 0 {window.out}")
        set_layout(0)
        machine.type([*SHORT, "spc", *AFTER, "ret"])
        expect(window.out, f"{SHORT_TEXT} {AFTER_TEXT}\n")
    new_log_lines()
    unclear_lines()
    try:
        return repeat(10, attempt)
    finally:
        focus_times()
        for line in sorted(set(unclear_lines())):
            print(f"      {line}", flush=True)


def expect_nothing_kept(machine, window):
    clear(machine)
    new_log_lines()
    machine.type(SHORT)
    time.sleep(FOCUS_LIMIT_MS / 1000)
    if kept():
        raise Failed("Keystrokes are kept")
    machine.type(["spc"])
    expect(window.out, SHORT_WRONG + " ")
    expect_layout(0)
    # A refusal by the desktop, not a helper that nobody answered.
    if "no" not in [yes for yes, _ in answers(new_log_lines(), "focus")]:
        raise Failed("nobody said that it is a Password Field")


def check_password(machine, window):
    unclear_answers()
    result = repeat(10, lambda _: expect_nothing_kept(machine, window))
    return f"{result}, {unclear_answers()} without a clear answer"


def check_qt_password(machine, _):
    """The dialog writes its text when it closes, so each attempt has its own."""
    def attempt(_):
        with Window("qt-password") as window:
            set_layout(0)
            machine.chord("ctrl")  # the helper may still be silent from the last dialog
            new_log_lines()
            machine.type(SHORT)
            time.sleep(FOCUS_LIMIT_MS / 1000)
            if kept():
                raise Failed("Keystrokes are kept")
            machine.type(["spc"])
            time.sleep(0.5)
            expect_layout(0)
            if "no" not in [yes for yes, _ in answers(new_log_lines(), "focus")]:
                raise Failed("nobody said that it is a Password Field")
            machine.type(["ret"])
            expect(window.out, SHORT_WRONG + " \n")
    unclear_answers()
    result = repeat(10, attempt)
    return f"{result}, {unclear_answers()} without a clear answer"


# Temporary: what Chromium puts on the accessibility bus. Roles and states, no names, no text.
PROBE = """
import sys, time
from gi.repository import Gio, GLib
session = Gio.bus_get_sync(Gio.BusType.SESSION)
def call(bus, name, path, interface, method, arguments=None):
    return bus.call_sync(name, path, interface, method, arguments, None, 0, 2000, None).unpack()[0]
address = call(session, 'org.a11y.Bus', '/org/a11y/bus', 'org.a11y.Bus', 'GetAddress')
bus = Gio.DBusConnection.new_for_address_sync(address, 9, None, None)
def ask(element, method):
    return call(bus, *element, 'org.a11y.atspi.Accessible', method)
registry = ('org.a11y.atspi.Registry', '/org/a11y/atspi/accessible/root')
for app in ask(registry, 'GetChildren'):
    pid = call(bus, 'org.freedesktop.DBus', '/org/freedesktop/DBus', 'org.freedesktop.DBus',
               'GetConnectionUnixProcessID', GLib.Variant('(s)', (app[0],)))
    program = open(f'/proc/{pid}/comm').read().strip()
    print('probe app', program, pid, len(ask(app, 'GetChildren')))
    if 'chrom' not in program:
        continue
    for attempt in range(2):
        level, depth, total = [app], 0, 0
        while level and depth < 25:
            line, following = [], []
            for element in level[:300]:
                total += 1
                try:
                    bits = ask(element, 'GetState')[0]
                    children = ask(element, 'GetChildren')
                    role = ask(element, 'GetRole')
                except GLib.Error:
                    line.append('error')
                    continue
                following += children
                mark = ('A' if bits & 2 else '') + ('F' if bits & 4096 else '')
                line.append(f'{role}{mark}/{len(children)}')
            print('probe', attempt, depth, *line[:12])
            level, depth = following, depth + 1
        print('probe', attempt, 'elements', total)
        time.sleep(2)
"""


def probe():
    guest(f"cat > probe.py <<'EOF'{PROBE}EOF")
    print(guest("python3 probe.py 2>&1", check=False), flush=True)


def check_large_page(machine, window):
    def attempt(index):
        clear(machine)
        machine.type(["a", "b"])
        if not kept():
            raise Failed("no Keystroke is kept")
        correct_word(machine, window, index)
    new_log_lines()
    probe()
    try:
        result = repeat(10, attempt)
    finally:
        slowest, times = focus_times()
    if slowest > FOCUS_LIMIT_MS:
        raise Failed(times)
    return result


def check_delay(machine, _):
    clear(machine)
    new_log_lines()
    lines = []
    while not any(line.startswith("delay") for line in lines):
        machine.type([*"abcdefgh", "spc"] * 30)
        lines += new_log_lines()
    line = next(line for line in lines if line.startswith("delay"))
    median, most = map(int, re.search(r"median (\d+) us, 99% within (\d+) us", line).groups())
    if median >= 1000 or most >= 5000:
        raise Failed(line)
    return line


def check_access(_machine, _window):
    """The user can read no keyboard and write no uinput; another user gets no connection."""
    nodes = guest("for n in /dev/input/event* /dev/uinput; do "
                  "test -r $n -o -w $n && echo $n; done; true")
    if nodes:
        raise Failed(f"{len(nodes.split())} devices open to the user")
    connect = ("import socket; s = socket.socket(socket.AF_UNIX); s.settimeout(3); "
               "s.connect('/run/navpaky/session.sock'); print(len(s.recv(1)))")
    if guest(f'sudo -u nobody python3 -c "{connect}"', check=False).strip() != "0":
        raise Failed("another user stayed connected")
    return "refused"


def check_helper_gone(signal, seconds):
    """The keyboard must work again after the helper died or stopped answering."""
    def check(machine, window):
        clear(machine)
        guest(f"sudo systemctl kill --signal={signal} navpaky-keys")
        time.sleep(seconds)
        machine.type(["a", "b", "c"])
        try:
            expect(window.out, "abc")
        finally:
            guest("sudo systemctl restart navpaky-keys")
            time.sleep(4)
        return f"after {seconds} s"
    return check


def check_log(_machine, _window):
    """Every line the helper ever wrote has one of the known forms."""
    lines = guest("sudo journalctl _COMM=navpaky-keys -o cat -q").splitlines()
    unknown = [line for line in lines if not LOG_LINE.fullmatch(line)]
    if unknown or len(lines) < 100:
        raise Failed(f"{len(unknown)} of {len(lines)} lines have another form")
    return f"{len(lines)} lines"


def check_baseline(machine, window):
    """Without Navpaky the wrong text stays: the checks see what was really typed."""
    machine.type([*SHORT, "spc"])
    expect(window.out, SHORT_WRONG + " ")
    return "the wrong text stays"


def start_navpaky(layouts, extra=""):
    global TARGET
    TARGET = len(layouts) - 1
    if DESKTOP == "gnome":
        sources = ", ".join(f"('xkb', '{name}')" for name in layouts)
        guest(f'gsettings set org.gnome.desktop.input-sources sources "[{sources}]"')
        time.sleep(1)
    guest("systemctl --user stop navpaky-session 2>/dev/null; true")
    guest("sudo systemctl restart navpaky-keys")
    guest(
        "systemd-run --user --quiet --collect --unit=navpaky-session "
        "-p Restart=always -p RestartSec=200ms -p StartLimitIntervalSec=0 "
        f"/usr/local/bin/navpaky-session --socket /run/navpaky/session.sock "
        f"--desktop {DESKTOP} --from 0 --to {TARGET} {extra}"
    )
    time.sleep(3)
    guest("systemctl --user is-active navpaky-session; systemctl is-active navpaky-keys")


def plan(part, baseline):
    """What to check: with which Layouts, in which window, and how."""
    if baseline:
        return [(None, [("without Navpaky", kind, check_baseline) for kind in ("view", "entry")])]
    browsers = [
        ("Password Field", "firefox-password", check_password),
        ("Password Field", "chromium-password", check_password),
        ("text field in a large page", "firefox-text", check_large_page),
        ("text field in a large page", "chromium-text", check_large_page),
    ]
    if part == "browsers":
        return [(["us", "ua"], browsers)]
    checks = [
        ("word and Space", "view", check_word),
        ("keys typed during the Correction", "view", check_typing_on),
        ("overlapping keys", "view", check_overlap),
        ("Enter", "entry", check_enter),
        ("terminal", "terminal", check_terminal),
        ("delay of ordinary keys", "view", check_delay),
        ("Password Field", "password", check_password),
        *([("Password Field", None, check_qt_password)] if DESKTOP == "plasma" else []),
        ("the user's own access", None, check_access),
        ("helper killed", "entry", check_helper_gone("KILL", 0.5)),
        ("helper frozen", "entry", check_helper_gone("STOP", 5)),
        ("log without text", None, check_log),
    ]
    if DESKTOP == "plasma":
        return [(["us", "ua"], checks)]
    # The fourth Layout is in another keymap of GNOME Shell than the first three.
    four = [
        ("word and Space, four Layouts", "view", check_word),
        ("busy computer, four Layouts", "view", check_loaded),
    ]
    return [(["us", "ua"], checks), (["us", "de", "fr", "ua"], four)]


def run(machine, layouts, kind, check):
    """Returns whether the check passed, and the result."""
    try:
        if layouts:
            set_layout(0)
            new_log_lines()
        if not kind:
            return True, check(machine, None)
        with Window(kind) as window:
            return True, check(machine, window)
    except (Failed, RuntimeError, subprocess.TimeoutExpired) as error:
        return False, str(error)


def main(options):
    machine = Machine(DIR)
    machine.chord("esc")  # GNOME starts in the overview
    time.sleep(1)
    failures = 0
    for layouts, checks in plan(options.part, options.baseline):
        chosen = [c for c in checks if options.only in f"{c[0]} ({c[1]})"]
        if layouts and chosen:
            start_navpaky(layouts)
        for name, kind, check in chosen:
            passed, result = run(machine, layouts, kind, check)
            failures += not passed
            where = f" ({kind})" if kind else ""
            print(f"{'pass' if passed else 'FAIL'}  {name}{where}: {result}", flush=True)
    sys.exit(1 if failures else 0)


def configure(desktop, directory):
    global DESKTOP, DIR
    DESKTOP, DIR = desktop, directory


TARGET = 1
if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("desktop", choices=["gnome", "plasma"])
    parser.add_argument("directory", type=pathlib.Path)
    parser.add_argument("part", choices=["typing", "browsers"])
    parser.add_argument("--baseline", action="store_true")
    parser.add_argument("--only", default="")
    OPTIONS = parser.parse_args()
    configure(OPTIONS.desktop, OPTIONS.directory)
    main(OPTIONS)
