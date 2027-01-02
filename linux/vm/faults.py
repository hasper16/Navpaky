#!/usr/bin/env python3
"""Plants one fault per row of "Pass and fail" and wants the row to fail (task 4.7).

Usage: faults.py build gnome|plasma typing|browsers    builds the faulty programs
       faults.py check gnome|plasma typing|browsers    runs the rows with them
The good programs are in bin/ at the root of the repository and the virtual machine in vm/. The
faulty programs go to faulty/.
"""

import pathlib
import shutil
import subprocess
import sys
import time

LINUX = pathlib.Path(__file__).resolve().parent.parent
GOOD, FAULTY = LINUX.parent / "bin", LINUX.parent / "faulty"
MACHINE = LINUX.parent / "vm"
CONFIG = str(MACHINE / "ssh_config")
PROGRAMS = ("navpaky-keys", "navpaky-session", "navpaky-engine-test")
CORRECTION, HELPER = "src/correction.rs", "src/helper/main.rs"
GNOME, KDE = "src/session/gnome.rs", "src/session/kde.rs"
# GNOME Shell and the accessibility bus both recognise most Password Fields, so a fault of one of
# them shows only while the other one is not asked.
BLIND_SHELL = (GNOME, "Ok((Control::new(number),", "Ok((Control::new(number.max(1)),")
NO_SECOND_SOURCE = (GNOME, "let focused = self.accessibility.focus(process).await?;",
                    "let focused = Some(process);")
MOVED_ROW, ENGINE_ROW = "moved by the app", "engine library"
# On GNOME. name: (part, rows, [(file, old, new)]); "|" stands between several rows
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
    # In both reports of the focus: either of them ends the Word.
    "same-number-for-every-control": ("typing", MOVED_ROW, [
        (GNOME, "Ok((Control::new(number),", "Ok((Control::new(1),"),
        (GNOME, "Event::Moved(Control::new(number))", "Event::Moved(Control::new(1))")]),
    "focus-changes-not-reported": ("typing", "moved by the app into", [
        (GNOME, "if sender.send(Event::Moved(",
         "if number == u32::MAX && sender.send(Event::Moved(")]),
    "another-word-for-the-engine": ("typing", ENGINE_ROW, [
        ("src/engine_test/main.rs", "[19, 36, 34, 36,", "[19, 36, 34, 37,")]),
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
# Plasma has only what GNOME cannot show: KDE numbers the controls and learns of a focus change in
# its own way.
PLASMA_FAULTS = {
    "same-number-for-every-control": ("typing", MOVED_ROW, [
        (KDE, "Ok(Control::new(self.number))", "Ok(Control::new(1))"),
        (KDE, "        Control::new(self.number)\n", "        Control::new(1)\n")]),
    "focus-changes-not-reported": (
        "typing", "moved by the app at the first letter|moved by the app into",
        [(KDE, "        if !has_focus {", "        if true {")]),
}
# Takes the keyboard for a while when the Helper was killed, before systemd starts it again.
GRABBER = """
import fcntl, glob, os, time
if os.environ["EXIT_STATUS"] == "KILL":
    files = [open(path, "rb") for path in glob.glob("/dev/input/event*")]
    for file in files:
        fcntl.ioctl(file, 0x40044590, 1)
    time.sleep(8)
"""
EXTENSION = "/usr/share/gnome-shell/extensions/navpaky@hasper16.github.io/extension.js"
DROP_IN = "/etc/systemd/system/navpaky-keys.service.d/fault.conf"


def unit_with(*lines):
    """Changes the Helper's unit until the next fault."""
    text = "\\n".join(["[Service]", *lines, ""])
    return (f"printf '{text}' | sudo install -D -m 644 /dev/stdin {DROP_IN}; "
            "sudo systemctl daemon-reload")


