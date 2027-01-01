//! Measurement only, for the owner's decision about Firefox on GNOME: two ways to keep nothing in
//! its Password Fields, which it reports as ordinary ones. Not part of the route.
//!
//! It writes what it found and how long it took, never a name, a title or text.

use std::fs;
use std::time::Instant;

use navpaky_linux::messages::Control;
use zbus::{Connection, Proxy};

use crate::Result;
use crate::accessibility::{Accessibility, Focus};

pub enum SecondSource {
    /// The accessibility bus must name the focused control, and it is not a Password Field.
    Bus(Accessibility),
    /// The focused window must not belong to Firefox.
    LeaveOut(Proxy<'static>),
}

impl SecondSource {
    pub async fn connect(name: &str, bus: &Connection) -> Result<Self> {
        match name {
            "bus" => Ok(Self::Bus(Accessibility::connect(bus).await?)),
            "leave-out" => {
                let window = Proxy::new(
                    bus,
                    "org.gnome.Shell",
                    "/io/github/hasper16/Navpaky/Measure",
                    "io.github.hasper16.Navpaky.Measure",
                );
                Ok(Self::LeaveOut(window.await?))
            }
            _ => Err("--measure is bus or leave-out".into()),
        }
    }

    /// The control if both sources call it ordinary. No clear answer counts as "no".
    pub async fn confirm(&self, control: Option<Control>) -> Option<Control> {
        let start = Instant::now();
        let (found, allowed) = match self {
            Self::Bus(bus) => match bus.focus(None).await {
                Ok(Focus::Password) => ("password", false),
                Ok(Focus::Ordinary(_)) => ("ordinary", true),
                Ok(Focus::Nowhere) => ("nowhere", false),
                Err(_) => ("error", false),
            },
            Self::LeaveOut(window) => match is_firefox(window).await {
                Ok(true) => ("firefox", false),
                Ok(false) => ("other", true),
                Err(_) => ("error", false),
            },
        };
        let shell = if control.is_some() { "ordinary" } else { "no" };
        let time = start.elapsed().as_millis();
        println!("measure: shell {shell}, second {found} after {time} ms");
        control.filter(|_| allowed)
    }
}

/// Asks by two independent signs and writes when they disagree.
async fn is_firefox(window: &Proxy<'_>) -> Result<bool> {
    let (app, process): (String, i32) = window.call("FocusedWindow", &()).await?;
    let by_app = app.to_lowercase().contains("firefox");
    let program = fs::read_link(format!("/proc/{process}/exe"))?;
    let by_program = program
        .file_name()
        .is_some_and(|name| name.to_string_lossy().starts_with("firefox"));
    if by_app != by_program {
        println!("measure: signs disagree, app {by_app}, program {by_program}");
    }
    Ok(by_app || by_program)
}
