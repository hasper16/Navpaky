//! The helper with real input devices of the kernel. Needs root, so CI runs these apart.
//!
//! Failures name the check only, never the keys.

use std::fs;
use std::io::{Read, Write};
use std::os::unix::net::{UnixDatagram, UnixStream};
use std::os::unix::process::CommandExt;
use std::path::{Path, PathBuf};
use std::process::{Child, Command};
use std::thread;
use std::time::{Duration, Instant};

use evdev::uinput::VirtualDevice;
use evdev::{AttributeSet, Device, EventType, InputEvent, KeyCode};
use navpaky_linux::messages::{Answer, Control, Request, RequestKind};

const OWN_KEYBOARD: &str = "Navpaky virtual keyboard";
const TEST_KEYBOARD: &str = "Navpaky test keyboard";
const NOBODY: u32 = 65_534;
/// The short invented Word of the prototype, as key codes. Its first key goes with Shift.
const WORD: [u16; 6] = [34, 37, 52, 47, 51, 33];
const SHIFT: u16 = 42;
const SPACE: u16 = 57;
const BACKSPACE: u16 = 14;

type KeyEvent = (u16, i32);

/// A running helper between a keyboard of the test and its own virtual keyboard.
struct Bench {
    directory: PathBuf,
    keyboard: VirtualDevice,
    helper: Child,
    output: Device,
}

impl Bench {
    fn start(name: &str) -> Self {
        let directory = std::env::temp_dir().join(format!("navpaky-{name}-{}", std::process::id()));
        fs::create_dir(&directory).expect("no directory for the test");
        let keys: AttributeSet<KeyCode> = (1..=248).map(KeyCode::new).collect();
        let keyboard = VirtualDevice::builder()
            .and_then(|builder| builder.name(TEST_KEYBOARD).with_keys(&keys))
            .and_then(evdev::uinput::VirtualDeviceBuilder::build)
            .expect("no keyboard for the test");
        wait_for("the keyboard of the test", || find(TEST_KEYBOARD));

        let systemd = UnixDatagram::bind(directory.join("notify")).expect("no socket");
        systemd
            .set_read_timeout(Some(Duration::from_secs(10)))
            .expect("no timeout");
        let log = fs::File::create(directory.join("log")).expect("no log");
        let helper = Command::new(env!("CARGO_BIN_EXE_navpaky-keys"))
            .args(["--uid", "0", "--socket"])
            .arg(directory.join("session"))
            .arg("--kept")
            .arg(directory.join("kept"))
            .env("NOTIFY_SOCKET", directory.join("notify"))
            .stdout(log)
            .spawn()
            .expect("the helper did not start");
        for expected in ["READY=1", "WATCHDOG=1"] {
            let mut message = [0; 32];
            let length = systemd.recv(&mut message).expect("the helper is silent");
            assert_eq!(&message[..length], expected.as_bytes());
        }
        let (_, output) = wait_for("the virtual keyboard", || find(OWN_KEYBOARD));
        Self {
            directory,
            keyboard,
            helper,
            output,
        }
    }

    fn send(&mut self, (code, value): KeyEvent) {
        let event = InputEvent::new(EventType::KEY.0, code, value);
        self.keyboard.emit(&[event]).expect("no key was sent");
    }

    fn tap(&mut self, code: u16) {
        self.send((code, 1));
        self.send((code, 0));
    }

    fn type_word(&mut self) {
        self.send((SHIFT, 1));
        self.tap(WORD[0]);
        self.send((SHIFT, 0));
        for code in &WORD[1..] {
            self.tap(*code);
        }
        self.tap(SPACE);
    }

    /// Waits for this many key events of the virtual keyboard.
    fn receive(&mut self, count: usize) -> Vec<KeyEvent> {
        let mut received = Vec::new();
        while received.len() < count {
            let events = self.output.fetch_events().expect("no key arrived");
            received.extend(
                events
                    .filter(|event| event.event_type() == EventType::KEY)
                    .map(|event| (event.code(), event.value())),
            );
        }
        received
    }

    /// Plays the session part: every control is this one, and every switch succeeds.
    fn connect(&self, control: Option<Control>) {
        let mut stream = UnixStream::connect(self.directory.join("session")).expect("no helper");
        thread::spawn(move || {
            let mut bytes = [0; Request::LENGTH];
            while stream.read_exact(&mut bytes).is_ok() {
                let request = Request::from_bytes(bytes).expect("not a request");
                let number = request.number;
                let answer = match request.kind {
                    RequestKind::Focus => Answer::Focus { number, control },
                    RequestKind::Switch => Answer::Switch {
                        number,
                        switched: true,
                    },
                };
                if stream.write_all(&answer.to_bytes()).is_err() {
                    return;
                }
            }
        });
        // The helper has to take the connection before the first key.
        thread::sleep(Duration::from_millis(100));
    }

    fn log(&self) -> String {
        fs::read_to_string(self.directory.join("log")).expect("no log")
    }

