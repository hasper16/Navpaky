//! Key codes of `linux/input-event-codes.h` that the prototype needs.

/// The position of a key, as the kernel numbers it.
pub type Code = u16;

/// Escape.
pub const ESCAPE: Code = 1;
/// Backspace.
pub const BACKSPACE: Code = 14;
/// Tab.
pub const TAB: Code = 15;
/// Enter of the main block.
pub const ENTER: Code = 28;
/// Left Ctrl.
pub const LEFT_CTRL: Code = 29;
/// Left Shift.
pub const LEFT_SHIFT: Code = 42;
/// Right Shift.
pub const RIGHT_SHIFT: Code = 54;
/// Left Alt.
pub const LEFT_ALT: Code = 56;
/// Space.
pub const SPACE: Code = 57;
/// Right Ctrl.
pub const RIGHT_CTRL: Code = 97;
/// Right Alt, which is `AltGr` in many Layouts.
pub const RIGHT_ALT: Code = 100;
/// Left Super.
pub const LEFT_META: Code = 125;
/// Right Super.
pub const RIGHT_META: Code = 126;

/// Whether the key ends a Word and can start a Correction.
#[must_use]
pub fn is_trigger(code: Code) -> bool {
    matches!(code, SPACE | ENTER | TAB)
}

/// Whether the key is one of the two Shift keys.
#[must_use]
pub fn is_shift(code: Code) -> bool {
    matches!(code, LEFT_SHIFT | RIGHT_SHIFT)
}

/// Whether a key pressed together with this one is a shortcut and not text.
#[must_use]
pub fn is_shortcut_modifier(code: Code) -> bool {
    matches!(
        code,
        LEFT_CTRL | RIGHT_CTRL | LEFT_ALT | RIGHT_ALT | LEFT_META | RIGHT_META
    )
}

/// Whether the key can move the focus, alone or as part of a shortcut.
#[must_use]
pub fn can_move_focus(code: Code) -> bool {
    matches!(code, TAB | ENTER | ESCAPE) || is_shortcut_modifier(code)
}

/// Whether the key is one of the 47 character keys of an ANSI keyboard or the ISO key beside
/// Left Shift.
#[must_use]
pub fn is_character(code: Code) -> bool {
    matches!(code, 2..=13 | 16..=27 | 30..=41 | 43..=53 | 86)
}
