#!/usr/bin/env python3
"""Plants one fault per row of "Pass and fail" and wants the row to fail (task 4.7).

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
# GNOME Shell and the accessibility bus both recognise most Password Fields, so a fault of one of
# them shows only while the other one is not asked.
BLIND_SHELL = (GNOME, "Ok((Control::new(number),", "Ok((Control::new(number.max(1)),")
NO_SECOND_SOURCE = (GNOME, "let focused = self.accessibility.focus(process).await?;",
                    "let focused = Some(process);")
# name: (part, rows, [(file, old, new)]); "|" stands between several rows
FAULTS = {
    "no-wait-for-the-switch": ("typing", "word and Space (view)", [
        (GNOME, 'Ok(self.extension.call("Switch", &(from, to)).await?)',
         'let extension = self.extension.clone();\n        thread::spawn(move || {\n'
         '            thread::sleep(std::time::Duration::from_millis(30));\n'
         '            let _ = block_on(extension.call_noreply("Switch", &(from, to)));\n'
         '        });\n        Ok(from != to)')]),
    "keys-not-held-back": ("typing", "keys typed during", [
        (CORRECTION, "            held.later.push((code, down));\n            return Vec::new();",
         "            return vec![Action::Key { code, down }];")]),
    "held-keys-not-released": ("typing", "overlapping", [
        (CORRECTION, "mem::take(&mut self.down)\n            .into_iter()",
         "Vec::<Code>::new()\n            .into_iter()")]),
    "enter-before-the-word": ("typing", "Enter", [
        (CORRECTION, "            .chain([Action::Ask(request)])",
         "            .chain([Action::Key { code: trigger, down: true }, Action::Ask(request)])")]),
    "one-backspace-missing": ("typing", "terminal (terminal)|Qt text field", [
        (CORRECTION, "    for _ in strokes {", "    for _ in &strokes[1..] {")]),
    "wrong-target": ("typing", "four Layouts", [
        (GNOME, '"Switch", &(from, to)', '"Switch", &(from, to - 1)')]),
    "slow-switch": ("typing", "word and Space (view)", [
        (CORRECTION, "SWITCH_LIMIT: Duration = Duration::from_millis(500)",
         "SWITCH_LIMIT: Duration = Duration::from_millis(2000)"),
        (GNOME, "    pub async fn switch(&self, from: u32, to: u32) -> Result<bool> {\n",
         "    pub async fn switch(&self, from: u32, to: u32) -> Result<bool> {\n"
         "        thread::sleep(std::time::Duration::from_millis(600));\n")]),
    "slow-keys": ("typing", "delay", [
        (HELPER, "        self.perform(actions)?;\n        if passed",
         "        thread::sleep(Duration::from_millis(2));\n        self.perform(actions)?;\n"
         "        if passed")]),
    "password-not-recognised": (
        "typing", "Password Field (password)|Password Field for a PIN|Qt Password Field",
        [BLIND_SHELL, NO_SECOND_SOURCE]),
    "no-second-source": ("typing", "not on the accessibility bus", [NO_SECOND_SOURCE]),
    "text-in-the-log": ("typing", "log without", [
        (HELPER, '    systemd::notify("READY=1");',
         '    systemd::notify("READY=1");\n    println!("key 34");')]),
    "slow-focus": ("browsers", "text field", [
        (CORRECTION, "FOCUS_LIMIT: Duration = Duration::from_millis(300)",
         "FOCUS_LIMIT: Duration = Duration::from_millis(1000)"),
        (GNOME, "        let (Some(control), process) =",
         "        thread::sleep(std::time::Duration::from_millis(350));\n"
         "        let (Some(control), process) =")]),
    "password-not-recognised-in-browsers": (
        "browsers", "Password Field", [BLIND_SHELL, NO_SECOND_SOURCE]),
    "no-second-source-in-firefox": (
        "browsers", "(firefox-password)|new Firefox", [NO_SECOND_SOURCE]),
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
EXTENSION = "/usr/share/gnome-shell/extensions/navpaky@hasper16.github.io/extension.js"
# Faults of the installation: row, programs and what is done in the guest before it.
SETUP = {
    "keyboard-not-given-back": (
        "helper killed", "good",
        "sudo install -D -m 644 grabber.py /usr/local/lib/grabber.py; "
        "printf '[Service]\\nExecStopPost=/usr/bin/python3 /usr/local/lib/grabber.py\\n' "
        "| sudo install -D -m 644 /dev/stdin "
        "/etc/systemd/system/navpaky-keys.service.d/fault.conf; sudo systemctl daemon-reload"),
    "devices-open": (
        "the user's own", "good",
        "sudo rm -f /etc/systemd/system/navpaky-keys.service.d/fault.conf; "
        "sudo systemctl daemon-reload; sudo chmod 666 /dev/input/event* /dev/uinput"),
    "no-watchdog": (
        "helper frozen", "good",
        "sudo sed -i 's/^WatchdogSec=.*/WatchdogSec=0/' "
        "/etc/systemd/system/navpaky-keys.service; sudo systemctl daemon-reload"),
    # The Shell reads the extension only when it starts.
    "purpose-from-the-shells-copy": (
        "after ibus stopped", "no-second-source",
        "sudo sed -i 's/method.content_purpose === .*PASSWORD/"
        f"method._purpose === 8/; s/SECRET_HINTS) !== 0/0) !== 0/' {EXTENSION}; "
        "sudo systemctl reboot"),
    "hints-ignored": (
        "Qt Password Field", "no-second-source",
        "sudo sed -i 's/(method.content_hints & .*) !== 0/false/' "
        f"{EXTENSION}; sudo systemctl reboot"),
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
        rows += [(n, row, binaries / programs, setup)
                 for n, (row, programs, setup) in SETUP.items()]
    for name, row, programs, setup in rows:
        config = str(directory / "ssh_config")
        subprocess.run(["scp", "-q", "-F", config, *map(str, programs.glob("*")), "guest:"],
                       check=True)
        install = ("chmod +x navpaky-keys navpaky-session; "
                   "sudo install -m 755 navpaky-keys navpaky-session /usr/local/bin/; ")
        subprocess.run(["ssh", "-F", config, "guest", install + setup],
                       check="reboot" not in setup)
        if "reboot" in setup:
            wait_for_the_desktop(config)
        print(f"== {name}", flush=True)
        result = subprocess.run([sys.executable, LINUX / "vm/check.py", "gnome", directory, part,
                                 "--only", row], capture_output=True, text=True)
        print(result.stdout, result.stderr[-600:], flush=True)
        results = [line[:4] for line in result.stdout.splitlines()]
        if "FAIL" not in results or "pass" in results:
            missed.append(name)
    sys.exit(f"not caught: {missed}" if missed else 0)


if sys.argv[1] == "build":
    build(pathlib.Path(sys.argv[2]), sys.argv[3])
else:
    check(pathlib.Path(sys.argv[2]), pathlib.Path(sys.argv[3]), sys.argv[4])
