//! The session part: switches the Layout when the helper asks, without any privileges.

#[cfg(target_os = "linux")]
fn main() {
    if let Err(error) = linux::run() {
        eprintln!("navpaky-session: {error}");
        std::process::exit(1);
    }
}

#[cfg(not(target_os = "linux"))]
fn main() {}

#[cfg(target_os = "linux")]
mod linux {
    use std::collections::HashMap;
    use std::error::Error;
    use std::io::{Read, Write};
    use std::os::unix::net::UnixStream;
    use std::sync::Arc;
    use std::sync::atomic::{AtomicBool, Ordering};
    use std::thread;
    use std::time::Duration;

    use futures_lite::StreamExt;
    use zbus::{Connection, MatchRule, MessageStream, OwnedVariant, Variant, block_on, message};

    type Result<T> = std::result::Result<T, Box<dyn Error>>;

    const SOCKET: &str = "/run/navpaky/session.sock";
    const AT_SPI_ROLE_PASSWORD_TEXT: u32 = 40;

    enum Desktop {
        /// The Shell extension knows the Layout and the Password Field.
        Gnome,
        /// KWin knows the Layout only; the accessibility bus tells about the Password Field.
        Kde { password_field: Arc<AtomicBool> },
    }

    pub fn run() -> Result<()> {
        let desktop = match argument("--desktop")?.as_str() {
            "gnome" => Desktop::Gnome,
            "kde" | "plasma" => Desktop::Kde {
                password_field: watch_password_fields(),
            },
            _ => return Err("--desktop is gnome or plasma".into()),
        };
        let from: u32 = argument("--from")?.parse()?;
        let to: u32 = argument("--to")?.parse()?;
        let bus = block_on(Connection::session())?;
        loop {
            // The helper may start later, or start again.
            if let Ok(helper) = UnixStream::connect(SOCKET) {
                let _ = answer(helper, || {
                    block_on(switch(&bus, &desktop, from, to)).unwrap_or(false)
                });
            }
            thread::sleep(Duration::from_millis(200));
        }
    }

    fn argument(name: &str) -> Result<String> {
        let mut arguments = std::env::args().skip_while(|a| a != name);
        Ok(arguments.nth(1).ok_or(format!("{name} is missing"))?)
    }

    fn answer(mut helper: UnixStream, switch: impl Fn() -> bool) -> std::io::Result<()> {
        let mut request = [0];
        loop {
            helper.read_exact(&mut request)?;
            helper.write_all(&[request[0], u8::from(switch())])?;
        }
    }

    /// Switches only when `from` is active and the focus is not in a Password Field.
    async fn switch(bus: &Connection, desktop: &Desktop, from: u32, to: u32) -> Result<bool> {
        match desktop {
            Desktop::Gnome => {
                let reply = bus
                    .call_method(
                        Some("org.gnome.Shell"),
                        "/io/github/hasper16/Navpaky",
                        Some("io.github.hasper16.Navpaky"),
                        "Switch",
                        &(from, to),
                    )
                    .await?;
                Ok(reply.body().deserialize()?)
            }
            Desktop::Kde { password_field } => {
                if password_field.load(Ordering::Acquire) || kde_layout(bus).await? != from {
                    return Ok(false);
                }
                let reply = kde(bus, "setLayout", &(to,)).await?;
                Ok(reply.body().deserialize::<bool>()? && kde_layout(bus).await? == to)
            }
        }
    }

    async fn kde_layout(bus: &Connection) -> Result<u32> {
        Ok(kde(bus, "getLayout", &()).await?.body().deserialize()?)
    }

    async fn kde<B>(bus: &Connection, method: &str, body: &B) -> zbus::Result<zbus::Message>
    where
        B: serde::ser::Serialize + zbus::zvariant::DynamicType,
    {
        bus.call_method(
            Some("org.kde.keyboard"),
            "/Layouts",
            Some("org.kde.KeyboardLayouts"),
            method,
            body,
        )
        .await
    }

    /// True while the focus is in a Password Field, and until the first focus change is seen.
    fn watch_password_fields() -> Arc<AtomicBool> {
        let password_field = Arc::new(AtomicBool::new(true));
        let writer = Arc::clone(&password_field);
        thread::spawn(move || {
            if let Err(error) = block_on(follow_focus(&writer)) {
                eprintln!("navpaky-session: no Password Field detection: {error}");
            }
            writer.store(true, Ordering::Release);
        });
        password_field
    }

    async fn follow_focus(password_field: &AtomicBool) -> Result<()> {
        let session = Connection::session().await?;
        let (service, path) = ("org.a11y.Bus", "/org/a11y/bus");
        // Qt describes its widgets only when an assistive program says it is there.
        session
            .call_method(
                Some(service),
                path,
                Some("org.freedesktop.DBus.Properties"),
                "Set",
                &("org.a11y.Status", "IsEnabled", Variant::from(true)),
            )
            .await?;
        let address: String = session
            .call_method(Some(service), path, Some(service), "GetAddress", &())
            .await?
            .body()
            .deserialize()?;
        let bus = zbus::connection::Builder::address(address.as_str())
            .build()
            .await?;
        bus.call_method(
            Some("org.a11y.atspi.Registry"),
            "/org/a11y/atspi/registry",
            Some("org.a11y.atspi.Registry"),
            "RegisterEvent",
            &("object:state-changed:focused", Vec::<String>::new(), ""),
        )
        .await?;
        let rule = MatchRule::builder()
            .msg_type(message::Type::Signal)
            .interface("org.a11y.atspi.Event.Object")
            .member("StateChanged")
            .build()?;
        let mut changes = MessageStream::for_match_rule(rule, &bus, None).await?;
        while let Some(change) = changes.next().await {
            let change = change?;
            if gained_focus(&change) {
                let role = role_of_sender(&bus, &change).await;
                println!("focus: role {role:?}");
                let password = role.is_none_or(|role| role == AT_SPI_ROLE_PASSWORD_TEXT);
                password_field.store(password, Ordering::Release);
            }
        }
        Ok(())
    }

    fn gained_focus(change: &zbus::Message) -> bool {
        type Body = (
            String,
            i32,
            i32,
            OwnedVariant,
            HashMap<String, OwnedVariant>,
        );
        change
            .body()
            .deserialize::<Body>()
            .is_ok_and(|(state, on, ..)| state == "focused" && on == 1)
    }

    async fn role_of_sender(bus: &Connection, change: &zbus::Message) -> Option<u32> {
        let header = change.header();
        let reply = bus
            .call_method(
                Some(header.sender()?.to_owned()),
                header.path()?.to_owned(),
                Some("org.a11y.atspi.Accessible"),
                "GetRole",
                &(),
            )
            .await
            .ok()?;
        reply.body().deserialize().ok()
    }
}
