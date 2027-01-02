/// The mark in `eventSourceUserData` that tells the events of this program from the user's.
enum OwnMark {
  /// "NAVP" in ASCII, in the upper half of the field.
  private static let program: Int64 = 0x4E41_5650 << 32

  /// Marks an event that stands for the held key `sequence`, or for none.
  static func mark(sequence: Int = 0) -> Int64 {
    program | Int64(UInt32(truncatingIfNeeded: sequence))
  }

  /// Returns the sequence number in a mark of this program, 0 for none, or `nil` for the event of
  /// another program or the user.
  static func sequence(of mark: Int64) -> Int? {
    guard mark & ~0xFFFF_FFFF == program else { return nil }
    return Int(mark & 0xFFFF_FFFF)
  }
}
