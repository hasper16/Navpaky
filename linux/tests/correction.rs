//! Failures name the check only, never the Keystrokes.

use navpaky_linux::correction::{Action, Corrector, Keystroke};
use navpaky_linux::keys::*;

const Q: Code = 16;
const W: Code = 17;
const E: Code = 18;

fn stroke(code: Code) -> Keystroke {
    Keystroke { code, shift: false }
}

/// Knows the invented Word of the keys Q and W.
fn corrector() -> Corrector {
    Corrector::new(vec![vec![stroke(Q), stroke(W)]])
}

fn down(code: Code) -> Action {
    Action::Key { code, down: true }
}

fn up(code: Code) -> Action {
    Action::Key { code, down: false }
}

fn tap(corrector: &mut Corrector, code: Code) -> Vec<Action> {
    let mut actions = corrector.key(code, true);
    actions.extend(corrector.key(code, false));
    actions
}

fn taps(codes: &[Code]) -> Vec<Action> {
    codes.iter().flat_map(|&c| [down(c), up(c)]).collect()
}

fn check(actual: Vec<Action>, expected: Vec<Action>) {
    assert!(
        actual == expected,
        "other actions than expected: {} instead of {}",
        actual.len(),
        expected.len()
    );
}

#[test]
fn ordinary_keys_pass_through() {
    let mut c = corrector();
    check(tap(&mut c, E), taps(&[E]));
    check(tap(&mut c, SPACE), taps(&[SPACE]));
}

#[test]
fn trigger_key_is_held_back_until_the_switch() {
    for trigger in [SPACE, ENTER, TAB] {
        let mut c = corrector();
        tap(&mut c, Q);
        tap(&mut c, W);
        check(c.key(trigger, true), vec![Action::RequestSwitch]);
        check(c.key(trigger, false), vec![]);
        let mut expected = taps(&[BACKSPACE, BACKSPACE, Q, W]);
        expected.extend(taps(&[trigger]));
        check(c.switched(true), expected);
    }
}

#[test]
fn refused_switch_leaves_the_word() {
    let mut c = corrector();
    tap(&mut c, Q);
    tap(&mut c, W);
    tap(&mut c, SPACE);
    check(c.switched(false), taps(&[SPACE]));
}

#[test]
fn keys_typed_while_waiting_follow_the_word() {
    let mut c = corrector();
    tap(&mut c, Q);
    tap(&mut c, W);
    c.key(SPACE, true);
    check(tap(&mut c, E), vec![]);
    c.key(SPACE, false);
    let mut expected = taps(&[BACKSPACE, BACKSPACE, Q, W]);
    expected.extend([down(SPACE), down(E), up(E), up(SPACE)]);
    check(c.switched(true), expected);
}

#[test]
fn second_word_typed_while_waiting_is_corrected_too() {
    let mut c = corrector();
    for _ in 0..2 {
        tap(&mut c, Q);
        tap(&mut c, W);
        tap(&mut c, SPACE);
    }
    tap(&mut c, E);
    let mut expected = taps(&[BACKSPACE, BACKSPACE, Q, W, SPACE, Q, W]);
    expected.push(Action::RequestSwitch);
    check(c.switched(true), expected);
    check(c.switched(false), taps(&[SPACE, E]));
}

#[test]
fn keys_still_held_are_released_before_the_replay() {
    let mut c = corrector();
    tap(&mut c, Q);
    c.key(W, true);
    c.key(SPACE, true);
    let mut expected = vec![up(W)];
    expected.extend(taps(&[BACKSPACE, BACKSPACE, Q, W]));
    expected.push(down(SPACE));
    check(c.switched(true), expected);
    check(c.key(W, false), vec![]);
    check(c.key(SPACE, false), vec![up(SPACE)]);
}

#[test]
fn shift_is_replayed_with_its_key() {
    let mut c = Corrector::new(vec![vec![
        Keystroke {
            code: Q,
            shift: true,
        },
        stroke(W),
    ]]);
    c.key(LEFT_SHIFT, true);
    tap(&mut c, Q);
    c.key(LEFT_SHIFT, false);
    tap(&mut c, W);
    c.key(SPACE, true);
    let mut expected = taps(&[BACKSPACE, BACKSPACE]);
    expected.push(down(LEFT_SHIFT));
    expected.extend(taps(&[Q]));
    expected.push(up(LEFT_SHIFT));
    expected.extend(taps(&[W]));
    expected.push(down(SPACE));
    check(c.switched(true), expected);
}

#[test]
fn backspace_takes_back_a_keystroke() {
    let mut c = corrector();
    for code in [Q, E, BACKSPACE, W] {
        tap(&mut c, code);
    }
    check(c.key(SPACE, true), vec![Action::RequestSwitch]);
}

/// After any of these the Word on screen is not known, or the Trigger Key is part of a shortcut.
#[test]
fn no_correction_when_the_word_is_not_certain() {
    let mut repeated = corrector();
    tap(&mut repeated, Q);
    repeated.key(W, true);
    repeated.repeated();
    repeated.key(W, false);
    check(repeated.key(SPACE, true), vec![down(SPACE)]);

    for modifier in [
        LEFT_CTRL, RIGHT_CTRL, LEFT_ALT, RIGHT_ALT, LEFT_META, RIGHT_META,
    ] {
        let mut c = corrector();
        tap(&mut c, Q);
        tap(&mut c, W);
        c.key(modifier, true);
        check(c.key(SPACE, true), vec![down(SPACE)]);
    }

    const LEFT_ARROW: Code = 105;
    let mut moved = corrector();
    tap(&mut moved, Q);
    tap(&mut moved, LEFT_ARROW);
    tap(&mut moved, W);
    check(moved.key(SPACE, true), vec![down(SPACE)]);

    let mut shifted = corrector();
    tap(&mut shifted, Q);
    tap(&mut shifted, W);
    shifted.key(LEFT_SHIFT, true);
    check(shifted.key(SPACE, true), vec![down(SPACE)]);

    let mut longer = corrector();
    for code in [E, Q, W] {
        tap(&mut longer, code);
    }
    check(longer.key(SPACE, true), vec![down(SPACE)]);
}

#[test]
fn answer_without_a_request_does_nothing() {
    let mut c = corrector();
    tap(&mut c, Q);
    check(c.switched(true), vec![]);
}
