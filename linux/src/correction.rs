//! A Correction as events in and actions out (ADR 0002).
//!
//! Nothing here implements `Debug`: a failed assertion or a panic must not print Keystrokes.

use std::collections::BTreeSet;
use std::mem;
use std::time::Duration;

use crate::keys::{self, Code};
use crate::messages::{Answer, Control, Request, RequestKind};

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

/// What the Helper has to do.
#[derive(Clone, Copy, PartialEq, Eq)]
pub enum Action {
    /// Send this key event through the virtual keyboard.
    Key {
        /// The key.
        code: Code,
        /// Down or up.
        down: bool,
    },
    /// Send this to the Session Part.
    Ask(Request),
}

/// What is known about the control a Word is typed in.
#[derive(Clone, Copy, PartialEq, Eq)]
enum Focus {
    /// The Session Part was asked and has not answered.
    Asked { number: u8, at: Duration },
    /// It is not a Password Field.
    Ordinary(Control),
}

impl Focus {
    fn is_asked(self, by: u8) -> bool {
        matches!(self, Self::Asked { number, .. } if number == by)
    }
}

/// The Word being typed. It has at least one Keystroke.
struct Word {
    strokes: Vec<Keystroke>,
    focus: Focus,
    last_key: Duration,
}

#[derive(Clone, Copy, PartialEq, Eq)]
enum Step {
    /// Is the focus still where the Word began?
    CheckFocus,
    SwitchLayout,
}

/// A wrong Word whose Trigger Key waits, with every key after it.
struct Held {
    word: Word,
    trigger: Code,
    later: Vec<(Code, bool)>,
    step: Step,
    number: u8,
    asked_at: Duration,
}

enum State {
    /// The next character starts a Word.
    Ready,
    Typing(Word),
    Held(Held),
    /// In a Password Field, or maybe in one: nothing is remembered until the focus can have moved.
    Silent,
}

/// Numbers the requests, so that a late answer is told from the expected one.
struct Requests {
    last: u8,
}

impl Requests {
    fn next(&mut self, kind: RequestKind) -> Request {
        self.last = self.last.wrapping_add(1);
        Request {
            number: self.last,
            kind,
        }
    }
}

/// Follows the Word being typed and replaces it when it is one of the given Words.
///
/// Time is the time since any fixed moment; it never goes back.
pub struct Corrector {
    wrong_words: Vec<Vec<Keystroke>>,
    state: State,
    /// Keys that are down on the virtual keyboard, which is what the desktop sees.
    down: BTreeSet<Code>,
    requests: Requests,
}

impl Corrector {
    /// Corrects exactly these Words.
    #[must_use]
    pub fn new(wrong_words: Vec<Vec<Keystroke>>) -> Self {
        Self {
            wrong_words,
            state: State::Ready,
            down: BTreeSet::new(),
            requests: Requests { last: 0 },
        }
    }

    /// A key went down or up on a real keyboard.
    pub fn key(&mut self, code: Code, down: bool, now: Duration) -> Vec<Action> {
        let mut actions = self.expire(now);
        actions.extend(self.accept(code, down, now));
        actions
    }

    /// The desktop repeats a held key, so the length of the Word is no longer known.
    pub fn repeated(&mut self) {
        if matches!(self.state, State::Typing(_)) {
            self.state = State::Ready;
        }
    }

    /// The Session Part sent an answer.
    pub fn answered(&mut self, answer: Answer, now: Duration) -> Vec<Action> {
        let mut actions = self.expire(now);
        actions.extend(match answer {
            Answer::Focus { number, control } => self.focus_answered(number, control, now),
            Answer::Switch { number, switched } => self.switch_answered(number, switched, now),
            Answer::Moved { control } => {
                self.focus_moved(control);
                Vec::new()
            }
        });
        actions
    }

