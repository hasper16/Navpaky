namespace Navpaky.DesktopChecks {
  internal enum MoveKind {
    // At a person's pace.
    Type,

    // Every key in one call, faster than any typist.
    TypeAtOnce,
    Hotkey,

    // Ctrl+A, then the Hotkey.
    HotkeyOnAllText,
    Undo,
    SwitchLayout,
  }
}
