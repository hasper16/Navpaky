//! Failures name the check only, never the Keystrokes.

use std::num::NonZeroU32;
use std::time::Duration;

use navpaky_linux::correction::{
    Action, Corrector, FOCUS_LIMIT, Keystroke, SWITCH_LIMIT, WORD_GAP,
};
use navpaky_linux::keys::{
    BACKSPACE, Code, ENTER, ESCAPE, LEFT_ALT, LEFT_CTRL, LEFT_META, LEFT_SHIFT, RIGHT_ALT,
    RIGHT_CTRL, RIGHT_META, SPACE, TAB,
};
use navpaky_linux::messages::{Answer, Control, Request, RequestKind};

const Q: Code = 16;
const W: Code = 17;
const E: Code = 18;
const LEFT_ARROW: Code = 105;
const MILLISECOND: Duration = Duration::from_millis(1);

/// A Corrector that knows the invented Word of the keys Q and W, with a clock and an assistant
/// that remembers the requests.
struct Typist {
    corrector: Corrector,
    now: Duration,
    requests: Vec<Request>,
}

impl Typist {
    fn new() -> Self {
        Self::knowing(vec![stroke(Q), stroke(W)])
    }

    fn knowing(word: Vec<Keystroke>) -> Self {
        Self {
            corrector: Corrector::new(vec![word]),
            now: Duration::from_secs(100),
            requests: Vec::new(),
        }
    }

    /// The key events of the actions; the requests are remembered.
    fn keys(&mut self, actions: Vec<Action>) -> Vec<Action> {
        let mut keys = Vec::new();
        for action in actions {
            match action {
                Action::Key { .. } => keys.push(action),
                Action::Ask(request) => self.requests.push(request),
            }
        }
        keys
    }

    fn press(&mut self, code: Code) -> Vec<Action> {
        let actions = self.corrector.key(code, true, self.now);
        self.keys(actions)
    }

    fn release(&mut self, code: Code) -> Vec<Action> {
        let actions = self.corrector.key(code, false, self.now);
        self.keys(actions)
    }

    fn tap(&mut self, codes: &[Code]) -> Vec<Action> {
        let mut keys = Vec::new();
        for &code in codes {
            keys.extend(self.press(code));
            keys.extend(self.release(code));
        }
        keys
    }

    fn wait(&mut self, time: Duration) -> Vec<Action> {
        self.now += time;
        let actions = self.corrector.expire(self.now);
        self.keys(actions)
    }

    fn asked(&self, kind: RequestKind) -> bool {
        self.requests.last().is_some_and(|last| last.kind == kind)
    }

    /// The number of the latest request.
    fn number(&self) -> u8 {
        self.requests.last().expect("nothing was asked").number
    }

    fn send(&mut self, answer: Answer) -> Vec<Action> {
        let actions = self.corrector.answered(answer, self.now);
        self.keys(actions)
    }

    /// Answers the latest question for the focus.
    fn focus(&mut self, control: Option<Control>) -> Vec<Action> {
        let number = self.number();
        self.send(Answer::Focus { number, control })
    }

    fn switched(&mut self, switched: bool) -> Vec<Action> {
        let number = self.number();
        self.send(Answer::Switch { number, switched })
    }

    /// Types Q and W in the ordinary control 1.
    fn type_word(&mut self) {
        self.tap(&[Q]);
        self.focus(control(1));
        self.tap(&[W]);
    }

    /// Types the Word and the Trigger Key, up to the request for the Layout Switch.
    fn reach_switch(&mut self, trigger: Code) {
        self.type_word();
        self.press(trigger);
        self.focus(control(1));
    }
}

fn control(number: u32) -> Option<Control> {
    NonZeroU32::new(number).map(Control)
}

fn stroke(code: Code) -> Keystroke {
    Keystroke { code, shift: false }
}

fn down(code: Code) -> Action {
    Action::Key { code, down: true }
}

fn up(code: Code) -> Action {
    Action::Key { code, down: false }
}

fn taps(codes: &[Code]) -> Vec<Action> {
    codes.iter().flat_map(|&c| [down(c), up(c)]).collect()
}

#[track_caller]
fn check(actual: &[Action], expected: &[Action]) {
    assert!(
        actual == expected,
        "other key events than expected: {} instead of {}",
        actual.len(),
        expected.len()
    );
}

// The Word and the Trigger Key

#[test]
fn ordinary_keys_pass_through_without_waiting() {
    let mut t = Typist::new();
    check(&t.tap(&[E, SPACE]), &taps(&[E, SPACE]));
}

#[test]
fn trigger_key_is_held_back_until_the_switch() {
    for trigger in [SPACE, ENTER, TAB] {
        let mut t = Typist::new();
        t.type_word();
        check(&t.press(trigger), &[]);
        check(&t.focus(control(1)), &[]);
        assert!(t.asked(RequestKind::Switch));
        check(&t.release(trigger), &[]);
        check(
            &t.switched(true),
            &taps(&[BACKSPACE, BACKSPACE, Q, W, trigger]),
        );
    }
}

