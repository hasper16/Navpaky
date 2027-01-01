#!/usr/bin/env python3
"""Presses keys on the virtual machine's keyboard and checks what the apps in it received.

Usage: check.py gnome|plasma DIR [--baseline]
Prints the name and result of each check, never the text: it says how many characters differ.
"""

import json
import pathlib
import socket
import subprocess
import sys
import time

DESKTOP, DIR = sys.argv[1], pathlib.Path(sys.argv[2])
OUT = "/home/tester/navpaky-check"

# Invented words, typed with the English Layout active and expected in the Ukrainian one.
# A capital letter means the key is pressed with Shift.
SHORT = ["G", "k", "dot", "v", "comma", "f"]
SHORT_TEXT, SHORT_WRONG = "Плюмба", "Gk.v,f"
LONG = [*"comma e h v j k s n f bracket_left f y t r j g k dot d f".split()]
LONG_TEXT = "бурмолітаханекоплюва"
AFTER, AFTER_TEXT = ["r", "f", "r"], "как"


class Machine:
    def __init__(self):
        self.socket = socket.socket(socket.AF_UNIX)
        self.socket.connect(str(DIR / "qmp.sock"))
        self.replies = self.socket.makefile("r")
        self.replies.readline()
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
        key = {"type": "qcode", "data": name}
        event = {"type": "key", "data": {"down": down, "key": key}}
        self.qmp("input-send-event", events=[event])

    def type(self, names, gap=0.03, overlap=False):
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
            time.sleep(gap / 2)
            if overlap and not shift:
                previous = name
            else:
                self.key(name.lower(), False)
            if shift:
                self.key("shift", False)
            time.sleep(gap / 2)
        if previous:
            self.key(previous, False)

    def chord(self, *names):
        for name in names:
            self.key(name, True)
        for name in reversed(names):
            self.key(name, False)
        time.sleep(0.05)


