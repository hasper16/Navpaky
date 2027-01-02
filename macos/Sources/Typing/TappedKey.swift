import CoreGraphics
import EngineLibrary

/// The Trigger Keys that the engine wants to keep from the application.
struct HeldTriggerKeys: OptionSet, Sendable {
  static let space = HeldTriggerKeys(rawValue: 1)
  static let enter = HeldTriggerKeys(rawValue: 2)
  static let tab = HeldTriggerKeys(rawValue: 4)

  let rawValue: UInt64

  init(rawValue: UInt64) {
    self.rawValue = rawValue
  }

  init(_ keys: [TriggerKey]) {
    self = keys.reduce(into: []) { all, key in
      switch key {
      case .space: all.insert(.space)
      case .enter: all.insert(.enter)
      case .tab: all.insert(.tab)
      }
    }
  }

  /// Returns whether keys of this kind are among them.
  func includes(_ kind: KeyKind) -> Bool {
    switch kind {
    case .space: contains(.space)
    case .enter: contains(.enter)
    case .tab: contains(.tab)
    default: false
    }
  }
}

/// What the event tap copies from an event of macOS.
struct TappedKey: Equatable, Sendable {
  enum Phase: UInt64 {
    case down
    case up
    case modifiers
    case click

    /// macOS turned the tap off, so keys may have been missed.
    case lost
  }

  private static let heldBit: UInt64 = 1 << 60
  private static let repeatBit: UInt64 = 1 << 61

  var phase: Phase
  var keyCode: UInt16 = 0
  var flags: CGEventFlags = []

  /// Microseconds of the clock that `Clock.now` reads.
  var time: Int64

  var isRepeat = false
  var isHeld = false

  /// Everything but the time in one number.
  ///
  /// The flags of macOS fit into 32 bits.
  var packed: UInt64 {
    var packed = UInt64(UInt32(truncatingIfNeeded: flags.rawValue))
    packed |= UInt64(keyCode) << 32
    packed |= phase.rawValue << 48
    if isHeld { packed |= Self.heldBit }
    if isRepeat { packed |= Self.repeatBit }
    return packed
  }

  init(
    phase: Phase, keyCode: UInt16 = 0, flags: CGEventFlags = [], time: Int64,
    isRepeat: Bool = false
  ) {
    self.phase = phase
    self.keyCode = keyCode
    self.flags = CGEventFlags(rawValue: UInt64(UInt32(truncatingIfNeeded: flags.rawValue)))
    self.time = time
    self.isRepeat = isRepeat
  }

  init(packed: UInt64, time: Int64) {
    self.init(
      phase: Phase(rawValue: packed >> 48 & 0xF) ?? .lost,
      keyCode: UInt16(truncatingIfNeeded: packed >> 32),
      flags: CGEventFlags(rawValue: packed & 0xFFFF_FFFF),
      time: time,
      isRepeat: packed & Self.repeatBit != 0)
    isHeld = packed & Self.heldBit != 0
  }
}
