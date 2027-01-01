//! GNOME: the Shell extension in `linux/extension` knows the focus and the Layouts.

use std::sync::mpsc::Sender;
use std::thread;

use futures_util::StreamExt;
use navpaky_linux::messages::Control;
use zbus::{Connection, MatchRule, MessageStream, Proxy, block_on, message};

use crate::{Event, Result};

const SERVICE: &str = "org.gnome.Shell";
const PATH: &str = "/io/github/hasper16/Navpaky";
const INTERFACE: &str = "io.github.hasper16.Navpaky";

pub struct Gnome {
    extension: Proxy<'static>,
}

impl Gnome {
    pub async fn connect(bus: &Connection) -> Result<Self> {
        let extension = Proxy::new(bus, SERVICE, PATH, INTERFACE).await?;
        Ok(Self { extension })
    }

    pub async fn focus(&self) -> Result<Option<Control>> {
        let number = self.extension.call("Focus", &()).await?;
        Ok(Control::new(number))
    }

    pub async fn switch(&self, from: u32, to: u32) -> Result<bool> {
        Ok(self.extension.call("Switch", &(from, to)).await?)
    }
}

/// Passes on every focus change that the extension reports.
pub fn report_moves(bus: &Connection, sender: Sender<Event>) -> Result<()> {
    let rule = MatchRule::builder()
        .msg_type(message::Type::Signal)
        .sender(SERVICE)?
        .path(PATH)?
        .interface(INTERFACE)?
        .member("Moved")?
        .build()?;
    let mut moves = block_on(MessageStream::for_match_rule(rule, bus, None))?;
    thread::spawn(move || {
        while let Some(Ok(signal)) = block_on(moves.next()) {
            let Ok(number) = signal.body().deserialize::<u32>() else {
                break;
            };
            if sender.send(Event::Moved(Control::new(number))).is_err() {
                return;
            }
        }
        // Without these reports a Word could go on into a Password Field.
        let _ = sender.send(Event::Gone);
    });
    Ok(())
}
