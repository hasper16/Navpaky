#!/usr/bin/env python3
"""Plants one fault per row of "Pass and fail" and wants the row to fail (task 4.7, temporary).

Usage: faults.py build OUT PART     builds the faulty programs
       faults.py check DIR BIN PART  runs the rows with them in the virtual machine (GNOME)
"""

import pathlib
import shutil
import subprocess
import sys
import time

LINUX = pathlib.Path(__file__).resolve().parent.parent
CORRECTION, HELPER = "src/correction.rs", "src/helper/main.rs"
GNOME = "src/session/gnome.rs"
# name: (part, row, [(file, old, new)])
FAULTS = {
    "no-wait-for-the-switch": ("typing", "busy computer", [
        (GNOME, 'Ok(self.extension.call("Switch", &(from, to)).await?)',
         'let _ = self.extension.call_noreply("Switch", &(from, to)).await;\n        Ok(from != to)')]),
}
# Takes the keyboard for a while when the helper was killed, before systemd starts it again.
GRABBER = """
import fcntl, glob, os, time
if os.environ["EXIT_STATUS"] == "KILL":
    files = [open(path, "rb") for path in glob.glob("/dev/input/event*")]
    for file in files:
        fcntl.ioctl(file, 0x40044590, 1)
    time.sleep(8)
"""
# Faults of the installation: row and what is done in the guest before it.
SETUP = {
    "keyboard-not-given-back": (
        "helper killed", "sudo install -D -m 644 grabber.py /usr/local/lib/grabber.py; "
        "printf '[Service]\\nExecStopPost=/usr/bin/python3 /usr/local/lib/grabber.py\\n' "
        "| sudo install -D -m 644 /dev/stdin /etc/systemd/system/navpaky-keys.service.d/fault.conf; "
        "sudo systemctl daemon-reload"),
    "devices-open": ("the user's own", "sudo rm -f /etc/systemd/system/navpaky-keys.service.d/fault.conf; "
                     "sudo systemctl daemon-reload; sudo chmod 666 /dev/input/event* /dev/uinput"),
    "no-watchdog": ("helper frozen", "sudo sed -i 's/^WatchdogSec=.*/WatchdogSec=0/' "
                    "/etc/systemd/system/navpaky-keys.service; sudo systemctl daemon-reload"),
    "no-wait-for-the-keymap": (
        "four Layouts", "sudo sed -i 's/const applied = keymapChanged();/const applied = true;/' "
        "/usr/share/gnome-shell/extensions/navpaky@hasper16.github.io/extension.js; "
        "sudo systemctl reboot"),
}


def build(out, part):
    for name, (_, _, edits) in ((n, f) for n, f in FAULTS.items() if f[0] == part):
        before = {}
        for file, old, new in edits:
            path = LINUX / file
            text = path.read_text(encoding="utf-8")
            before.setdefault(path, text)
            if text.count(old) != 1:
                sys.exit(f"{name}: the place for the fault is gone")
            path.write_text(text.replace(old, new), encoding="utf-8")
        subprocess.run(["cargo", "build", "--locked", "--release", "-q"], cwd=LINUX, check=True)
        (out / name).mkdir(parents=True)
        for program in ("navpaky-keys", "navpaky-session"):
            shutil.copy2(LINUX / "target/release" / program, out / name)
        for path, text in before.items():
            path.write_text(text, encoding="utf-8")
        print("built", name, flush=True)


def wait_for_the_desktop(config):
    subprocess.run(["ssh", "-F", config, "-O", "exit", "guest"], check=False)
    time.sleep(10)
    for _ in range(90):
        if subprocess.run(["ssh", "-F", config, "guest", "systemctl --user is-active "
                           "graphical-session.target"], check=False).returncode == 0:
            time.sleep(10)
            return
        time.sleep(2)
    sys.exit("the desktop did not come back")


def check(directory, binaries, part):
    missed = []
    (binaries / "good" / "grabber.py").write_text(GRABBER, encoding="utf-8")
    rows = [(n, row, binaries / n, "true") for n, (p, row, _) in FAULTS.items() if p == part]
    if part == "typing":
        rows += [(n, row, binaries / "good", setup) for n, (row, setup) in SETUP.items()]
    for name, row, programs, setup in rows:
        config = str(directory / "ssh_config")
        subprocess.run(["scp", "-q", "-F", config, *map(str, programs.glob("*")), "guest:"],
                       check=True)
        subprocess.run(["ssh", "-F", config, "guest", f"chmod +x navpaky-keys navpaky-session; "
                        f"sudo install -m 755 navpaky-keys navpaky-session /usr/local/bin/; {setup}"],
                       check="reboot" not in setup)
        if "reboot" in setup:
            wait_for_the_desktop(config)
        print(f"== {name}", flush=True)
        result = subprocess.run([sys.executable, LINUX / "vm/check.py", "gnome", directory, part,
                                 "--only", row], capture_output=True, text=True)
        print(result.stdout, result.stderr[-600:], flush=True)
        if "FAIL" not in result.stdout:
            missed.append(name)
    sys.exit(f"not caught: {missed}" if missed else 0)


if sys.argv[1] == "build":
    build(pathlib.Path(sys.argv[2]), sys.argv[3])
else:
    check(pathlib.Path(sys.argv[2]), pathlib.Path(sys.argv[3]), sys.argv[4])