# Faults of the installation, on GNOME: rows, programs and what is done in the guest before them.
SETUP = {
    "keyboard-not-given-back": (
        "helper killed", "good",
        "sudo install -D -m 644 grabber.py /usr/local/lib/grabber.py; "
        + unit_with("ExecStopPost=/usr/bin/python3 /usr/local/lib/grabber.py")),
    "devices-open": (
        "the user's own", "good", "sudo chmod 666 /dev/input/event* /dev/uinput"),
    "no-watchdog": ("helper frozen|" + ENGINE_ROW, "good", unit_with("WatchdogSec=0")),
    "library-hidden-from-the-unit": (
        ENGINE_ROW, "good", unit_with("InaccessiblePaths=/usr/local/lib/navpaky")),
    "stop-signal-without-effect": (
        ENGINE_ROW, "good", unit_with("KillSignal=SIGWINCH", "TimeoutStopSec=5")),
    "writable-code-allowed": (ENGINE_ROW, "good", unit_with("MemoryDenyWriteExecute=no")),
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


def build(faults):
    shutil.copytree(GOOD, FAULTY / "good")
    for name, (_, edits) in faults.items():
        before = {}
        for file, old, new in edits:
            path = LINUX / file
            text = path.read_text(encoding="utf-8")
            before.setdefault(path, text)
            if text.count(old) != 1:
                sys.exit(f"{name}: the place for the fault is gone")
            path.write_text(text.replace(old, new), encoding="utf-8")
        subprocess.run(["cargo", "build", "--locked", "--release", "-q"], cwd=LINUX, check=True)
        (FAULTY / name).mkdir()
        for program in PROGRAMS:
            shutil.copy2(LINUX / "target/release" / program, FAULTY / name)
        for path, text in before.items():
            path.write_text(text, encoding="utf-8")
        print("built", name, flush=True)


def wait_for_the_desktop():
    subprocess.run(["ssh", "-F", CONFIG, "-O", "exit", "guest"], check=False)
    time.sleep(10)
    for _ in range(90):
        if subprocess.run(["ssh", "-F", CONFIG, "guest", "systemctl --user is-active "
                           "graphical-session.target"], check=False).returncode == 0:
            time.sleep(10)
            return
        time.sleep(2)
    sys.exit("the desktop did not come back")


def check(desktop, part, faults):
    missed = []
    (FAULTY / "good" / "grabber.py").write_text(GRABBER, encoding="utf-8")
    plan = [(name, rows, name, "true") for name, (rows, _) in faults.items()]
    if (desktop, part) == ("gnome", "typing"):
        plan += [(name, *fault) for name, fault in SETUP.items()]
    install = (f"chmod +x {' '.join(PROGRAMS)}; "
               "sudo install -m 755 navpaky-keys navpaky-session /usr/local/bin/; "
               f"sudo rm -f {DROP_IN}; sudo systemctl daemon-reload; ")
    for name, rows, programs, setup in plan:
        files = map(str, (FAULTY / programs).glob("*"))
        subprocess.run(["scp", "-q", "-F", CONFIG, *files, "guest:"], check=True)
        subprocess.run(["ssh", "-F", CONFIG, "guest", install + setup],
                       check="reboot" not in setup)
        if "reboot" in setup:
            wait_for_the_desktop()
        print(f"== {name}", flush=True)
        result = subprocess.run([sys.executable, LINUX / "vm/check.py", desktop, MACHINE, part,
                                 "--only", rows], capture_output=True, text=True)
        print(result.stdout, result.stderr[-600:], flush=True)
        results = [line[:4] for line in result.stdout.splitlines()]
        if "FAIL" not in results or "pass" in results:
            missed.append(name)
    sys.exit(f"not caught: {missed}" if missed else 0)


def main(action, desktop, part):
    faults = {name: (rows, edits) for name, (where, rows, edits)
              in (FAULTS if desktop == "gnome" else PLASMA_FAULTS).items() if where == part}
    if action == "build":
        build(faults)
    else:
        check(desktop, part, faults)


def argument(number, known):
    """The known word itself, so that nothing from the command line gets into a command."""
    return known[known.index(sys.argv[number])]


main(argument(1, ("build", "check")), argument(2, ("gnome", "plasma")),
     argument(3, ("typing", "browsers")))