    /// Gives up what has waited too long. To be called when [`Self::deadline`] has passed.
    pub fn expire(&mut self, now: Duration) -> Vec<Action> {
        if self.deadline().is_none_or(|deadline| now < deadline) {
            return Vec::new();
        }
        let unknown_focus = match &self.state {
            State::Typing(word) => matches!(word.focus, Focus::Asked { .. }),
            State::Held(held) => held.step == Step::CheckFocus,
            State::Ready | State::Silent => false,
        };
        let next = if unknown_focus {
            State::Silent
        } else {
            State::Ready
        };
        self.leave_word(next, now)
    }

    /// When something has waited too long.
    #[must_use]
    pub fn deadline(&self) -> Option<Duration> {
        match &self.state {
            State::Ready | State::Silent => None,
            State::Typing(word) => Some(match word.focus {
                Focus::Asked { at, .. } => at + FOCUS_LIMIT,
                Focus::Ordinary(_) => word.last_key + WORD_GAP,
            }),
            State::Held(held) => Some(match (held.step, held.word.focus) {
                (Step::SwitchLayout, _) => held.asked_at + SWITCH_LIMIT,
                (Step::CheckFocus, Focus::Asked { at, .. }) => at + FOCUS_LIMIT,
                (Step::CheckFocus, Focus::Ordinary(_)) => held.asked_at + FOCUS_LIMIT,
            }),
        }
    }

    /// How many Keystrokes are in memory.
    #[must_use]
    pub fn kept(&self) -> usize {
        match &self.state {
            State::Ready | State::Silent => 0,
            State::Typing(word) => word.strokes.len(),
            State::Held(held) => held.word.strokes.len() + held.later.len(),
        }
    }

    fn accept(&mut self, code: Code, down: bool, now: Duration) -> Vec<Action> {
        if let State::Held(held) = &mut self.state {
            held.later.push((code, down));
            return Vec::new();
        }
        if !down {
            return self.pass_on(code, false).into_iter().collect();
        }
        if self.ends_wrong_word(code) {
            return self.hold(code, now);
        }
        let question = self.remember(code, now);
        self.pass_on(code, true)
            .into_iter()
            .chain(question)
            .collect()
    }

    fn ends_wrong_word(&self, code: Code) -> bool {
        let State::Typing(word) = &self.state else {
            return false;
        };
        keys::is_trigger(code)
            && !self.is_down(keys::is_shift)
            && !self.is_down(keys::is_shortcut_modifier)
            && self.wrong_words.contains(&word.strokes)
    }

    /// Keeps the Trigger Key back and asks where the focus is now.
    fn hold(&mut self, trigger: Code, now: Duration) -> Vec<Action> {
        let State::Typing(word) = mem::replace(&mut self.state, State::Ready) else {
            return Vec::new();
        };
        let request = self.requests.next(RequestKind::Focus);
        self.state = State::Held(Held {
            word,
            trigger,
            later: Vec::new(),
            step: Step::CheckFocus,
            number: request.number,
            asked_at: now,
        });
        // The kernel drops a press of a key that is already down, and the desktop repeats it.
        mem::take(&mut self.down)
            .into_iter()
            .map(|code| Action::Key { code, down: false })
            .chain([Action::Ask(request)])
            .collect()
    }

    /// Follows the Word. Returns the question for the focus when a Word starts.
    fn remember(&mut self, code: Code, now: Duration) -> Option<Action> {
        if keys::is_shift(code) {
            return None;
        }
        let shortcut = self.is_down(keys::is_shortcut_modifier);
        if keys::is_character(code) && !shortcut {
            let shift = self.is_down(keys::is_shift);
            return self.add(Keystroke { code, shift }, now);
        }
        match &mut self.state {
            State::Typing(word)
                if code == keys::BACKSPACE && !shortcut && word.strokes.len() > 1 =>
            {
                word.strokes.pop();
                word.last_key = now;
            }
            State::Silent if !keys::can_move_focus(code) => {}
            _ => self.state = State::Ready,
        }
        None
    }

