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
    use std::error::Error;
    use std::io::{Read, Write};
    use std::os::unix::net::UnixStream;
    use std::thread;
    use std::time::{Duration, Instant};

    use zbus::{Connection, DynamicType, OwnedObjectPath, Variant, block_on};

    type Result<T> = std::result::Result<T, Box<dyn Error>>;

    const SOCKET: &str = "/run/navpaky/session.sock";
    const AT_SPI_ROLE_PASSWORD_TEXT: u32 = 40;
    const AT_SPI_STATE_ACTIVE: u32 = 1;
    const AT_SPI_STATE_FOCUSED: u32 = 12;
    /// Less than the helper waits, so no switch comes after it gave up.
    const FOCUS_LIMIT: Duration = Duration::from_millis(300);

    /// An element on the accessibility bus: its app and its path.
    type Element = (String, OwnedObjectPath);

    enum Desktop {
        /// The Shell extension knows the Layout and the Password Field.
        Gnome,
        /// KWin knows the Layout only; the accessibility bus tells about the Password Field.
        Kde { accessibility: Connection },
    }

    pub fn run() -> Result<()> {
        let bus = block_on(Connection::session())?;
        let desktop = match argument("--desktop")?.as_str() {
            "gnome" => Desktop::Gnome,
            "kde" | "plasma" => Desktop::Kde {
                accessibility: block_on(accessibility_bus(&bus))?,
            },
            _ => return Err("--desktop is gnome or plasma".into()),
        };
        let from: u32 = argument("--from")?.parse()?;
        let to: u32 = argument("--to")?.parse()?;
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
            Desktop::Kde { accessibility } => {
                let limit = Instant::now() + FOCUS_LIMIT;
                let Ok((windows, roles)) = focused_roles(accessibility, limit).await else {
                    println!("focus: an app did not answer");
                    return Ok(false);
                };
                println!("focus: {windows} active windows, roles {roles:?}");
                // Anything but one clear answer may hide a Password Field.
                if windows != 1
                    || roles.len() != 1
                    || roles[0] == AT_SPI_ROLE_PASSWORD_TEXT
                    || kde_layout(bus).await? != from
                    || Instant::now() > limit
                {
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
        B: serde::ser::Serialize + DynamicType,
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

    async fn accessibility_bus(session: &Connection) -> Result<Connection> {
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
        Ok(zbus::connection::Builder::address(address.as_str())
            .method_timeout(Duration::from_millis(100))
            .build()
            .await?)
    }

    /// The number of active windows and the roles of all elements in them that claim the focus.
    ///
    /// Following focus events is not enough: GTK sends none for the first field of a new window.
    async fn focused_roles(
        accessibility: &Connection,
        limit: Instant,
    ) -> Result<(usize, Vec<u32>)> {
        let registry = (
            "org.a11y.atspi.Registry".to_owned(),
            OwnedObjectPath::try_from("/org/a11y/atspi/accessible/root")?,
        );
        let mut elements = Vec::new();
        for app in children(accessibility, &registry).await? {
            for window in children(accessibility, &app).await? {
                if has_state(accessibility, &window, AT_SPI_STATE_ACTIVE).await? {
                    elements.push(window);
                }
            }
        }
        let windows = elements.len();
        let mut roles = Vec::new();
        while let Some(element) = elements.pop() {
            if Instant::now() > limit {
                return Err("too many elements".into());
            }
            if has_state(accessibility, &element, AT_SPI_STATE_FOCUSED).await? {
                let role = accessible(accessibility, &element, "GetRole").await?;
                roles.push(role.body().deserialize()?);
            }
            elements.extend(children(accessibility, &element).await?);
        }
        Ok((windows, roles))
    }

    async fn children(accessibility: &Connection, element: &Element) -> Result<Vec<Element>> {
        let reply = accessible(accessibility, element, "GetChildren").await?;
        Ok(reply.body().deserialize()?)
    }

    async fn has_state(accessibility: &Connection, element: &Element, state: u32) -> Result<bool> {
        let reply = accessible(accessibility, element, "GetState").await?;
        let states: Vec<u32> = reply.body().deserialize()?;
        Ok(states.first().is_some_and(|bits| bits & (1 << state) != 0))
    }

    async fn accessible(
        accessibility: &Connection,
        (app, path): &Element,
        method: &str,
    ) -> zbus::Result<zbus::Message> {
        accessibility
            .call_method(
                Some(app.as_str()),
                path,
                Some("org.a11y.atspi.Accessible"),
                method,
                &(),
            )
            .await
    }
}
