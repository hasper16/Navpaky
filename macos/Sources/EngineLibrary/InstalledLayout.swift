/// A Layout of the user with its Key Map.
public struct InstalledLayout: Encodable, Equatable, Sendable {
  /// The name of the Layout, unique among the installed ones.
  public let id: String

  /// The two-letter code of the Layout's Language, or `nil` when the engine does not know it.
  public let language: String?

  /// The keys, or `nil` for an input method, which takes part in Layout Switches only.
  public let keys: [KeyMapEntry]?

  /// What the dead keys combine to.
  public let deadKeys: [DeadKey]?

  /// Creates a Layout; without Language and keys it takes part in Layout Switches only.
  public init(
    id: String, language: String? = nil, keys: [KeyMapEntry]? = nil, deadKeys: [DeadKey]? = nil
  ) {
    self.id = id
    self.language = language
    self.keys = keys
    self.deadKeys = deadKeys
  }
}

/// What one key types without and with Shift, Option and Caps Lock.
public struct KeyMapEntry: Encodable, Equatable, Sendable {
  /// The position of the key as a number of scan code set 1.
  public let scanCode: UInt16

  /// The text without modifiers.
  public let normal: String

  /// The text with Shift.
  public let shifted: String

  /// Whether Caps Lock swaps the two texts.
  public let capsLock: Bool

  /// Whether `normal` is the accent of a dead key.
  public let deadNormal: Bool

  /// Whether `shifted` is the accent of a dead key.
  public let deadShifted: Bool

  /// The text with Option, if any.
  public let altGr: String?

  /// The text with Shift and Option, if any.
  public let shiftedAltGr: String?

  /// Whether Caps Lock swaps the two texts with Option.
  public let capsLockAltGr: Bool

  /// Whether `altGr` is the accent of a dead key.
  public let deadAltGr: Bool

  /// Whether `shiftedAltGr` is the accent of a dead key.
  public let deadShiftedAltGr: Bool

  /// The text with Caps Lock when `capsLock` does not describe it.
  public let capsLocked: String?

  /// The text with Caps Lock and Shift when `capsLock` does not describe it.
  public let capsLockedShifted: String?

  /// The text with Caps Lock and Option when `capsLockAltGr` does not describe it.
  public let capsLockedAltGr: String?

  /// The text with Caps Lock, Shift and Option when `capsLockAltGr` does not describe it.
  public let capsLockedShiftedAltGr: String?

  /// Creates a key; what is left out is not typed.
  public init(
    scanCode: UInt16, normal: String, shifted: String, capsLock: Bool = false,
    deadNormal: Bool = false, deadShifted: Bool = false, altGr: String? = nil,
    shiftedAltGr: String? = nil, capsLockAltGr: Bool = false, deadAltGr: Bool = false,
    deadShiftedAltGr: Bool = false, capsLocked: String? = nil, capsLockedShifted: String? = nil,
    capsLockedAltGr: String? = nil, capsLockedShiftedAltGr: String? = nil
  ) {
    self.scanCode = scanCode
    self.normal = normal
    self.shifted = shifted
    self.capsLock = capsLock
    self.deadNormal = deadNormal
    self.deadShifted = deadShifted
    self.altGr = altGr
    self.shiftedAltGr = shiftedAltGr
    self.capsLockAltGr = capsLockAltGr
    self.deadAltGr = deadAltGr
    self.deadShiftedAltGr = deadShiftedAltGr
    self.capsLocked = capsLocked
    self.capsLockedShifted = capsLockedShifted
    self.capsLockedAltGr = capsLockedAltGr
    self.capsLockedShiftedAltGr = capsLockedShiftedAltGr
  }
}

/// What a dead key gives with the character typed after it.
public struct DeadKey: Encodable, Equatable, Sendable {
  /// The accent the dead key stands for.
  public let accent: String

  /// The text each next character gives.
  public let combinations: [String: String]

  /// Creates a dead key.
  public init(accent: String, combinations: [String: String]) {
    self.accent = accent
    self.combinations = combinations
  }
}
