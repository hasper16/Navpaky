import Carbon
import CoreGraphics

/// Posts keys that carry the mark of this program.
struct KeyTyper {
  /// Posts a held key again, as the user pressed it.
  func post(_ key: TappedKey, sequence: Int) {
    let event = CGEvent(
      keyboardEventSource: nil, virtualKey: key.keyCode, keyDown: key.phase != .up)
    if key.phase == .modifiers { event?.type = .flagsChanged }
    event?.flags = key.flags
    event?.setIntegerValueField(.keyboardEventAutorepeat, value: key.isRepeat ? 1 : 0)
    post(event, mark: OwnMark.mark(sequence: sequence))
  }

  /// Presses Backspace `count` times.
  func erase(_ count: Int) {
    for _ in 0..<count { press(UInt16(kVK_Delete)) }
  }

  /// Types a text one character at a time, whatever the Layout is.
  func type(_ text: String) {
    for character in text { press(0, text: Array(character.utf16)) }
  }

  private func press(_ keyCode: UInt16, text: [UniChar]? = nil) {
    for isDown in [true, false] {
      let event = CGEvent(keyboardEventSource: nil, virtualKey: keyCode, keyDown: isDown)
      // The user may still hold Shift, which must not change these keys.
      event?.flags = []
      if let text { event?.keyboardSetUnicodeString(stringLength: text.count, unicodeString: text) }
      post(event, mark: OwnMark.mark())
    }
  }

  private func post(_ event: CGEvent?, mark: Int64) {
    event?.setIntegerValueField(.eventSourceUserData, value: mark)
    event?.post(tap: .cgSessionEventTap)
  }
}