    fn kept(&self) -> String {
        fs::read_to_string(self.directory.join("kept")).expect("no counter")
    }

    fn expect_correction(&mut self) {
        self.type_word();
        let expected = corrected_word();
        let received = self.receive(expected.len());
        assert!(received == expected, "other keys than a Correction");
    }
}

impl Drop for Bench {
    fn drop(&mut self) {
        let _ = self.helper.kill();
        let _ = self.helper.wait();
        let _ = fs::remove_dir_all(&self.directory);
    }
}

fn find(name: &str) -> Option<(PathBuf, Device)> {
    evdev::enumerate().find(|(_, device)| device.name() == Some(name))
}

fn wait_for<T>(what: &str, mut look: impl FnMut() -> Option<T>) -> T {
    let end = Instant::now() + Duration::from_secs(5);
    loop {
        if let Some(found) = look() {
            return found;
        }
        assert!(Instant::now() < end, "timed out: {what}");
        thread::sleep(Duration::from_millis(20));
    }
}

fn taps(codes: &[u16]) -> Vec<KeyEvent> {
    codes.iter().flat_map(|&c| [(c, 1), (c, 0)]).collect()
}

fn word_as_typed() -> Vec<KeyEvent> {
    let mut events = vec![(SHIFT, 1)];
    events.extend(taps(&WORD[..1]));
    events.push((SHIFT, 0));
    events.extend(taps(&WORD[1..]));
    events
}

fn corrected_word() -> Vec<KeyEvent> {
    let mut events = word_as_typed();
    events.extend(taps(&[BACKSPACE; WORD.len()]));
    events.extend(word_as_typed());
    events.extend(taps(&[SPACE]));
    events
}

fn open_files(process: u32) -> Vec<PathBuf> {
    fs::read_dir(format!("/proc/{process}/fd"))
        .expect("the helper has ended")
        .filter_map(|entry| fs::read_link(entry.ok()?.path()).ok())
        .collect()
}

#[test]
#[ignore = "needs root and uinput"]
fn keys_pass_in_order_and_the_own_keyboard_is_not_read() {
    let mut bench = Bench::start("order");
    let files = open_files(bench.helper.id());
    let (test_keyboard, _) = find(TEST_KEYBOARD).expect("the keyboard is gone");
    let (own_keyboard, _) = find(OWN_KEYBOARD).expect("the virtual keyboard is gone");
    assert!(files.contains(&test_keyboard), "the keyboard is not read");
    assert!(!files.contains(&own_keyboard), "own keys would be read");

    // No letters, so nobody has to be asked. A reader's buffer in the kernel holds 64 events.
    for round in 0..100 {
        let codes: Vec<u16> = (0..10).map(|key| 59 + (key * 7 + round) % 10).collect();
        for &code in &codes {
            bench.tap(code);
        }
        assert!(bench.receive(20) == taps(&codes), "round {round}");
    }
    wait_for("the delay of 1,000 keys", || {
        bench.log().contains("delay of 1000 keys").then_some(())
    });
}

#[test]
#[ignore = "needs root and uinput"]
fn log_of_a_correction_holds_no_keys() {
    let mut bench = Bench::start("log");
    bench.connect(Control::new(1));
    bench.expect_correction();
    wait_for("an empty counter", || {
        (bench.kept().trim() == "0").then_some(())
    });
    let lines: Vec<String> = bench
        .log()
        .lines()
        .map(|line| line.replace(|c: char| c.is_ascii_digit(), ""))
        .collect();
    let expected = [
        "keyboards: ",
        "focus: yes after  ms",
        "focus: yes after  ms",
        "switch: yes after  ms",
    ];
    assert!(lines == expected, "the log has other lines");
}

#[test]
#[ignore = "needs root and uinput"]
fn password_field_is_left_alone_and_not_kept() {
    let mut bench = Bench::start("password");
    bench.connect(None);
    bench.type_word();
    let mut expected = word_as_typed();
    expected.extend(taps(&[SPACE]));
    let received = bench.receive(expected.len());
    assert!(received == expected, "the keys did not pass unchanged");
    bench.tap(WORD[0]);
    bench.receive(2);
    thread::sleep(Duration::from_millis(50));
    assert_eq!(bench.kept().trim(), "0");
}

#[test]
#[ignore = "needs root and uinput"]
fn another_user_is_disconnected_and_corrections_go_on() {
    let mut bench = Bench::start("user");
    bench.connect(Control::new(1));
    assert!(is_disconnected(&bench.directory.join("session")));
    bench.expect_correction();
}

/// Whether the helper closes the connection of another user without sending anything.
fn is_disconnected(socket: &Path) -> bool {
    let script = "import socket, sys\n\
                  s = socket.socket(socket.AF_UNIX)\n\
                  s.settimeout(3)\n\
                  s.connect(sys.argv[1])\n\
                  sys.exit(len(s.recv(1)))";
    Command::new("python3")
        .args(["-c", script])
        .arg(socket)
        .uid(NOBODY)
        .status()
        .expect("no Python")
        .success()
}
