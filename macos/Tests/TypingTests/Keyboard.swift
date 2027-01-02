import Carbon
import CoreGraphics
import Testing

/// The tests that use the keyboard, the focus or the Layouts of the Mac run one after another.
@Suite(.serialized, .timeLimit(.minutes(5)))
enum WithKeyboard {}

/// Types on the keyboard of the Mac, without the mark of the program.
enum Keyboard {
  /// The keys of "ghbdtn", a Russian word typed in the US Layout.
  static let word = [
    kVK_ANSI_G, kVK_ANSI_H, kVK_ANSI_B, kVK_ANSI_D, kVK_ANSI_T, kVK_ANSI_N, kVK_Space,
  ]

  /// The keys of "hello", a word that is right in the US Layout.
  static let rightWord = [
    kVK_ANSI_H, kVK_ANSI_E, kVK_ANSI_L, kVK_ANSI_L, kVK_ANSI_O, kVK_Space,
  ]

  /// Presses and releases keys with a pause after each, in microseconds.
  static func type(_ keys: some Sequence<Int>, pause: useconds_t = 30_000) {
    for key in keys {
      for isDown in [true, false] {
        let event = CGEvent(
          keyboardEventSource: nil, virtualKey: CGKeyCode(key), keyDown: isDown)
        event?.flags = []
        event?.post(tap: .cghidEventTap)
      }
      if pause > 0 { usleep(pause) }
    }
  }
}
