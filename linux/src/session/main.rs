//! The session part: tells which control has the focus and switches the Layout, without any
//! privileges. It never sees a key.
//!
//! It serves one connection and ends with it; systemd starts it again.

mod accessibility;
mod gnome;
mod kde;

use std::error::Error;
use std::io::{Read, Write};
use std::os::unix::net::UnixStream;
use std::sync::mpsc::{self, Sender};
use std::thread;

use accessibility::Element;
use gnome::Gnome;
use kde::Kde;
use navpaky_linux::messages::{Answer, Control, Request, RequestKind};
use zbus::{Connection, DBusError, block_on};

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
}

impl Desktop {
    /// No control when it is a Password Field or the desktop gives no clear answer.
    async fn focus(&mut self) -> Result<Option<Control>> {
        match self {
            Self::Gnome(gnome) => gnome.focus().await,
            Self::Kde(kde) => kde.focus().await,
        }
    }

    /// Takes a report of the accessibility bus. Returns the control that got the focus, except on
    /// GNOME, where the Shell reports each focus change.
    fn focused(&mut self, element: Element, has_focus: bool) -> Option<Control> {
        match self {
            Self::Gnome(gnome) => {
                gnome.focused(element, has_focus);
                None
            }
            Self::Kde(kde) => kde.focused(element, has_focus),
        }
    }

    /// Whether `from` was active and the desktop confirmed `to`.
    async fn switch(&self, from: u32, to: u32) -> Result<bool> {
        match self {
            Self::Gnome(gnome) => gnome.switch(from, to).await,
            Self::Kde(kde) => kde.switch(from, to).await,
        }
    }
}

fn main() {
    if let Err(error) = run() {
        // Errors of the socket and of the desktop's own services, never of an app.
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
            Desktop::Gnome(block_on(Gnome::connect(&bus, sender.clone()))?)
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
                        .inspect_err(|error| eprintln!("focus: {}", for_log(error.as_ref())))
                        .unwrap_or_default(),
                },
                RequestKind::Switch => Answer::Switch {
                    number,
                    switched: block_on(desktop.switch(from, to)).unwrap_or_default(),
                },
            },
            Event::Moved(control) => {
                helper.write_all(&Answer::Moved { control }.to_bytes())?;
                if let Desktop::Gnome(gnome) = &desktop
                    && let Err(error) = block_on(gnome.moved())
                {
                    eprintln!("window: {}", for_log(error.as_ref()));
                }
                continue;
            }
            Event::Activated(process) => {
                if let Desktop::Kde(kde) = &mut desktop
                    && let Err(error) = block_on(kde.activated(process))
                {
                    eprintln!("window: {}", for_log(error.as_ref()));
                }
                continue;
            }
            Event::Focused(element, has_focus) => {
                let control = desktop.focused(element, has_focus);
                if control.is_none() {
                    continue;
                }
                Answer::Moved { control }
            }
            Event::Gone => break,
        };
        helper.write_all(&answer.to_bytes())?;
    }
    Err("the helper or the desktop is gone".into())
}

/// The text of a D-Bus error comes from the app that was asked and may hold anything, so the log
/// gets only its name.
fn for_log(error: &(dyn Error + 'static)) -> String {
    match error.downcast_ref::<zbus::Error>() {
        Some(zbus::Error::MethodError(name, ..)) => name.as_str().to_owned(),
        Some(zbus::Error::FDO(error)) => error.name().as_str().to_owned(),
        _ => error.to_string(),
    }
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

#[cfg(test)]
mod tests {
    use zbus::Message;

    use super::*;

    #[test]
    fn the_log_names_an_error_of_an_app_without_its_text() {
        for name in ["org.freedesktop.DBus.Error.Failed", "org.example.Refused"] {
            let call = Message::method_call("/", "GetState").build(&()).unwrap();
            let reply = Message::error(&call.header(), name).build(&"plumba");
            let error = zbus::Error::from(reply.unwrap());
            assert!(error.to_string().contains("plumba"));
            assert_eq!(for_log(&error), name);
        }
    }
}
