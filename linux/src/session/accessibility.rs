//! The accessibility bus, where apps describe their controls.

use std::collections::HashMap;
use std::sync::mpsc::Sender;
use std::thread;
use std::time::{Duration, Instant};

use futures_util::StreamExt;
use futures_util::future::join_all;
use zbus::proxy::{self, CacheProperties};
use zbus::{
    Connection, MatchRule, MessageStream, OwnedObjectPath, OwnedVariant, Proxy, block_on,
    connection, fdo, message,
};

use crate::{Event, Result};

/// The role "password text" of AT-SPI.
const PASSWORD: u32 = 40;
/// States of AT-SPI, as bits of the first number.
const ACTIVE: u32 = 1 << 1;
const FOCUSED: u32 = 1 << 12;
/// The path of the registry's list of apps, and of each app itself.
const ROOT: &str = "/org/a11y/atspi/accessible/root";
/// One app that hangs must not use up the time.
const CALL_LIMIT: Duration = Duration::from_millis(200);
/// Less than the Helper waits.
const SEARCH_LIMIT: Duration = Duration::from_millis(250);

/// An element on the accessibility bus: its app and its path.
pub type Element = (String, OwnedObjectPath);

struct Window {
    element: Element,
    process: Option<u32>,
    /// Whether its app calls it the active one.
    active: bool,
}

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

/// An app's "state changed": the state, whether it is set, and details that do not matter here.
type StateChanged = (String, i32, i32, OwnedVariant, Details);
type Details = HashMap<String, OwnedVariant>;

pub struct Accessibility {
    connection: Connection,
    bus: Proxy<'static>,
    /// The element of each app that got the focus last.
    announced: HashMap<String, Element>,
}

impl Accessibility {
    pub async fn connect(bus: &Connection) -> Result<Self> {
        let (service, path) = ("org.a11y.Bus", "/org/a11y/bus");
        // Apps describe their controls only when an assistive program says it is there.
        let status = Proxy::new(bus, service, path, "org.a11y.Status").await?;
        status.set_property("IsEnabled", true).await?;
        let address: String = Proxy::new(bus, service, path, service)
            .await?
            .call("GetAddress", &())
            .await?;
        let connection = connection::Builder::address(address.as_str())
            .method_timeout(CALL_LIMIT)
            .build()
            .await?;
        let name = "org.freedesktop.DBus";
        let bus = Proxy::new(&connection, name, "/org/freedesktop/DBus", name).await?;
        Ok(Self {
            connection,
            bus,
            announced: HashMap::new(),
        })
    }

    /// Passes on every element that gets or loses the focus.
    pub async fn report_focus(&self, sender: Sender<Event>) -> Result<()> {
        let rule = MatchRule::builder()
            .msg_type(message::Type::Signal)
            .interface("org.a11y.atspi.Event.Object")
            .member("StateChanged")
            .arg(0, "focused")
            .build()?;
        let mut changes = MessageStream::for_match_rule(rule, &self.connection, None).await?;
        // Apps send events only when someone has registered for them.
        let (service, path) = ("org.a11y.atspi.Registry", "/org/a11y/atspi/registry");
        let events = Proxy::new(&self.connection, service, path, service).await?;
        let properties: &[&str] = &[];
        let arguments = ("object:state-changed:focused", properties, "");
        events.call_method("RegisterEvent", &arguments).await?;
        thread::spawn(move || {
            while let Some(Ok(signal)) = block_on(changes.next()) {
                let header = signal.header();
                let (Some(app), Some(path)) = (header.sender(), header.path()) else {
                    continue;
                };
                let Ok((_, set, ..)) = signal.body().deserialize::<StateChanged>() else {
                    continue;
                };
                let element = (app.to_string(), path.to_owned().into());
                if sender.send(Event::Focused(element, set != 0)).is_err() {
                    return;
                }
            }
            let _ = sender.send(Event::Gone);
        });
        Ok(())
    }

    pub fn focused(&mut self, element: Element, has_focus: bool) {
        if has_focus {
            self.announced.insert(element.0.clone(), element);
        } else if self.announced.get(&element.0) == Some(&element) {
            self.announced.remove(&element.0);
        }
    }

    /// The focused elements of the process that has the keyboard, or nothing when one of them is a
    /// Password Field. Qt marks several elements as focused. An error when none has the focus.
    pub async fn focus(&self, process: u32) -> Result<Option<Vec<Element>>> {
        let limit = Instant::now() + SEARCH_LIMIT;
        let mut focused = Vec::new();
        for window in with_keyboard(self.windows().await?, process) {
            // An app that does not tell its toolkit is searched like any other.
            if self.is_chromium(&window).await.unwrap_or_default() {
                focused.extend(self.still_focused(&window.0).await?);
            } else {
                focused.extend(self.focused_in(window, limit).await?);
            }
        }
        if focused.is_empty() {
            // The app may have come to the bus after its window got the keyboard.
            self.wake(process).await?;
            return Err("no focused control on the accessibility bus".into());
        }
        for element in &focused {
            if self.ask::<u32>(element, "GetRole").await? == PASSWORD {
                return Ok(None);
            }
        }
        Ok(Some(focused))
    }

    /// Chromium describes only its window until someone asks for its attributes, as a screen reader
    /// does. Then it describes the rest too, for as long as it runs.
    pub async fn wake(&self, process: u32) -> Result<()> {
        for app in self.children(&registry()?).await? {
            if self.process_of(&app).await != Some(process) {
                continue;
            }
            for window in self.children(&app).await? {
                let _: HashMap<String, String> = self.ask(&window, "GetAttributes").await?;
            }
        }
        Ok(())
    }

