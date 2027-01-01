//! KDE: `KWin` knows the Layouts and the active window, the accessibility bus knows the focus.

use std::sync::mpsc::Sender;
use std::{env, fs, thread};

use futures_util::StreamExt;
use navpaky_linux::messages::Control;
use zbus::{Connection, MessageStream, Proxy, block_on, message};

use crate::accessibility::{Accessibility, Element, Focus};
use crate::{Event, Result};

const KWIN: &str = "org.kde.KWin";
/// The name under which `KWin` keeps the script.
const SCRIPT: &str = "navpaky";

pub struct Kde {
    layouts: Proxy<'static>,
    accessibility: Accessibility,
    /// What had the focus at the last request, and the number that stands for it.
    focused: Vec<Element>,
    number: u32,
    /// The process of the active window, as `KWin` reported it last.
    process: Option<u32>,
}

impl Kde {
    pub async fn connect(bus: &Connection, sender: Sender<Event>) -> Result<Self> {
        let layouts = Proxy::new(
            bus,
            "org.kde.keyboard",
            "/Layouts",
            "org.kde.KeyboardLayouts",
        );
        let accessibility = Accessibility::connect(bus).await?;
        accessibility.report_focus(sender).await?;
        Ok(Self {
            layouts: layouts.await?,
            accessibility,
            focused: Vec::new(),
            number: 0,
            process: None,
        })
    }

    pub async fn activated(&mut self, process: u32) -> Result<()> {
        self.process = Some(process);
        self.accessibility.wake(process).await
    }

    pub fn focused(&mut self, element: Element, has_focus: bool) {
        self.accessibility.focused(element, has_focus);
    }

    pub async fn switch(&self, from: u32, to: u32) -> Result<bool> {
        if self.layout().await? != from {
            return Ok(false);
        }
        let accepted: bool = self.layouts.call("setLayout", &(to,)).await?;
        Ok(accepted && self.layout().await? == to)
    }

    pub async fn focus(&mut self) -> Result<Option<Control>> {
        let focused = match self.accessibility.focus(self.process).await? {
            Focus::Password => return Ok(None),
            Focus::Nowhere => {
                // The app may have come to the bus after its window got the keyboard.
                if let Some(process) = self.process {
                    self.accessibility.wake(process).await?;
                }
                return Err("no focused control on the accessibility bus".into());
            }
            Focus::Ordinary(focused) => focused,
        };
        if focused != self.focused {
            self.focused = focused;
            self.number += 1;
        }
        Ok(Control::new(self.number))
    }

    async fn layout(&self) -> Result<u32> {
        Ok(self.layouts.call("getLayout", &()).await?)
    }
}

/// Passes on the process of each window that gets the keyboard. `KWin` tells it only to a script
/// of its own, which any program of the user may load.
pub fn report_windows(bus: &Connection, sender: Sender<Event>) -> Result<()> {
    block_on(async {
        // Its own connection, so that nothing else arrives in the stream.
        let inbox = Connection::session().await?;
        let mut calls = MessageStream::from(&inbox);
        let name = inbox.unique_name().ok_or("the bus gave no name")?;
        let kwin = name_owner(bus).await?;
        load_script(bus, name.as_str()).await?;
        thread::spawn(move || {
            while let Some(Ok(call)) = block_on(calls.next()) {
                let header = call.header();
                let from_kwin = header.sender().is_some_and(|name| name.as_str() == kwin);
                if header.message_type() != message::Type::MethodCall || !from_kwin {
                    continue;
                }
                let process = call.body().deserialize::<&str>().map(str::parse);
                if let Ok(Ok(process)) = process
                    && sender.send(Event::Activated(process)).is_err()
                {
                    return;
                }
                let _ = block_on(inbox.reply(&header, &()));
            }
            let _ = sender.send(Event::Gone);
        });
        Ok(())
    })
}

async fn name_owner(bus: &Connection) -> Result<String> {
    let name = "org.freedesktop.DBus";
    let names = Proxy::new(bus, name, "/org/freedesktop/DBus", name).await?;
    Ok(names.call("GetNameOwner", &(KWIN,)).await?)
}

async fn load_script(bus: &Connection, receiver: &str) -> Result<()> {
    let text = format!(
        "function tell(window) {{
            const process = String(window ? window.pid : 0);
            callDBus('{receiver}', '/', 'io.github.hasper16.Navpaky', 'Activated', process);
        }}
        workspace.windowActivated.connect(tell);
        tell(workspace.activeWindow);"
    );
    let file = format!("{}/navpaky-window.js", env::var("XDG_RUNTIME_DIR")?);
    fs::write(&file, text)?;
    let scripting = Proxy::new(bus, KWIN, "/Scripting", "org.kde.kwin.Scripting").await?;
    // The one of an earlier session part reports to nobody.
    let _: bool = scripting.call("unloadScript", &(SCRIPT,)).await?;
    let number: i32 = scripting.call("loadScript", &(file, SCRIPT)).await?;
    let path = format!("/Scripting/Script{number}");
    let script = Proxy::new(bus, KWIN, path, "org.kde.kwin.Script").await?;
    script.call_method("run", &()).await?;
    Ok(())
}