def guest(command, check=True, text=None):
    environment = "export XDG_RUNTIME_DIR=/run/user/$(id -u); "
    result = subprocess.run(
        ["ssh", "-F", str(DIR / "ssh_config"), "guest", environment + command],
        input=text, capture_output=True, text=True, encoding="utf-8", timeout=60,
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


def difference(actual, expected):
    """What is wrong with the text, without the text."""
    if actual == expected:
        return None
    same = 0
    while same < min(len(actual), len(expected)) and actual[same] == expected[same]:
        same += 1
    return f"{len(actual)} characters instead of {len(expected)}, the first {same} are right"


def expect(path, expected, seconds=3):
    """The text must arrive, and must still be there a moment later."""
    until(lambda: read(path) == expected, seconds)
    time.sleep(0.2)
    return difference(read(path), expected)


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


KDE = "busctl --user call org.kde.keyboard /Layouts org.kde.KeyboardLayouts "


def set_layout(index):
    if active_layout() == index:
        return
    if DESKTOP == "gnome":
        shell("Switch", active_layout(), index)
    else:
        guest(KDE + f"setLayout u {index}")
    if not until(lambda: active_layout() == index, 2):
        raise RuntimeError("the Layout could not be reset")


class Window:
    """An app in the guest that writes what it receives to self.out."""

    def __init__(self, kind):
        self.kind = kind
        self.out = f"{OUT}/{kind}"

    def __enter__(self):
        guest(f"mkdir -p {OUT}; rm -f {self.out}*")
        if self.kind == "terminal":
            reader = f"sh -c 'touch {self.out}.active; exec cat > {self.out}'"
            program = {"gnome": "gnome-terminal --wait --", "plasma": "konsole --nofork -e"}
            command = f"{program[DESKTOP]} {reader}"
        elif self.kind == "qt-password":
            command = f"sh -c 'touch {self.out}.active; exec kdialog --password : > {self.out}'"
        else:
            command = f"navpaky-target {self.kind} {self.out}"
        guest(f"systemd-run --user --quiet --collect --unit=target {command}")
        if not until(lambda: guest(f"ls {self.out}.active 2>/dev/null", check=False), 20):
            raise RuntimeError(f"the {self.kind} window did not get the keyboard")
        time.sleep(3 if self.kind == "qt-password" else 1)
        return self

    def __exit__(self, *_):
        guest("systemctl --user stop target", check=False)
        time.sleep(0.5)


def clear(machine):
    set_layout(0)
    machine.chord("ctrl", "a")
    machine.chord("backspace")


def check_word(machine, window, repeat=20):
    wrong = []
    for attempt in range(repeat):
        clear(machine)
        word, text = (SHORT, SHORT_TEXT) if attempt % 2 else (LONG, LONG_TEXT)
        machine.type([*word, "spc"], gap=0.01 if attempt % 4 < 2 else 0.04)
        wrong.append(expect(window.out, text + " "))
        if active_layout() != TARGET and not wrong[-1]:
            wrong[-1] = "the Layout did not change"
    failed = [w for w in wrong if w]
    return f"{len(failed)} of {repeat} wrong; first: {failed[0]}" if failed else None


def check_typing_on(machine, window):
    """No pause after the Word: the next keys arrive while the Correction runs."""
    failed = []
    for _ in range(10):
        clear(machine)
        machine.type([*LONG, "spc", *AFTER, "spc", *AFTER], gap=0.01)
        failed.append(expect(window.out, f"{LONG_TEXT} {AFTER_TEXT} {AFTER_TEXT}"))
    failed = [f for f in failed if f]
    return f"{len(failed)} of 10 wrong; first: {failed[0]}" if failed else None


def check_overlap(machine, window):
    clear(machine)
    machine.type([*LONG, "spc", *AFTER], gap=0.02, overlap=True)
    return expect(window.out, f"{LONG_TEXT} {AFTER_TEXT}")


def check_enter(machine, window):
    clear(machine)
    machine.type([*SHORT, "ret"])
    return expect(window.out + ".enter", SHORT_TEXT)


def check_terminal(machine, window):
    set_layout(0)
    machine.type([*SHORT, "spc", *AFTER, "ret"])
    return expect(window.out, f"{SHORT_TEXT} {AFTER_TEXT}\n")


def check_password(machine, window):
    clear(machine)
    machine.type([*SHORT, "spc"])
    time.sleep(1)
    expected = SHORT_WRONG + " "
    if window.kind == "qt-password":  # writes the text when it closes
        machine.type(["ret"])
        expected += "\n"
    wrong = expect(window.out, expected)
    if wrong or active_layout() != 0:
        return wrong or "the Layout changed"
    # A refusal by the session part, not a Correction that never started.
    log = guest("sudo journalctl -u navpaky-keys -o cat -n 2").splitlines()
    if len(log) < 2 or log[0] == "no session part" or not log[1].startswith("switched: false"):
        return "nobody refused the switch"
    return None


def check_access(machine, _):
    """The user can read no keyboard, write no uinput, and another user gets no connection."""
    nodes = guest("for n in /dev/input/event* /dev/uinput; do test -r $n -o -w $n && echo $n; done; true")
    if nodes:
        return f"{len(nodes.split())} devices open to the user"
    connect = (
        "import socket; s = socket.socket(socket.AF_UNIX); "
        "s.connect('/run/navpaky/session.sock'); s.settimeout(3); print(len(s.recv(1)))"
    )
    answer = guest(f'sudo -u nobody python3 -c "{connect}"').strip()
    return None if answer == "0" else "another user stayed connected"


def check_helper_gone(machine, window, signal, seconds):
    """The keyboard must work again after the helper died or stopped answering."""
    clear(machine)
    guest(f"sudo systemctl kill --signal={signal} navpaky-keys")
    time.sleep(seconds)
    machine.type(["a", "b", "c"])
    wrong = expect(window.out, "abc")
    guest("sudo systemctl restart navpaky-keys")
    time.sleep(4)
    return wrong


def check_baseline(machine, window):
    """Without Navpaky the wrong text stays: the checks see what was really typed."""
    machine.type([*SHORT, "spc"])
    return expect(window.out, SHORT_WRONG + " ")


TARGET = 1


def start_navpaky(layouts):
    global TARGET
    TARGET = len(layouts) - 1
    if DESKTOP == "gnome":
        sources = ", ".join(f"('xkb', '{name}')" for name in layouts)
        guest(f'gsettings set org.gnome.desktop.input-sources sources "[{sources}]"')
        time.sleep(1)
    guest("systemctl --user stop navpaky-session 2>/dev/null; true")
    guest(
        "systemd-run --user --quiet --collect --unit=navpaky-session "
        f"/usr/local/bin/navpaky-session --desktop {DESKTOP} --from 0 --to {TARGET}"
    )
    guest("sudo systemctl restart navpaky-keys")
    time.sleep(4)
    guest("systemctl --user is-active navpaky-session; systemctl is-active navpaky-keys")


def plan():
    """What to check: with which Layouts, in which window, and how."""
    checks = [
        ("word and Space, repeated", "view", check_word),
        ("keys typed during the Correction", "view", check_typing_on),
        ("keys that overlap", "view", check_overlap),
        ("Enter as the Trigger Key", "entry", check_enter),
        ("terminal", "terminal", check_terminal),
        ("password entry", "password", check_password),
        ("the user's own access", "entry", check_access),
        ("helper killed", "entry", lambda m, w: check_helper_gone(m, w, "KILL", 0.5)),
        ("helper stopped", "entry", lambda m, w: check_helper_gone(m, w, "STOP", 5)),
    ]
    if "--baseline" in sys.argv:
        return [(None, [("without Navpaky", kind, check_baseline) for kind in ("view", "entry")])]
    if DESKTOP == "plasma":
        checks.insert(6, ("password dialog of KDE", "qt-password", check_password))
        return [(["us", "ua"], checks)]
    # The fourth Layout is in another keymap of GNOME Shell than the first three.
    return [(["us", "ua"], checks), (["us", "de", "fr", "ua"], checks[:2])]


def run(machine, layouts, kind, check):
    try:
        if layouts:
            set_layout(0)  # not possible once a Password Field has the focus
        with Window(kind) as window:
            return check(machine, window)
    except (RuntimeError, subprocess.TimeoutExpired) as error:
        return str(error)


def main():
    machine = Machine()
    machine.chord("esc")  # GNOME starts in the overview
    time.sleep(1)
    failures = 0
    for layouts, checks in plan():
        if layouts:
            start_navpaky(layouts)
        count = f", {len(layouts)} Layouts" if layouts else ""
        for name, kind, check in checks:
            wrong = run(machine, layouts, kind, check)
            if wrong:
                failures += 1
                picture = DIR / f"failure-{failures}.png"
                machine.qmp("screendump", filename=str(picture.resolve()), format="png")
            print(f"{'FAIL' if wrong else 'pass'}  {name} ({kind}{count})"
                  + (f": {wrong}" if wrong else ""), flush=True)
    sys.exit(1 if failures else 0)


main()