#[test]
fn refused_switch_leaves_the_word() {
    let mut t = Typist::new();
    t.reach_switch(SPACE);
    check(&t.switched(false), &[down(SPACE)]);
    assert_eq!(t.corrector.kept(), 0);
}

#[test]
fn late_switch_leaves_the_word() {
    let mut t = Typist::new();
    t.reach_switch(SPACE);
    check(&t.wait(SWITCH_LIMIT.saturating_sub(MILLISECOND)), &[]);
    check(&t.wait(MILLISECOND), &[down(SPACE)]);
    check(&t.switched(true), &[]);
}

#[test]
fn answer_to_another_request_does_nothing() {
    let mut t = Typist::new();
    t.reach_switch(SPACE);
    let number = t.number().wrapping_add(1);
    check(
        &t.send(Answer::Switch {
            number,
            switched: true,
        }),
        &[],
    );
    check(
        &t.switched(true),
        &[taps(&[BACKSPACE, BACKSPACE, Q, W]), vec![down(SPACE)]].concat(),
    );
}

// Keys around a Correction

#[test]
fn keys_typed_while_waiting_follow_the_word() {
    let mut t = Typist::new();
    t.reach_switch(SPACE);
    check(&t.tap(&[E]), &[]);
    check(&t.release(SPACE), &[]);
    let mut expected = taps(&[BACKSPACE, BACKSPACE, Q, W]);
    expected.extend([down(SPACE), down(E), up(E), up(SPACE)]);
    check(&t.switched(true), &expected);
}

#[test]
fn second_word_typed_while_waiting_is_corrected_too() {
    let mut t = Typist::new();
    t.reach_switch(SPACE);
    t.release(SPACE);
    t.tap(&[Q, W, SPACE, E]);
    check(
        &t.switched(true),
        &taps(&[BACKSPACE, BACKSPACE, Q, W, SPACE, Q, W]),
    );
    // The start and the end of the second Word were asked for one after the other.
    let [.., start, end] = t.requests[..] else {
        panic!("nothing was asked");
    };
    for request in [start, end] {
        check(
            &t.send(Answer::Focus {
                number: request.number,
                control: control(1),
            }),
            &[],
        );
    }
    check(
        &t.switched(true),
        &taps(&[BACKSPACE, BACKSPACE, Q, W, SPACE, E]),
    );
}

#[test]
fn keys_still_held_are_released_when_the_trigger_key_comes() {
    let mut t = Typist::new();
    t.tap(&[Q]);
    t.focus(control(1));
    t.press(W);
    check(&t.press(SPACE), &[up(W)]);
    check(&t.release(W), &[]);
    t.focus(control(1));
    let mut expected = taps(&[BACKSPACE, BACKSPACE, Q, W]);
    expected.push(down(SPACE));
    check(&t.switched(true), &expected);
    check(&t.release(SPACE), &[up(SPACE)]);
}

#[test]
fn shift_is_replayed_with_its_key() {
    let capital = Keystroke {
        code: Q,
        shift: true,
    };
    let mut t = Typist::knowing(vec![capital, stroke(W)]);
    t.press(LEFT_SHIFT);
    t.tap(&[Q]);
    t.focus(control(1));
    t.release(LEFT_SHIFT);
    t.tap(&[W]);
    t.press(SPACE);
    t.focus(control(1));
    let mut expected = taps(&[BACKSPACE, BACKSPACE]);
    expected.extend([down(LEFT_SHIFT), down(Q), up(Q), up(LEFT_SHIFT)]);
    expected.extend(taps(&[W]));
    expected.push(down(SPACE));
    check(&t.switched(true), &expected);
}

#[test]
fn backspace_takes_back_a_keystroke() {
    let mut t = Typist::new();
    t.tap(&[Q]);
    t.focus(control(1));
    t.tap(&[E, BACKSPACE, W]);
    check(&t.press(SPACE), &[]);
}

#[test]
fn key_repeat_drops_the_word() {
    let mut t = Typist::new();
    t.type_word();
    t.corrector.repeated();
    assert_eq!(t.corrector.kept(), 0);
    check(&t.press(SPACE), &[down(SPACE)]);
}

#[test]
fn shortcut_is_no_trigger_key() {
    for modifier in [
        LEFT_CTRL, RIGHT_CTRL, LEFT_ALT, RIGHT_ALT, LEFT_META, RIGHT_META, LEFT_SHIFT,
    ] {
        let mut t = Typist::new();
        t.type_word();
        t.press(modifier);
        check(&t.press(SPACE), &[down(SPACE)]);
        assert_eq!(t.corrector.kept(), 0);
    }
}

#[test]
fn moved_caret_and_longer_word_are_not_corrected() {
    for keys in [[Q, LEFT_ARROW, W], [E, Q, W], [Q, SPACE, W]] {
        let mut t = Typist::new();
        for key in keys {
            t.tap(&[key]);
            t.focus(control(1));
        }
        check(&t.press(SPACE), &[down(SPACE)]);
        assert_eq!(t.corrector.kept(), 0);
    }
}

