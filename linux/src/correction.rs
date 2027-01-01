//! A Correction as events in and actions out (ADR 0002).
//!
//! Nothing here implements `Debug`: a failed assertion or a panic must not print Keystrokes.

use std::time::Duration;

use crate::keys::Code;
use crate::messages::{Answer, Request};

/// How long a Keystroke may wait for the word that the focus is not in a Password Field.
pub const FOCUS_LIMIT: Duration = Duration::from_millis(300);
/// How long a Layout Switch may take, as on Windows.
pub const SWITCH_LIMIT: Duration = Duration::from_millis(500);
/// A pause that ends a Word, as on Windows.
pub const WORD_GAP: Duration = Duration::from_secs(2);

/// One key press of a Word, by key position.
#[derive(Clone, Copy, PartialEq, Eq)]
pub struct Keystroke {
    /// The key.
    pub code: Code,
    /// Whether Shift was down.
    pub shift: bool,
}

/// What the helper has to do.
#[derive(Clone, Copy, PartialEq, Eq)]
pub enum Action {
    /// Send this key event through the virtual keyboard.
    Key {
        /// The key.
        code: Code,
        /// Down or up.
        down: bool,
    },
    /// Send this to the session part.
    Ask(Request),
}

/// Follows the Word being typed and replaces it when it is one of the given Words.
///
/// Time is the time since any fixed moment; it never goes back.
pub struct Corrector {}

impl Corrector {
    /// Corrects exactly these Words.
    #[must_use]
    pub fn new(_wrong_words: Vec<Vec<Keystroke>>) -> Self {
        Self {}
    }

    /// A key went down or up on a real keyboard.
    pub fn key(&mut self, code: Code, down: bool, _now: Duration) -> Vec<Action> {
        vec![Action::Key { code, down }]
    }

    /// The desktop repeats a held key, so the length of the Word is no longer known.
    pub fn repeated(&mut self) {}

    /// The session part sent an answer.
    pub fn answered(&mut self, _answer: Answer, _now: Duration) -> Vec<Action> {
        Vec::new()
    }

    /// Gives up what has waited too long. To be called when [`Self::deadline`] has passed.
    pub fn expire(&mut self, _now: Duration) -> Vec<Action> {
        Vec::new()
    }

    /// When something has waited too long.
    #[must_use]
    pub fn deadline(&self) -> Option<Duration> {
        None
    }

    /// How many Keystrokes are in memory.
    #[must_use]
    pub fn kept(&self) -> usize {
        usize::MAX
    }
}
