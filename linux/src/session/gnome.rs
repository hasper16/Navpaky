//! GNOME: the Shell extension in `linux/extension` knows the focus and the Layouts. The
//! accessibility bus has to agree about the focus.

use std::sync::mpsc::Sender;
use std::thread;

use futures_util::StreamExt;
use navpaky_linux::messages::Control;
use zbus::{Connection, MatchRule, MessageStream, Proxy, block_on, message};

use crate::accessibility::{Accessibility, Element};
use crate::{Event, Result};

const SERVICE: &str = "org.gnome.Shell";
const PATH: &str = "/io/github/hasper16/Navpaky";
const INTERFACE: &str = "io.github.hasper16.Navpaky";

pub struct Gnome {
    extension: Proxy<'static>,
    accessibility: Accessibility,
}

impl Gnome {
    pub async fn connect(bus: &Connection, sender: Sender<Event>) -> Result<Self> {
        let extension = Proxy::new(bus, SERVICE, PATH, INTERFACE).await?;
        let accessibility = Accessibility::connect(bus).await?;
        accessibility.report_focus(sender).await?;
        Ok(Self {
            extension,
            accessibility,
        })
    }

    /// Another control has the focus: its app may have to be woken before the next Word.
    pub async fn moved(&self) -> Result<()> {
        if let (_, Some(process)) = self.ask_shell().await? {
            self.accessibility.wake(process).await?;
        }
        Ok(())
    }

    pub fn focused(&mut self, element: Element, has_focus: bool) {
        self.accessibility.focused(element, has_focus);
    }

    /// Firefox reports a Password Field to the Shell as an ordinary one when it has the focus as
    /// the page opens, so the Shell alone is not believed.
    pub async fn focus(&self) -> Result<Option<Control>> {
        let (Some(control), process) = self.ask_shell().await? else {
            return Ok(None);
        };
        let process = process.ok_or("GNOME Shell names no active window")?;
        let focused = self.accessibility.focus(process).await?;
        Ok(focused.map(|_| control))
    }

    pub async fn switch(&self, from: u32, to: u32) -> Result<bool> {
        Ok(self.extension.call("Switch", &(from, to)).await?)
    }

    /// The focused control if the Shell calls it ordinary, and the process that has the keyboard.
    async fn ask_shell(&self) -> Result<(Option<Control>, Option<u32>)> {
        let (number, process): (u32, i32) = self.extension.call("Focus", &()).await?;
        let process = u32::try_from(process).ok().filter(|id| *id != 0);
        Ok((Control::new(number), process))
    }
}

/// Passes on every focus change that the extension reports.
pub fn report_moves(bus: &Connection, sender: Sender<Event>) -> Result<()> {
    let rule = MatchRule::builder()
        .msg_type(message::Type::Signal)
        .sender(SERVICE)
        .path(PATH)
        .interface(INTERFACE)
        .member("Moved")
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
