import Carbon
import EngineLibrary
import Foundation

/// Reads what the printable keys of a Layout type, with `UCKeyTranslate`.
struct KeyMapReader {
  /// What one key types with some modifiers. For a dead key `text` is its accent and `state` what
  /// `UCKeyTranslate` needs with the next key.
  private struct Typed: Equatable {
    var text: String
    var state: UInt32 = 0

    var isDead: Bool { state != 0 }
  }

  /// What a key types with or without Option. The Caps Lock texts are there only when `capsLock`
  /// does not describe them.
  private struct Layer {
    let normal: Typed
    let shifted: Typed
    let capsLock: Bool
    let capsLocked: String?
    let capsLockedShifted: String?
  }

  // `UCKeyTranslate` takes the Carbon modifiers shifted by eight bits.
  private static let shift = UInt32(shiftKey >> 8)
  private static let capsLock = UInt32(alphaLock >> 8)
  private static let option = UInt32(optionKey >> 8)

  /// The data of `kTISPropertyUnicodeKeyLayoutData`.
  let layoutData: Data

  let keyboardType: UInt32
  let positions: KeyPositions

  /// Returns the 48 printable keys and what the dead keys among them combine to.
  func read() -> (keys: [KeyMapEntry], deadKeys: [DeadKey]) {
    var keys: [KeyMapEntry] = []
    var dead: [Typed] = []
    for (keyCode, scanCode) in positions.printableKeys {
      let plain = layer(of: keyCode, with: 0)
      let altGr = layer(of: keyCode, with: Self.option)
      dead += [plain.normal, plain.shifted, altGr.normal, altGr.shifted].filter(\.isDead)
      keys.append(
        KeyMapEntry(
          scanCode: scanCode,
          normal: plain.normal.text,
          shifted: plain.shifted.text,
          capsLock: plain.capsLock,
          deadNormal: plain.normal.isDead,
          deadShifted: plain.shifted.isDead,
          altGr: altGr.normal.text.isEmpty ? nil : altGr.normal.text,
          shiftedAltGr: altGr.shifted.text.isEmpty ? nil : altGr.shifted.text,
          capsLockAltGr: altGr.capsLock,
          deadAltGr: altGr.normal.isDead,
          deadShiftedAltGr: altGr.shifted.isDead,
          capsLocked: plain.capsLocked,
          capsLockedShifted: plain.capsLockedShifted,
          capsLockedAltGr: altGr.capsLocked,
          capsLockedShiftedAltGr: altGr.capsLockedShifted))
    }
    return (keys, combinations(of: dead))
  }

  private func layer(of keyCode: UInt16, with modifiers: UInt32) -> Layer {
    let normal = typed(by: keyCode, with: modifiers)
    let shifted = typed(by: keyCode, with: modifiers | Self.shift)
    let locked = typed(by: keyCode, with: modifiers | Self.capsLock)
    let lockedShifted = typed(by: keyCode, with: modifiers | Self.capsLock | Self.shift)
    let swaps = locked.text == shifted.text && locked.text != normal.text
    let (expected, expectedShifted) = swaps ? (shifted, normal) : (normal, shifted)
    return Layer(
      normal: normal,
      shifted: shifted,
      capsLock: swaps,
      capsLocked: locked == expected ? nil : locked.text,
      capsLockedShifted: lockedShifted == expectedShifted ? nil : lockedShifted.text)
  }

  private func typed(by keyCode: UInt16, with modifiers: UInt32) -> Typed {
    var state: UInt32 = 0
    let text = translate(keyCode, modifiers, &state)
    guard state != 0 else { return Typed(text: text) }
    var accentState = state
    return Typed(text: translate(UInt16(kVK_Space), 0, &accentState), state: state)
  }

  /// Returns what each dead key gives with Space and with every character of the Layout. Pairs that
  /// only type both characters are left out, and a second dead key gives an empty text.
  private func combinations(of deadKeys: [Typed]) -> [DeadKey] {
    var accents: Set<String> = []
    return deadKeys.filter { accents.insert($0.text).inserted }.map { deadKey in
      var combinations = [" ": deadKey.text]
      for (keyCode, _) in positions.printableKeys {
        for modifiers in [0, Self.shift] {
          let next = typed(by: keyCode, with: modifiers).text
          var state = deadKey.state
          let text = translate(keyCode, modifiers, &state)
          if !next.isEmpty, text != deadKey.text + next {
            combinations[next] = state == 0 ? text : ""
          }
        }
      }
      return DeadKey(accent: deadKey.text, combinations: combinations)
    }
  }

  private func translate(_ keyCode: UInt16, _ modifiers: UInt32, _ state: inout UInt32) -> String {
    var characters = [UniChar](repeating: 0, count: 8)
    var length = 0
    // Unsafe: the C function reads the Layout's table through a pointer; the data outlives the call.
    let status = layoutData.withUnsafeBytes { bytes in
      UCKeyTranslate(
        bytes.assumingMemoryBound(to: UCKeyboardLayout.self).baseAddress, keyCode,
        UInt16(kUCKeyActionDown), modifiers, keyboardType, 0, &state, characters.count, &length,
        &characters)
    }
    guard status == noErr else { return "" }
    // Some keys give control characters, which are no text.
    return String(decoding: characters.prefix(length), as: UTF16.self)
      .filter { $0.unicodeScalars.allSatisfy { $0.properties.generalCategory != .control } }
  }
}
