import CoreGraphics
import EngineLibrary

/// Decides on the tap thread which keys are kept from the application.
///
/// A held key goes to the worker, which posts it again. Until the last held one comes back through
/// the tap every other key waits behind it, so none overtakes another.
struct HoldGate {
  private static let shortcut: CGEventFlags = [.maskCommand, .maskControl, .maskAlternate]

  private var lastHeld: Int?
  private var lastWasCharacter = false

  /// Whether a held key has not come back yet.
  var isHolding: Bool { lastHeld != nil }

  /// Returns whether to hold a key of the user.
  mutating func holds(_ key: TappedKey, sequence: Int, triggers: HeldTriggerKeys) -> Bool {
    let kind = KeyPositions.kind(of: key.keyCode)
    let isShortcut = !key.flags.isDisjoint(with: Self.shortcut)
    let endsWord =
      key.phase == .down && lastWasCharacter && !isShortcut && triggers.includes(kind)
    if key.phase == .down {
      // Option types letters in many Layouts; the other two make a shortcut.
      lastWasCharacter =
        kind == .character && key.flags.isDisjoint(with: [.maskCommand, .maskControl])
    }
    guard isHolding || endsWord else { return false }
    lastHeld = sequence
    return true
  }

  /// Notes that a held key, posted by the worker, came back through the tap.
  mutating func ownKeyPassed(sequence: Int) {
    if sequence == lastHeld { lastHeld = nil }
  }

  /// Forgets the held keys after macOS turned the tap off: they may not come back.
  mutating func reset() {
    lastHeld = nil
    lastWasCharacter = false
  }
}
