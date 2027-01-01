//! The session part: tells which control has the focus and switches the Layout, without any
//! privileges. It never sees a key.
//!
//! It serves one connection and ends with it; systemd starts it again.

mod accessibility;
mod gnome;
mod kde;
mod measure;

use std::error::Error;
use std::io::{Read, Write};
use std::os::unix::net::UnixStream;
use std::sync::mpsc::{self, Sender};
use std::thread;

use accessibility::Element;
use gnome::Gnome;
use kde::Kde;
use measure::SecondSource;
use navpaky_linux::messages::{Answer, Control, Request, RequestKind};
use zbus::{Connection, block_on};

type Result<T> = std::result::Result<T, Box<dyn Error>>;

/// What the main thread has to react to.
enum Event {
    Asked(Request),
    Moved(Option<Control>),
    /// A window of this process got the keyboard.
    Activated(u32),
    /// An element on the accessibility bus got the focus, or lost it.
    Focused(Element, bool),
    /// The helper or the desktop is gone.
    Gone,
}

enum Desktop {
    Gnome(Gnome),
    Kde(Kde),
    Measured(Gnome, SecondSource),
}

impl Desktop {
    /// No control when it is a Password Field or the desktop gives no clear answer.
    async fn focus(&mut self) -> Result<Option<Control>> {
        match self {
            Self::Gnome(gnome) => gnome.focus().await,
            Self::Kde(kde) => kde.focus().await,
            Self::Measured(gnome, source) => Ok(source.confirm(gnome.focus().await?).await),
        }
    }

    /// Whether `from` was active and the desktop confirmed `to`.
    async fn switch(&self, from: u32, to: u32) -> Result<bool> {
        match self {
            Self::Gnome(gnome) | Self::Measured(gnome, _) => gnome.switch(from, to).await,
            Self::Kde(kde) => kde.switch(from, to).await,
        }
    }
}

fn main() {
    if let Err(error) = run() {
        // Errors of D-Bus and the socket; no call carries typed text.
        eprintln!("navpaky-session: {error}");
        std::process::exit(1);
    }
}

fn run() -> Result<()> {
    let from = argument("--from")?.parse()?;
    let to = argument("--to")?.parse()?;
    let bus = block_on(Connection::session())?;
    let (sender, events) = mpsc::channel();
    let mut desktop = match argument("--desktop")?.as_str() {
        "gnome" => {
            gnome::report_moves(&bus, sender.clone())?;
            let gnome = block_on(Gnome::connect(&bus))?;
            match argument("--measure") {
                Ok(name) => {
                    let source = SecondSource::connect(&name, &bus, sender.clone());
                    Desktop::Measured(gnome, block_on(source)?)
                }
                Err(_) => Desktop::Gnome(gnome),
            }
        }
        "plasma" => {
            kde::report_windows(&bus, sender.clone())?;
            Desktop::Kde(block_on(Kde::connect(&bus, sender.clone()))?)
        }
        _ => return Err("--desktop is gnome or plasma".into()),
    };

    let mut helper = UnixStream::connect(argument("--socket")?)?;
    read_requests(helper.try_clone()?, sender);
    for event in events {
        let answer = match event {
            Event::Asked(Request { number, kind }) => match kind {
                RequestKind::Focus => Answer::Focus {
                    number,
                    control: block_on(desktop.focus())
                        .inspect_err(|error| eprintln!("focus: {error}"))
                        .unwrap_or_default(),
                },
                RequestKind::Switch => Answer::Switch {
                    number,
                    switched: block_on(desktop.switch(from, to)).unwrap_or_default(),
                },
            },
            Event::Moved(control) => {
                helper.write_all(&Answer::Moved { control }.to_bytes())?;
                if let Desktop::Measured(_, source) = &desktop {
                    block_on(source.moved());
                }
                continue;
            }
            Event::Activated(process) => {
                if let Desktop::Kde(kde) = &mut desktop
                    && let Err(error) = block_on(kde.activated(process))
                {
                    eprintln!("window: {error}");
                }
                continue;
            }
            Event::Focused(element, has_focus) => {
                match &mut desktop {
                    Desktop::Kde(kde) => kde.focused(element, has_focus),
                    Desktop::Measured(_, source) => source.focused(element, has_focus),
                    Desktop::Gnome(_) => {}
                }
                continue;
            }
            Event::Gone => break,
        };
        helper.write_all(&answer.to_bytes())?;
    }
    Err("the helper or the desktop is gone".into())
}

fn argument(name: &str) -> Result<String> {
    let mut arguments = std::env::args().skip_while(|argument| argument != name);
    Ok(arguments.nth(1).ok_or(format!("{name} is missing"))?)
}

fn read_requests(mut helper: UnixStream, sender: Sender<Event>) {
    thread::spawn(move || {
        let mut bytes = [0; Request::LENGTH];
        while helper.read_exact(&mut bytes).is_ok()
            && let Some(request) = Request::from_bytes(bytes)
        {
            if sender.send(Event::Asked(request)).is_err() {
                return;
            }
        }
        let _ = sender.send(Event::Gone);
    });
}