// Password Fields (design D6)

#[test]
fn focus_is_asked_once_when_a_word_starts() {
    let mut t = Typist::new();
    t.tap(&[E, E, E]);
    assert_eq!(t.requests.len(), 1);
    assert!(t.asked(RequestKind::Focus));
    assert_eq!(t.corrector.kept(), 3);
}

#[test]
fn password_field_drops_the_keystrokes_and_keeps_no_more() {
    let mut t = Typist::new();
    t.tap(&[Q]);
    t.focus(None);
    assert_eq!(t.corrector.kept(), 0);
    check(&t.tap(&[W, SPACE, Q, W]), &taps(&[W, SPACE, Q, W]));
    assert_eq!(t.corrector.kept(), 0);
    assert_eq!(t.requests.len(), 1);
}

#[test]
fn no_answer_in_time_is_a_password_field() {
    let mut t = Typist::new();
    t.tap(&[Q]);
    t.wait(FOCUS_LIMIT.saturating_sub(MILLISECOND));
    t.tap(&[W]);
    assert_eq!(t.corrector.kept(), 2);
    assert_eq!(t.corrector.deadline(), Some(t.now + MILLISECOND));
    t.wait(MILLISECOND);
    assert_eq!(t.corrector.kept(), 0);
    t.focus(control(1));
    check(&t.tap(&[Q, W, SPACE]), &taps(&[Q, W, SPACE]));
    assert_eq!(t.corrector.kept(), 0);
}

#[test]
fn key_that_can_move_the_focus_ends_the_silence() {
    for key in [TAB, ENTER, ESCAPE, LEFT_ALT] {
        let mut t = Typist::new();
        t.tap(&[E]);
        t.focus(None);
        t.tap(&[key]);
        t.tap(&[Q]);
        assert_eq!(t.requests.len(), 2);
        assert_eq!(t.corrector.kept(), 1);
    }
}

#[test]
fn another_control_at_the_end_drops_the_word() {
    let mut t = Typist::new();
    t.type_word();
    check(&t.press(SPACE), &[]);
    check(&t.focus(control(2)), &[down(SPACE)]);
    assert_eq!(t.corrector.kept(), 0);
}

#[test]
fn password_field_at_the_end_drops_the_word() {
    let mut t = Typist::new();
    t.type_word();
    t.press(SPACE);
    check(&t.focus(None), &[down(SPACE)]);
    t.tap(&[E]);
    assert_eq!(t.corrector.kept(), 0);
}

#[test]
fn no_answer_at_the_end_delivers_the_trigger_key() {
    let mut t = Typist::new();
    t.type_word();
    t.press(SPACE);
    t.tap(&[E]);
    let mut expected = vec![down(SPACE)];
    expected.extend(taps(&[E]));
    check(&t.wait(FOCUS_LIMIT), &expected);
    assert_eq!(t.corrector.kept(), 0);
}

#[test]
fn trigger_key_waits_for_the_first_answer_too() {
    let mut t = Typist::new();
    t.tap(&[Q, W]);
    let start = t.number();
    check(&t.press(SPACE), &[]);
    check(
        &t.send(Answer::Focus {
            number: start,
            control: control(1),
        }),
        &[],
    );
    t.focus(control(1));
    assert!(t.asked(RequestKind::Switch));

    let mut password = Typist::new();
    password.tap(&[Q, W]);
    let start = password.number();
    password.press(SPACE);
    check(
        &password.send(Answer::Focus {
            number: start,
            control: None,
        }),
        &[down(SPACE)],
    );
    assert_eq!(password.corrector.kept(), 0);
}

#[test]
fn pause_ends_the_word() {
    let mut t = Typist::new();
    t.type_word();
    assert_eq!(t.corrector.deadline(), Some(t.now + WORD_GAP));
    t.wait(WORD_GAP.saturating_sub(MILLISECOND));
    assert_eq!(t.corrector.kept(), 2);
    t.wait(MILLISECOND);
    assert_eq!(t.corrector.kept(), 0);
    check(&t.press(SPACE), &[down(SPACE)]);
}

#[test]
fn reported_focus_change_ends_the_word() {
    let mut t = Typist::new();
    t.type_word();
    t.send(Answer::Moved {
        control: control(1),
    });
    assert_eq!(t.corrector.kept(), 2, "the same control");
    t.send(Answer::Moved {
        control: control(2),
    });
    assert_eq!(t.corrector.kept(), 0);

    t.tap(&[Q]);
    t.send(Answer::Moved {
        control: control(2),
    });
    assert_eq!(t.corrector.kept(), 0, "before the first answer");

    t.type_word();
    t.send(Answer::Moved { control: None });
    t.tap(&[E]);
    assert_eq!(t.corrector.kept(), 0, "a Password Field");
    t.send(Answer::Moved {
        control: control(3),
    });
    t.tap(&[E]);
    assert_eq!(t.corrector.kept(), 1, "an ordinary control again");
}
