//! Tries the engine library where the Helper runs: in its systemd unit and beside the Rust
//! runtime (design D4, task 4.6). A test program, not a part of the Helper.
//!
//! `check.py` installs it in the Helper's place, so the unit stays as it is. It corrects an
//! invented Word many times and then answers systemd as the Helper does. It prints no message to
//! the engine and no answer, because both hold typed text.

mod library;
#[path = "../helper/systemd.rs"]
mod systemd;

use std::ptr;
use std::thread;
use std::time::{Duration, Instant};

use library::Engine;
use navpaky_linux::keys;
use nix::libc;

/// The Key Maps of English (US) and Ukrainian from the engine's tests.
const ENGLISH: &str = include_str!("../../../tests/fixtures/keymaps/00000409.json");
const UKRAINIAN: &str = include_str!("../../../tests/fixtures/keymaps/00000422.json");

/// The keys of an invented Ukrainian word, "кополява", and what the engine answers to them.
const WORD: [u16; 8] = [19, 36, 34, 36, 37, 44, 32, 33];
const REPLACEMENT: &str = r#""replacement":"\u043A\u043E\u043F\u043E\u043B\u044F\u0432\u0430""#;
/// Enough Words for the runtime of .NET to clean up its memory on the way.
const TIMES: u32 = 1000;

/// A less aggressive engine waits for the next Word before it corrects an invented one.
const START: &str = r#"{"settings": {
    "autoCorrectionEnabled": true, "triggerKeys": ["space"], "excludedApps": [],
    "skipAfterManualLayoutSwitch": true, "sensitivity": "aggressive",
    "statisticsEnabled": false, "analysisLogEnabled": false,
    "repeatedHotkeyFixesPreviousWord": false, "correctSwappedLetters": false,
    "correctNeighbouringKey": false, "correctUkrainianEAndY": false
}}"#;
/// No key has a modifier here, and the focus is always known.
const KEY: &str = r#""shift": false, "capsLock": false, "altGr": false, "control": false,
    "alt": false, "windows": false, "focusConfirmed": true"#;

/// As often as the Helper.
const WATCHDOG_PING: Duration = Duration::from_millis(500);

fn main() {
    let writable_code = if gets_writable_code() {
        "allowed"
    } else {
        "refused"
    };
    println!("engine: writable code {writable_code}");
    match correct_words() {
        Ok(result) => println!("engine: {result}"),
        Err(error) => {
            // The name of a file, a function or a check, or a status; never typed text.
            eprintln!("engine: {error}");
            std::process::exit(1);
        }
    }
    // Only now, so that a start succeeds only with the Corrections made.
    systemd::notify("READY=1");
    loop {
        systemd::notify("WATCHDOG=1");
        thread::sleep(WATCHDOG_PING);
    }
}

/// Asks for memory that is both writable and executable. The unit forbids it, so a refusal shows
/// that the engine ran under that rule.
fn gets_writable_code() -> bool {
    let access = libc::PROT_WRITE | libc::PROT_EXEC;
    let kind = libc::MAP_PRIVATE | libc::MAP_ANONYMOUS;
    // SAFETY: a new mapping where the kernel has room for it, and nothing uses it.
    unsafe { libc::mmap(ptr::null_mut(), 4096, access, kind, -1, 0) != libc::MAP_FAILED }
}

/// Starts the engine and makes the Corrections. Returns how long that took.
fn correct_words() -> Result<String, String> {
    let begin = Instant::now();
    let mut host = Host {
        engine: Engine::start(START)?,
        time: 0,
    };
    let (english, ukrainian) = (layout("en", ENGLISH)?, layout("uk", UKRAINIAN)?);
    let layouts = format!(r#""layouts": [{english}, {ukrainian}]"#);
    let answer = host.send("layoutsInstalledChanged", &layouts)?;
    if !answer.contains(r#""activeLanguages":["en","uk"]"#) {
        return Err("a Language Profile is not loaded".to_owned());
    }
    let focus = r#""app": "test", "isPassword": false, "isElevated": false"#;
    host.send("focusChanged", focus)?;
    let loaded = begin.elapsed().as_millis();

    let first = host.correct()?.as_micros();
    let begin = Instant::now();
    for _ in 0..TIMES {
        host.correct()?;
    }
    let all = begin.elapsed().as_millis();
    Ok(format!(
        "ready after {loaded} ms, first Word corrected in {first} us, {TIMES} Words in {all} ms"
    ))
}

/// A Key Map as the engine takes it: under the host's own name, with its Language.
fn layout(language: &str, map: &str) -> Result<String, String> {
    let keys = map.find(r#""keys""#).ok_or("a Key Map has no keys")?;
    let keys = &map[keys..];
    Ok(format!(
        r#"{{"id": "{language}", "language": "{language}", {keys}"#
    ))
}

/// Talks to the engine as the Helper of the product will.
struct Host {
    engine: Engine,
    /// In microseconds. The engine needs a clock that goes forward, not the right time.
    time: u64,
}

impl Host {
    /// Sends one event. `fields` stands after its type and time.
    fn send(&mut self, event: &str, fields: &str) -> Result<String, String> {
        self.time += 20_000;
        let time = self.time;
        let message = format!(r#"{{"type": "{event}", "time": {time}, {fields}}}"#);
        self.engine.handle(&message)
    }

    fn key(&mut self, code: u16, kind: &str, held: bool) -> Result<String, String> {
        let fields = format!(r#""scanCode": {code}, "kind": "{kind}", "held": {held}, {KEY}"#);
        self.send("keyDown", &fields)
    }

    fn layout_changed(&mut self, layout: &str) -> Result<String, String> {
        let fields = format!(r#""layout": "{layout}", "byUser": false"#);
        self.send("layoutChanged", &fields)
    }

    /// Types the Word in the wrong Layout. Returns how long the engine took for the Correction.
    fn correct(&mut self) -> Result<Duration, String> {
        self.layout_changed("en")?;
        for code in WORD {
            self.key(code, "character", false)?;
        }
        let begin = Instant::now();
        let answer = self.key(keys::SPACE, "space", true)?;
        let took = begin.elapsed();
        if !answer.contains(REPLACEMENT) {
            return Err("the Word is not corrected".to_owned());
        }
        let answer = self.send("replacementFinished", r#""applied": true"#)?;
        if !answer.contains(r#"{"type":"switchLayout","layout":"uk"}"#) {
            return Err("the Layout is not switched".to_owned());
        }
        self.layout_changed("uk")?;
        Ok(took)
    }
}
