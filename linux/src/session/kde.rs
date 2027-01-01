//! KDE: `KWin` knows the Layouts, the accessibility bus knows the focus.

use std::collections::HashMap;
use std::time::{Duration, Instant};

use navpaky_linux::messages::Control;
use zbus::{Connection, OwnedObjectPath, Proxy, connection, fdo};

use crate::Result;

/// The role "password text" of AT-SPI.
const PASSWORD: u32 = 40;
/// States of AT-SPI, as bits of the first number.
const ACTIVE: u32 = 1 << 1;
const FOCUSED: u32 = 1 << 12;
/// One app that hangs must not use up the time.
const CALL_LIMIT: Duration = Duration::from_millis(200);
/// Less than the helper waits.
const SEARCH_LIMIT: Duration = Duration::from_millis(250);

/// An element on the accessibility bus: its app and its path.
type Element = (String, OwnedObjectPath);

/// `GetMatches`: states, attributes, roles and interfaces, each with "all of them"; not inverted.
type Rule<'a> = (
    &'a [i32],
    i32,
    HashMap<&'a str, &'a str>,
    i32,
    &'a [i32],
    i32,
    &'a [&'a str],
    i32,
    bool,
);

pub struct Kde {
    layouts: Proxy<'static>,
    accessibility: Connection,
    /// What had the focus at the last request, and the number that stands for it.
    focused: Vec<Element>,
    number: u32,
}

impl Kde {
    pub async fn connect(bus: &Connection) -> Result<Self> {
        let (service, path) = ("org.a11y.Bus", "/org/a11y/bus");
        // Apps describe their controls only when an assistive program says it is there.
        let status = Proxy::new(bus, service, path, "org.a11y.Status").await?;
        status.set_property("IsEnabled", true).await?;
        let address: String = Proxy::new(bus, service, path, service)
            .await?
            .call("GetAddress", &())
            .await?;
        let layouts = Proxy::new(
            bus,
            "org.kde.keyboard",
            "/Layouts",
            "org.kde.KeyboardLayouts",
        );
        Ok(Self {
            layouts: layouts.await?,
            accessibility: connection::Builder::address(address.as_str())
                .method_timeout(CALL_LIMIT)
                .build()
                .await?,
            focused: Vec::new(),
            number: 0,
        })
    }

    pub async fn switch(&self, from: u32, to: u32) -> Result<bool> {
        if self.layout().await? != from {
            return Ok(false);
        }
        let accepted: bool = self.layouts.call("setLayout", &(to,)).await?;
        Ok(accepted && self.layout().await? == to)
    }

    async fn layout(&self) -> Result<u32> {
        Ok(self.layouts.call("getLayout", &()).await?)
    }

    /// Qt marks several elements as focused, so one Password Field among them is enough.
    pub async fn focus(&mut self) -> Result<Option<Control>> {
        let limit = Instant::now() + SEARCH_LIMIT;
        let mut focused = Vec::new();
        let windows = self.active_windows().await?;
        eprintln!("{} active windows", windows.len());
        for window in windows {
            focused.extend(self.focused_in(window, limit).await?);
        }
        eprintln!("{} focused", focused.len());
        for element in &focused {
            if self.ask::<u32>(element, "GetRole").await? == PASSWORD {
                return Ok(None);
            }
        }
        if focused.is_empty() {
            return Ok(None);
        }
        if focused != self.focused {
            self.focused = focused;
            self.number += 1;
        }
        Ok(Control::new(self.number))
    }

    async fn active_windows(&self) -> Result<Vec<Element>> {
        let registry = (
            "org.a11y.atspi.Registry".to_owned(),
            OwnedObjectPath::try_from("/org/a11y/atspi/accessible/root")?,
        );
        let mut active = Vec::new();
        for app in self.children(&registry).await? {
            // An app that does not answer cannot say that one of its windows is active.
            let windows = self.children(&app).await;
            eprintln!("app with {:?} windows", windows.as_ref().map(Vec::len));
            for window in windows.unwrap_or_default() {
                let states = self.ask::<Vec<u32>>(&window, "GetState").await;
                eprintln!("window state {states:x?}");
                if self.has_state(&window, ACTIVE).await.unwrap_or_default() {
                    active.push(window);
                }
            }
        }
        Ok(active)
    }

    /// The app searches itself if it can, as GTK 3 and the browsers do. Otherwise each element is
    /// asked, which takes too long in a large window.
    async fn focused_in(&self, window: Element, limit: Instant) -> Result<Vec<Element>> {
        match self.search(&window).await {
            Err(zbus::Error::FDO(error)) if has_no_search(&error) => {}
            result => return Ok(result?),
        }
        let mut focused = Vec::new();
        let mut open = vec![window];
        while let Some(element) = open.pop() {
            if Instant::now() > limit {
                return Err("the window has too many elements".into());
            }
            open.extend(self.children(&element).await?);
            if self.has_state(&element, FOCUSED).await? {
                focused.push(element);
            }
        }
        Ok(focused)
    }

    async fn search(&self, (app, path): &Element) -> zbus::Result<Vec<Element>> {
        const ALL: i32 = 1;
        const IN_ORDER: u32 = 1;
        const NO_LIMIT: i32 = 0;
        let states = [FOCUSED.cast_signed(), 0];
        let rule: Rule = (&states, ALL, HashMap::new(), ALL, &[], ALL, &[], ALL, false);
        let reply = self
            .accessibility
            .call_method(
                Some(app.as_str()),
                path,
                Some("org.a11y.atspi.Collection"),
                "GetMatches",
                &(rule, IN_ORDER, NO_LIMIT, true),
            )
            .await?;
        reply.body().deserialize()
    }

    async fn children(&self, element: &Element) -> Result<Vec<Element>> {
        self.ask(element, "GetChildren").await
    }

    async fn has_state(&self, element: &Element, state: u32) -> Result<bool> {
        let states: Vec<u32> = self.ask(element, "GetState").await?;
        Ok(states.first().is_some_and(|bits| bits & state != 0))
    }

    async fn ask<T>(&self, (app, path): &Element, method: &str) -> Result<T>
    where
        T: for<'d> zbus::wire::DynamicDeserialize<'d>,
    {
        let reply = self
            .accessibility
            .call_method(
                Some(app.as_str()),
                path,
                Some("org.a11y.atspi.Accessible"),
                method,
                &(),
            )
            .await?;
        Ok(reply.body().deserialize()?)
    }
}

/// The app answered that it does not know the call, as GTK 4 and Qt before 6.11 do.
fn has_no_search(error: &fdo::Error) -> bool {
    matches!(
        error,
        fdo::Error::UnknownMethod(_) | fdo::Error::UnknownInterface(_)
    )
}
