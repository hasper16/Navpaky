//! Measurement only, for the owner's decision about Firefox on GNOME: two ways to keep nothing in
//! its Password Fields, which it reports as ordinary ones. Not part of the route.
//!
//! It writes what it found and how long it took, never a name, a title or text.

use std::fs;
use std::time::Instant;

use zbus::{Connection, Proxy};

use crate::Result;
use crate::accessibility::{Accessibility, Focus};

pub enum SecondSource {
    /// The accessibility bus must not say "password text".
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

    /// Whether a Word may be kept in the control that GNOME Shell calls ordinary.
    pub async fn allows(&self) -> bool {
        let start = Instant::now();
        let (found, allowed) = match self {
            Self::Bus(bus) => match bus.focus().await {
                Ok(Focus::Password) => ("password", false),
                Ok(Focus::Ordinary(_)) => ("ordinary", true),
                Ok(Focus::Nowhere) => ("nowhere", true),
                Err(_) => ("error", true),
            },
            Self::LeaveOut(window) => match is_firefox(window).await {
                Ok(true) => ("firefox", false),
                Ok(false) => ("other", true),
                Err(_) => ("error", false),
            },
        };
        println!("measure: {found} after {} ms", start.elapsed().as_millis());
        allowed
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