    async fn windows(&self) -> Result<Vec<Window>> {
        let mut windows = Vec::new();
        for app in self.children(&registry()?).await? {
            let process = self.process_of(&app).await;
            // An app that does not answer cannot say that one of its windows is active.
            for element in self.children(&app).await.unwrap_or_default() {
                let active = self.has_state(&element, ACTIVE).await.unwrap_or_default();
                windows.push(Window {
                    element,
                    process,
                    active,
                });
            }
        }
        Ok(windows)
    }

    /// Chromium cannot search a page with 5,000 elements within the limit. But it announces each
    /// change of the focus, also when a window gets it back.
    async fn is_chromium(&self, (app, _): &Element) -> Result<bool> {
        let application: Proxy = proxy::Builder::new(&self.connection)
            .destination(app.as_str())
            .path(ROOT)
            .interface("org.a11y.atspi.Application")
            .cache_properties(CacheProperties::No)
            .build()
            .await?;
        let toolkit: String = application.get_property("ToolkitName").await?;
        Ok(toolkit == "Chromium")
    }

    async fn still_focused(&self, app: &str) -> Result<Option<Element>> {
        let Some(element) = self.announced.get(app) else {
            return Ok(None);
        };
        let has_focus = self.has_state(element, FOCUSED).await?;
        Ok(has_focus.then(|| element.clone()))
    }

    async fn process_of(&self, (app, _): &Element) -> Option<u32> {
        let name = "GetConnectionUnixProcessID";
        self.bus.call(name, &(app.as_str(),)).await.ok()
    }

    /// The app searches itself if it can, as GTK 3 and the browsers do. Otherwise each element is
    /// asked, which takes too long in a large window.
    async fn focused_in(&self, window: Element, limit: Instant) -> Result<Vec<Element>> {
        match self.search(&window).await {
            Err(zbus::Error::FDO(error)) if has_no_search(&error) => {}
            result => return Ok(result?),
        }
        let mut focused = Vec::new();
        let mut level = vec![window];
        let mut asked = 0;
        while !level.is_empty() {
            if Instant::now() > limit {
                return Err(format!("stopped after {asked} elements").into());
            }
            asked += level.len();
            // All at once: waiting for each answer in turn takes most of the time.
            let questions = level.iter().map(|element| self.describe(element));
            let answers = join_all(questions).await;
            let mut next = Vec::new();
            for (element, answer) in level.into_iter().zip(answers) {
                let (has_focus, children) = answer?;
                next.extend(children);
                if has_focus {
                    focused.push(element);
                }
            }
            level = next;
        }
        Ok(focused)
    }

    /// Whether the element has the focus, and its children.
    async fn describe(&self, element: &Element) -> Result<(bool, Vec<Element>)> {
        let children = self.children(element).await?;
        Ok((self.has_state(element, FOCUSED).await?, children))
    }

    async fn search(&self, (app, path): &Element) -> zbus::Result<Vec<Element>> {
        const ALL: i32 = 1;
        const IN_ORDER: u32 = 1;
        const NO_LIMIT: i32 = 0;
        let states = [FOCUSED.cast_signed(), 0];
        let rule: Rule = (&states, ALL, HashMap::new(), ALL, &[], ALL, &[], ALL, false);
        let reply = self
            .connection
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
            .connection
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

/// The active windows of the process that has the keyboard. Any other window that calls itself
/// active must not speak for it. Chromium may not mark its window as active, so when no app does,
/// all windows of the process count.
fn with_keyboard(windows: Vec<Window>, process: u32) -> Vec<Element> {
    let marked = windows.iter().any(|window| window.active);
    windows
        .into_iter()
        .filter(|window| window.process == Some(process) && (window.active || !marked))
        .map(|window| window.element)
        .collect()
}

/// The element whose children are the apps.
fn registry() -> Result<Element> {
    let path = OwnedObjectPath::try_from(ROOT)?;
    Ok(("org.a11y.atspi.Registry".to_owned(), path))
}

/// The app answered that it does not know the call. Before 6.11, Qt says so of the whole object; if
/// the window is really gone, the next question to it fails too.
fn has_no_search(error: &fdo::Error) -> bool {
    matches!(
        error,
        fdo::Error::UnknownMethod(_)
            | fdo::Error::UnknownInterface(_)
            | fdo::Error::UnknownObject(_)
    )
}

#[cfg(test)]
mod tests {
    use super::*;

    /// The process that has the keyboard, and one that has not.
    const OWN: u32 = 1;
    const OTHER: u32 = 2;

    fn window(name: &str, process: u32, active: bool) -> Window {
        Window {
            element: (name.to_owned(), registry().unwrap().1),
            process: Some(process),
            active,
        }
    }

    /// The names of the windows that count.
    fn chosen(windows: Vec<Window>) -> Vec<String> {
        with_keyboard(windows, OWN)
            .into_iter()
            .map(|(name, _)| name)
            .collect()
    }

    #[test]
    fn active_window_of_another_process_does_not_count() {
        let windows = vec![window("other", OTHER, true), window("own", OWN, true)];
        assert_eq!(chosen(windows), ["own"]);
    }

    #[test]
    fn nothing_counts_when_only_another_process_has_an_active_window() {
        let windows = vec![window("other", OTHER, true), window("own", OWN, false)];
        assert_eq!(chosen(windows), [] as [String; 0]);
    }

    #[test]
    fn window_in_the_background_does_not_count() {
        let windows = vec![window("back", OWN, false), window("front", OWN, true)];
        assert_eq!(chosen(windows), ["front"]);
    }

    #[test]
    fn every_window_of_the_process_counts_when_no_app_has_an_active_one() {
        let windows = vec![window("other", OTHER, false), window("own", OWN, false)];
        assert_eq!(chosen(windows), ["own"]);
    }
}
