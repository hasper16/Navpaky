//! Key codes of `linux/input-event-codes.h` that the prototype needs.

pub type Code = u16;

pub const BACKSPACE: Code = 14;
pub const TAB: Code = 15;
pub const ENTER: Code = 28;
pub const LEFT_CTRL: Code = 29;
pub const LEFT_SHIFT: Code = 42;
pub const RIGHT_SHIFT: Code = 54;
pub const LEFT_ALT: Code = 56;
pub const SPACE: Code = 57;
pub const RIGHT_CTRL: Code = 97;
pub const RIGHT_ALT: Code = 100;
pub const LEFT_META: Code = 125;
pub const RIGHT_META: Code = 126;

/// Keys that end a Word and start a Correction.
pub fn is_trigger(code: Code) -> bool {
    matches!(code, SPACE | ENTER | TAB)
}

pub fn is_shift(code: Code) -> bool {
    matches!(code, LEFT_SHIFT | RIGHT_SHIFT)
}

/// Ctrl, Alt and Meta: a key pressed with one of them is a shortcut, not text.
pub fn is_shortcut_modifier(code: Code) -> bool {
    matches!(
        code,
        LEFT_CTRL | RIGHT_CTRL | LEFT_ALT | RIGHT_ALT | LEFT_META | RIGHT_META
    )
}

/// The 47 character keys of an ANSI keyboard and the ISO key beside Left Shift.
pub fn is_character(code: Code) -> bool {
    matches!(code, 2..=13 | 16..=27 | 30..=41 | 43..=53 | 86)
}
