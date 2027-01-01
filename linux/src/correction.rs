//! A Correction as key events in and actions out (ADR 0002).
//!
//! Nothing here implements `Debug`: a failed assertion or a panic must not print Keystrokes.

use crate::keys::Code;

/// One key press of a Word, by key position.
#[derive(Clone, Copy, PartialEq, Eq)]
pub struct Keystroke {
    pub code: Code,
    pub shift: bool,
}

#[derive(Clone, Copy, PartialEq, Eq)]
pub enum Action {
    /// Send this key event through the virtual keyboard.
    Key { code: Code, down: bool },
    /// Ask the session part for the Layout Switch, then call [`Corrector::switched`].
    RequestSwitch,
}

/// Follows the Word being typed and replaces it when it is one of the given Words.
pub struct Corrector {
    wrong_words: Vec<Vec<Keystroke>>,
}

impl Corrector {
    pub fn new(wrong_words: Vec<Vec<Keystroke>>) -> Self {
        Self { wrong_words }
    }

    /// A key went down or up on a real keyboard.
    pub fn key(&mut self, _code: Code, _down: bool) -> Vec<Action> {
        let _ = &self.wrong_words;
        Vec::new()
    }

    /// The desktop repeats a held key, so the length of the Word is no longer known.
    pub fn repeated(&mut self) {}

    /// The Layout Switch was confirmed, or refused.
    pub fn switched(&mut self, _confirmed: bool) -> Vec<Action> {
        Vec::new()
    }
}
