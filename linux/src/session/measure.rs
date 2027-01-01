//! Measurement only, for the owner's decision about GNOME, where Firefox reports its Password
//! Fields as ordinary ones: the accessibility bus as a second source. Not part of the route.
//!
//! It writes what it found and how long it took, never a name, a title or text.

use std::fs;
use std::sync::mpsc::Sender;
use std::time::Instant;

use navpaky_linux::messages::Control;
use zbus::{Connection, Proxy};

use crate::accessibility::{Accessibility, Element, Focus};
use crate::{Event, Result};

/// The accessibility bus must name the focused control too, and it is not a Password Field.
pub struct SecondSource {
    bus: Accessibility,
    window: Proxy<'static>,
    programs: Programs,
}

/// Where the second source is asked. Elsewhere GNOME Shell alone decides.
enum Programs {
    Every,
    FirefoxBased,
}

impl SecondSource {
    pub async fn connect(name: &str, bus: &Connection, sender: Sender<Event>) -> Result<Self> {
        let programs = match name {
            "every-program" => Programs::Every,
            "firefox-based" => Programs::FirefoxBased,
            _ => return Err("--measure is every-program or firefox-based".into()),
        };
        let window = Proxy::new(
            bus,
            "org.gnome.Shell",
            "/io/github/hasper16/Navpaky/Measure",
            "io.github.hasper16.Navpaky.Measure",
        );
        let accessibility = Accessibility::connect(bus).await?;
        accessibility.report_focus(sender).await?;
        Ok(Self {
            bus: accessibility,
            window: window.await?,
            programs,
        })
    }

    pub fn focused(&mut self, element: Element, has_focus: bool) {
        self.bus.focused(element, has_focus);
    }

    /// Another control has the focus: its app may have to be woken before the next Word.
    pub async fn moved(&self) {
        let process = self.process().await;
        if self.covers(process) {
            self.wake(process).await;
        }
    }

    /// The control if both sources call it ordinary. No clear answer counts as "no".
    pub async fn confirm(&self, control: Option<Control>) -> Option<Control> {
        let start = Instant::now();
        let (found, allowed) = self.look().await;
        let shell = if control.is_some() { "ordinary" } else { "no" };
        let time = start.elapsed().as_millis();
        println!("measure: shell {shell}, second {found} after {time} ms");
        control.filter(|_| allowed)
    }

    async fn look(&self) -> (&'static str, bool) {
        let process = self.process().await;
        if !self.covers(process) {
            return ("unasked", true);
        }
        match self.bus.focus(process).await {
            Ok(Focus::Password) => ("password", false),
            Ok(Focus::Ordinary(_)) => ("ordinary", true),
            Ok(Focus::Nowhere) => {
                self.wake(process).await;
                ("nowhere", false)
            }
            Err(error) => {
                eprintln!("focus: {error}");
                ("error", false)
            }
        }
    }

    async fn wake(&self, process: Option<u32>) {
        if let Some(process) = process
            && let Err(error) = self.bus.wake(process).await
        {
            eprintln!("window: {error}");
        }
    }

    /// The process of the window that has the keyboard.
    async fn process(&self) -> Option<u32> {
        let process: i32 = self.window.call("FocusedWindow", &()).await.ok()?;
        u32::try_from(process).ok().filter(|id| *id != 0)
    }

    fn covers(&self, process: Option<u32>) -> bool {
        match self.programs {
            Programs::Every => true,
            Programs::FirefoxBased => process.is_none_or(is_firefox_based),
        }
    }
}

/// By the engine, which every browser and mail program made from Firefox loads under its own name.
/// A process that cannot be read counts as one of them.
fn is_firefox_based(process: u32) -> bool {
    const ENGINE: &[u8] = b"libxul";
    let Ok(maps) = fs::read(format!("/proc/{process}/maps")) else {
        return true;
    };
    maps.is_empty() || maps.windows(ENGINE.len()).any(|part| part == ENGINE)
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn a_process_without_the_engine_is_not_firefox_based() {
        assert!(!is_firefox_based(std::process::id()));
    }

    #[test]
    fn a_process_that_cannot_be_read_counts_as_firefox_based() {
        assert!(is_firefox_based(u32::MAX));
    }
}
