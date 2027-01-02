//! The privileged Helper: holds the keyboards, passes keys on and replays a corrected Word.
//!
//! Keystrokes never leave this process. The Session Part gets the number and the kind of a
//! request (design D4).

mod devices;
mod socket;
mod systemd;

use std::collections::VecDeque;
use std::fs::File;
use std::io::{self, Write};
use std::net::Shutdown;
use std::os::unix::fs::{FileExt, OpenOptionsExt};
use std::os::unix::net::UnixStream;
use std::sync::mpsc::{self, Receiver, RecvTimeoutError};
use std::thread;
use std::time::{Duration, Instant, SystemTime};

use evdev::uinput::VirtualDevice;
use evdev::{EventType, InputEvent};
use navpaky_linux::correction::{Action, Corrector, Keystroke, SWITCH_LIMIT};
use navpaky_linux::delays::Delays;
use navpaky_linux::messages::{Answer, Request, RequestKind};

/// A quarter of the watchdog's limit.
const WATCHDOG_PING: Duration = Duration::from_millis(500);
/// A Session Part that does not read must not hold the keyboard up.
const WRITE_LIMIT: Duration = Duration::from_millis(1);
/// A reader's buffer in the kernel holds 64 events, and a replay can be longer.
const PAUSE_AFTER_REPLAYED_KEY: Duration = Duration::from_millis(1);
/// The desktop needs a moment to open a new keyboard; keys sent before that are lost.
const DESKTOP_OPENS_KEYBOARD: Duration = Duration::from_secs(1);

/// What the other threads tell the main thread (design D8).
enum Event {
    /// 1 is down, 0 is up, 2 is a repeat.
    Key {
        code: u16,
        value: i32,
        at: SystemTime,
    },
    Connected(UnixStream),
    Answered(Answer),
}

fn main() {
    if let Err(error) = run() {
        // Only errors of the kernel and the file system get here; none carries typed text.
        eprintln!("navpaky-keys: {error}");
        std::process::exit(1);
    }
}

fn run() -> io::Result<()> {
    let uid = argument("--uid")?
        .parse::<u32>()
        .map_err(io::Error::other)?;
    let kept = File::options()
        .write(true)
        .create(true)
        .truncate(true)
        .mode(0o600)
        .open(argument("--kept")?)?;

    let keyboards = devices::keyboards();
    println!("keyboards: {}", keyboards.len());
    // Made after the search, so the Helper cannot find its own keyboard.
    let output = devices::virtual_keyboard(&keyboards)?;
    thread::sleep(DESKTOP_OPENS_KEYBOARD);

    let (sender, events) = mpsc::channel();
    socket::listen(&argument("--socket")?, uid, sender.clone())?;
    for keyboard in keyboards {
        devices::hold(keyboard, sender.clone())?;
    }
    systemd::notify("READY=1");
    Helper {
        output,
        session: None,
        corrector: Corrector::new(wrong_words()),
        started: Instant::now(),
        asked: Vec::new(),
        delays: Delays::default(),
        kept_file: kept,
        kept: usize::MAX,
    }
    .serve(&events)
}

fn argument(name: &str) -> io::Result<String> {
    std::env::args()
        .skip_while(|argument| argument != name)
        .nth(1)
        .ok_or_else(|| io::Error::other(format!("{name} is missing")))
}

/// The only owner of the Word and of the virtual keyboard.
struct Helper {
    output: VirtualDevice,
    session: Option<UnixStream>,
    corrector: Corrector,
    started: Instant,
    /// Requests without an answer, for the durations in the log.
    asked: Vec<(Request, Instant)>,
    delays: Delays,
    /// Holds the number of Keystrokes in memory, for the checks. Only root and the Helper read it.
    kept_file: File,
    kept: usize,
}

impl Helper {
    fn serve(mut self, events: &Receiver<Event>) -> io::Result<()> {
        let mut ping = Instant::now();
        loop {
            if ping <= Instant::now() {
                systemd::notify("WATCHDOG=1");
                ping = Instant::now() + WATCHDOG_PING;
            }
            let wake = self
                .corrector
                .deadline()
                .map_or(ping, |deadline| ping.min(self.started + deadline));
            match events.recv_timeout(wake.saturating_duration_since(Instant::now())) {
                Ok(Event::Key { code, value, at }) => self.key(code, value, at)?,
                Ok(Event::Connected(stream)) => self.connect(stream)?,
                Ok(Event::Answered(answer)) => self.answer(answer)?,
                Err(RecvTimeoutError::Timeout) => {
                    let actions = self.corrector.expire(self.now());
                    self.perform(actions)?;
                }
                Err(RecvTimeoutError::Disconnected) => {
                    return Err(io::Error::other("every keyboard is gone"));
                }
            }
            self.count_kept()?;
        }
    }

