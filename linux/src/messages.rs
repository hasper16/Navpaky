//! What the helper and the session part tell each other.
//!
//! A request is a number and a kind, so it cannot carry anything about the keys.

use std::num::NonZeroU32;

/// What the helper wants to know or to have done.
#[derive(Clone, Copy, PartialEq, Eq)]
pub enum RequestKind {
    /// Which control has the focus?
    Focus,
    /// Switch to the other Layout.
    Switch,
}

/// A question of the helper to the session part.
#[derive(Clone, Copy, PartialEq, Eq)]
pub struct Request {
    /// Repeated in the answer.
    pub number: u8,
    /// What is asked.
    pub kind: RequestKind,
}

impl Request {
    /// The length of every request.
    pub const LENGTH: usize = 2;

    /// The request as it is sent.
    #[must_use]
    pub fn to_bytes(self) -> [u8; Self::LENGTH] {
        [0; Self::LENGTH]
    }

    /// Reads a request; `None` when its kind is unknown.
    #[must_use]
    pub fn from_bytes(_bytes: [u8; Self::LENGTH]) -> Option<Self> {
        None
    }
}

/// Stands for one focused control that is not a Password Field. Another control, or the same one
/// focused again, has another number.
#[derive(Clone, Copy, PartialEq, Eq)]
pub struct Control(pub NonZeroU32);

/// What the session part tells the helper. No control means a Password Field or no clear answer.
#[derive(Clone, Copy, PartialEq, Eq)]
pub enum Answer {
    /// The answer to [`RequestKind::Focus`].
    Focus {
        /// The number of the request.
        number: u8,
        /// The focused control.
        control: Option<Control>,
    },
    /// The answer to [`RequestKind::Switch`].
    Switch {
        /// The number of the request.
        number: u8,
        /// Whether the desktop confirmed the Layout Switch.
        switched: bool,
    },
    /// The focus moved. Sent without a request, where the desktop reports it.
    Moved {
        /// The control that has the focus now.
        control: Option<Control>,
    },
}

impl Answer {
    /// The length of every answer.
    pub const LENGTH: usize = 6;

    /// The answer as it is sent.
    #[must_use]
    pub fn to_bytes(self) -> [u8; Self::LENGTH] {
        [0; Self::LENGTH]
    }

    /// Reads an answer; `None` when it makes no sense.
    #[must_use]
    pub fn from_bytes(_bytes: [u8; Self::LENGTH]) -> Option<Self> {
        None
    }
}
