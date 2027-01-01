//! KDE: `KWin` knows the Layouts, the accessibility bus knows the focus.

use navpaky_linux::messages::Control;
use zbus::{Connection, Proxy};

use crate::Result;
use crate::accessibility::{Accessibility, Element, Focus};

pub struct Kde {
    layouts: Proxy<'static>,
    accessibility: Accessibility,
    /// What had the focus at the last request, and the number that stands for it.
    focused: Vec<Element>,
    number: u32,
}

impl Kde {
    pub async fn connect(bus: &Connection) -> Result<Self> {
        let layouts = Proxy::new(
            bus,
            "org.kde.keyboard",
            "/Layouts",
            "org.kde.KeyboardLayouts",
        );
        Ok(Self {
            layouts: layouts.await?,
            accessibility: Accessibility::connect(bus).await?,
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

    pub async fn focus(&mut self) -> Result<Option<Control>> {
        let focused = match self.accessibility.focus().await? {
            Focus::Password => return Ok(None),
            Focus::Nowhere => return Err("no focused control on the accessibility bus".into()),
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