    fn now(&self) -> Duration {
        self.started.elapsed()
    }

    fn key(&mut self, code: u16, value: i32, at: SystemTime) -> io::Result<()> {
        if value == 2 {
            self.corrector.repeated();
            return Ok(());
        }
        let down = value == 1;
        let actions = self.corrector.key(code, down, self.now());
        let passed = down && actions.first() == Some(&Action::Key { code, down });
        self.perform(actions)?;
        if passed
            && let Ok(delay) = at.elapsed()
            && let Some(summary) = self.delays.add(delay)
        {
            println!(
                "delay of {} keys: median {} us, 99% within {} us",
                Delays::KEYS,
                summary.median.as_micros(),
                summary.most.as_micros()
            );
        }
        Ok(())
    }

    /// One connection at a time. Shutting the old one down ends its thread.
    fn connect(&mut self, stream: UnixStream) -> io::Result<()> {
        stream.set_write_timeout(Some(WRITE_LIMIT))?;
        if let Some(old) = self.session.replace(stream) {
            let _ = old.shutdown(Shutdown::Both);
        }
        Ok(())
    }

    fn answer(&mut self, answer: Answer) -> io::Result<()> {
        let result = match answer {
            Answer::Focus { number, control } => Some((number, control.is_some())),
            Answer::Switch { number, switched } => Some((number, switched)),
            Answer::Moved { .. } => None,
        };
        if let Some((number, yes)) = result
            && let Some(index) = self.asked.iter().position(|(r, _)| r.number == number)
        {
            let (request, at) = self.asked.remove(index);
            let kind = match request.kind {
                RequestKind::Focus => "focus",
                RequestKind::Switch => "switch",
            };
            let yes = if yes { "yes" } else { "no" };
            println!("{kind}: {yes} after {} ms", at.elapsed().as_millis());
        }
        let actions = self.corrector.answered(answer, self.now());
        self.perform(actions)
    }

    fn perform(&mut self, actions: Vec<Action>) -> io::Result<()> {
        let replay = actions.len() > 2;
        let mut actions = VecDeque::from(actions);
        while let Some(action) = actions.pop_front() {
            match action {
                Action::Key { code, down } => {
                    let event = InputEvent::new(EventType::KEY.0, code, i32::from(down));
                    self.output.emit(&[event])?;
                    if replay && !down {
                        thread::sleep(PAUSE_AFTER_REPLAYED_KEY);
                    }
                }
                Action::Ask(request) => {
                    if !self.ask(request) {
                        self.session = None;
                        let answer = refusal(request);
                        actions.extend(self.corrector.answered(answer, self.now()));
                    }
                }
            }
        }
        Ok(())
    }

    /// Whether the Session Part got the request.
    fn ask(&mut self, request: Request) -> bool {
        let Some(session) = &mut self.session else {
            return false;
        };
        self.asked.retain(|(_, at)| at.elapsed() < SWITCH_LIMIT);
        self.asked.push((request, Instant::now()));
        session.write_all(&request.to_bytes()).is_ok()
    }

    fn count_kept(&mut self) -> io::Result<()> {
        let kept = self.corrector.kept();
        if kept != self.kept {
            self.kept = kept;
            self.kept_file
                .write_all_at(format!("{kept:<5}\n").as_bytes(), 0)?;
        }
        Ok(())
    }
}

fn refusal(request: Request) -> Answer {
    let number = request.number;
    match request.kind {
        RequestKind::Focus => Answer::Focus {
            number,
            control: None,
        },
        RequestKind::Switch => Answer::Switch {
            number,
            switched: false,
        },
    }
}

/// Two invented Words, as the keys they are typed with. The first letter of the short one is a
/// capital.
fn wrong_words() -> Vec<Vec<Keystroke>> {
    const SHORT: [u16; 6] = [34, 37, 52, 47, 51, 33];
    const LONG: [u16; 20] = [
        51, 18, 35, 47, 36, 37, 31, 49, 33, 26, 33, 21, 20, 19, 36, 34, 37, 52, 32, 33,
    ];
    let strokes = |codes: &[u16]| -> Vec<Keystroke> {
        codes
            .iter()
            .map(|&code| Keystroke { code, shift: false })
            .collect()
    };
    let mut short = strokes(&SHORT);
    short[0].shift = true;
    vec![short, strokes(&LONG)]
}
