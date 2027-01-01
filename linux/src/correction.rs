//! A Correction as key events in and actions out (ADR 0002).
//!
//! Nothing here implements `Debug`: a failed assertion or a panic must not print Keystrokes.

use std::collections::BTreeSet;

use crate::keys::{self, Code};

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

/// A Correction that waits for its Layout Switch.
struct Waiting {
    trigger: Code,
    later: Vec<(Code, bool)>,
}

/// Follows the Word being typed and replaces it when it is one of the given Words.
pub struct Corrector {
    wrong_words: Vec<Vec<Keystroke>>,
    word: Vec<Keystroke>,
    /// Keys that are down on the virtual keyboard, which is what the desktop sees.
    down: BTreeSet<Code>,
    waiting: Option<Waiting>,
}

impl Corrector {
    pub fn new(wrong_words: Vec<Vec<Keystroke>>) -> Self {
        Self {
            wrong_words,
            word: Vec::new(),
            down: BTreeSet::new(),
            waiting: None,
        }
    }

    /// A key went down or up on a real keyboard.
    pub fn key(&mut self, code: Code, down: bool) -> Vec<Action> {
        if let Some(waiting) = &mut self.waiting {
            waiting.later.push((code, down));
            return Vec::new();
        }
        if down && self.ends_wrong_word(code) {
            self.waiting = Some(Waiting {
                trigger: code,
                later: Vec::new(),
            });
            return vec![Action::RequestSwitch];
        }
        if down {
            self.follow(code);
        }
        self.pass_on(code, down).into_iter().collect()
    }

    /// The desktop repeats a held key, so the length of the Word is no longer known.
    pub fn repeated(&mut self) {
        self.word.clear();
    }

    /// The Layout Switch was confirmed, or refused.
    pub fn switched(&mut self, confirmed: bool) -> Vec<Action> {
        let Some(Waiting { trigger, later }) = self.waiting.take() else {
            return Vec::new();
        };
        let word = std::mem::take(&mut self.word);
        let mut actions = Vec::new();
        if confirmed {
            // The kernel drops a press of a key that is already down.
            actions.extend(
                std::mem::take(&mut self.down)
                    .into_iter()
                    .map(|code| Action::Key { code, down: false }),
            );
            for _ in &word {
                tap(keys::BACKSPACE, &mut actions);
            }
            for stroke in word {
                replay(stroke, &mut actions);
            }
        }
        actions.extend(self.pass_on(trigger, true));
        for (code, down) in later.into_iter().skip(usize::MAX) {
            actions.extend(self.key(code, down));
        }
        actions
    }

    fn ends_wrong_word(&self, code: Code) -> bool {
        keys::is_trigger(code)
            && !self
                .down
                .iter()
                .any(|&held| keys::is_shift(held) || keys::is_shortcut_modifier(held))
            && self.wrong_words.contains(&self.word)
    }

    fn follow(&mut self, code: Code) {
        if keys::is_shift(code) {
            return;
        }
        let shortcut = self
            .down
            .iter()
            .any(|&held| keys::is_shortcut_modifier(held));
        if keys::is_character(code) && !shortcut {
            let shift = self.down.iter().any(|&held| keys::is_shift(held));
            self.word.push(Keystroke { code, shift });
        } else if code == keys::BACKSPACE && !shortcut {
            self.word.pop();
        } else {
            self.word.clear();
        }
    }

    /// Nothing for a key whose state the desktop already knows.
    fn pass_on(&mut self, code: Code, down: bool) -> Option<Action> {
        let changed = if down {
            self.down.insert(code)
        } else {
            self.down.remove(&code)
        };
        changed.then_some(Action::Key { code, down })
    }
}

fn replay(stroke: Keystroke, actions: &mut Vec<Action>) {
    let shift = |down| Action::Key {
        code: keys::LEFT_SHIFT,
        down,
    };
    if stroke.shift {
        actions.push(shift(true));
    }
    tap(stroke.code, actions);
    if stroke.shift {
        actions.push(shift(false));
    }
}

fn tap(code: Code, actions: &mut Vec<Action>) {
    actions.extend([true, false].map(|down| Action::Key { code, down }));
}