    fn add(&mut self, stroke: Keystroke, now: Duration) -> Option<Action> {
        match &mut self.state {
            State::Typing(word) => {
                word.strokes.push(stroke);
                word.last_key = now;
                None
            }
            State::Ready => {
                let request = self.requests.next(RequestKind::Focus);
                self.state = State::Typing(Word {
                    strokes: vec![stroke],
                    focus: Focus::Asked {
                        number: request.number,
                        at: now,
                    },
                    last_key: now,
                });
                Some(Action::Ask(request))
            }
            State::Silent | State::Held(_) => None,
        }
    }

    fn focus_answered(
        &mut self,
        number: u8,
        control: Option<Control>,
        now: Duration,
    ) -> Vec<Action> {
        let (word, end) = match &mut self.state {
            State::Ready | State::Silent => return Vec::new(),
            State::Typing(word) => (word, None),
            State::Held(held) => (
                &mut held.word,
                Some((&mut held.step, &mut held.number, &mut held.asked_at)),
            ),
        };
        if word.focus.is_asked(number) {
            let Some(control) = control else {
                return self.leave_word(State::Silent, now);
            };
            word.focus = Focus::Ordinary(control);
            return Vec::new();
        }
        let Some((step, expected, asked_at)) = end else {
            return Vec::new();
        };
        if *step != Step::CheckFocus || *expected != number {
            return Vec::new();
        }
        let Some(control) = control else {
            return self.leave_word(State::Silent, now);
        };
        if word.focus != Focus::Ordinary(control) {
            return self.leave_word(State::Ready, now);
        }
        let request = self.requests.next(RequestKind::Switch);
        *step = Step::SwitchLayout;
        *expected = request.number;
        *asked_at = now;
        vec![Action::Ask(request)]
    }

    fn switch_answered(&mut self, number: u8, switched: bool, now: Duration) -> Vec<Action> {
        let State::Held(held) = &self.state else {
            return Vec::new();
        };
        if held.step != Step::SwitchLayout || held.number != number {
            return Vec::new();
        }
        let mut actions = if switched {
            replacement(&held.word.strokes)
        } else {
            Vec::new()
        };
        actions.extend(self.leave_word(State::Ready, now));
        actions
    }

    fn focus_moved(&mut self, control: Option<Control>) {
        match (&self.state, control) {
            // The question at the end of the Word finds out. Once it is answered, nothing does.
            (State::Held(_), _) => {}
            (_, None) => self.state = State::Silent,
            (State::Typing(word), Some(control)) if word.focus == Focus::Ordinary(control) => {}
            (_, Some(_)) => self.state = State::Ready,
        }
    }

    /// Forgets the Word. Keys that were held back go out now, the Trigger Key first.
    fn leave_word(&mut self, next: State, now: Duration) -> Vec<Action> {
        let State::Held(held) = mem::replace(&mut self.state, next) else {
            return Vec::new();
        };
        self.remember(held.trigger, now);
        let mut actions: Vec<Action> = self.pass_on(held.trigger, true).into_iter().collect();
        for (code, down) in held.later {
            actions.extend(self.accept(code, down, now));
        }
        actions
    }

    fn is_down(&self, kind: fn(Code) -> bool) -> bool {
        self.down.iter().any(|&code| kind(code))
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

/// Erases the Word and presses its keys again. No key may be down.
fn replacement(strokes: &[Keystroke]) -> Vec<Action> {
    let key = |code, down| Action::Key { code, down };
    let mut actions = Vec::new();
    for _ in strokes {
        actions.extend([true, false].map(|down| key(keys::BACKSPACE, down)));
    }
    for stroke in strokes {
        if stroke.shift {
            actions.push(key(keys::LEFT_SHIFT, true));
        }
        actions.extend([true, false].map(|down| key(stroke.code, down)));
        if stroke.shift {
            actions.push(key(keys::LEFT_SHIFT, false));
        }
    }
    actions
}
