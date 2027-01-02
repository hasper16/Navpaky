import Carbon
import EngineLibrary

/// Translates macOS key numbers to the positions of `docs/engine-library.md`.
public struct KeyPositions: Sendable {
  private static let printable: [Int: UInt16] = [
    kVK_ANSI_Grave: 41, kVK_ANSI_1: 2, kVK_ANSI_2: 3, kVK_ANSI_3: 4, kVK_ANSI_4: 5, kVK_ANSI_5: 6,
    kVK_ANSI_6: 7, kVK_ANSI_7: 8, kVK_ANSI_8: 9, kVK_ANSI_9: 10, kVK_ANSI_0: 11,
    kVK_ANSI_Minus: 12, kVK_ANSI_Equal: 13, kVK_ANSI_Q: 16, kVK_ANSI_W: 17, kVK_ANSI_E: 18,
    kVK_ANSI_R: 19, kVK_ANSI_T: 20, kVK_ANSI_Y: 21, kVK_ANSI_U: 22, kVK_ANSI_I: 23,
    kVK_ANSI_O: 24, kVK_ANSI_P: 25, kVK_ANSI_LeftBracket: 26, kVK_ANSI_RightBracket: 27,
    kVK_ANSI_A: 30, kVK_ANSI_S: 31, kVK_ANSI_D: 32, kVK_ANSI_F: 33, kVK_ANSI_G: 34,
    kVK_ANSI_H: 35, kVK_ANSI_J: 36, kVK_ANSI_K: 37, kVK_ANSI_L: 38, kVK_ANSI_Semicolon: 39,
    kVK_ANSI_Quote: 40, kVK_ANSI_Backslash: 43, kVK_ANSI_Z: 44, kVK_ANSI_X: 45, kVK_ANSI_C: 46,
    kVK_ANSI_V: 47, kVK_ANSI_B: 48, kVK_ANSI_N: 49, kVK_ANSI_M: 50, kVK_ANSI_Comma: 51,
    kVK_ANSI_Period: 52, kVK_ANSI_Slash: 53, kVK_ISO_Section: 86,
  ]

  private static let others: [Int: UInt16] = [
    kVK_Delete: 14, kVK_Tab: 15, kVK_Return: 28, kVK_Space: 57,
  ]

  private static let keypad: Set<Int> = [
    kVK_ANSI_Keypad0, kVK_ANSI_Keypad1, kVK_ANSI_Keypad2, kVK_ANSI_Keypad3, kVK_ANSI_Keypad4,
    kVK_ANSI_Keypad5, kVK_ANSI_Keypad6, kVK_ANSI_Keypad7, kVK_ANSI_Keypad8, kVK_ANSI_Keypad9,
    kVK_ANSI_KeypadDecimal, kVK_ANSI_KeypadDivide, kVK_ANSI_KeypadMultiply, kVK_ANSI_KeypadMinus,
    kVK_ANSI_KeypadPlus, kVK_ANSI_KeypadEquals,
  ]

  private let isISO: Bool

  /// Creates the table for an ISO keyboard, which has a key left of Z, or for any other one.
  public init(isISO: Bool) {
    self.isISO = isISO
  }

  /// The 48 keys that can type a character of their own in some Layout.
  public var printableKeys: [(keyCode: UInt16, scanCode: UInt16)] {
    Self.printable.keys.sorted().map { (UInt16($0), scanCode(of: UInt16($0))) }
  }

  /// Returns what a key does.
  public static func kind(of keyCode: UInt16) -> KeyKind {
    let key = Int(keyCode)
    return switch key {
    case kVK_Space: .space
    case kVK_Return, kVK_ANSI_KeypadEnter: .enter
    case kVK_Tab: .tab
    case kVK_Delete: .backspace
    case kVK_LeftArrow, kVK_RightArrow, kVK_UpArrow, kVK_DownArrow, kVK_Home, kVK_End, kVK_PageUp,
      kVK_PageDown, kVK_ForwardDelete, kVK_Escape:
      .navigation
    case kVK_Shift, kVK_RightShift, kVK_Control, kVK_RightControl, kVK_Option, kVK_RightOption,
      kVK_Command, kVK_RightCommand:
      .modifier
    default: printable[key] != nil || keypad.contains(key) ? .character : .other
    }
  }

  /// Returns the number of a key's position in scan code set 1, or 0 for keys outside the table.
  public func scanCode(of keyCode: UInt16) -> UInt16 {
    // macOS gives these two keys each other's number on an ISO keyboard.
    let key =
      switch Int(keyCode) {
      case kVK_ISO_Section where isISO: kVK_ANSI_Grave
      case kVK_ANSI_Grave where isISO: kVK_ISO_Section
      default: Int(keyCode)
      }
    return Self.printable[key] ?? Self.others[key] ?? 0
  }
}
