import Darwin

/// The one clock of all events.
enum Clock {
  /// Microseconds since the Mac started, without the time it slept.
  static var now: Int64 { Int64(clock_gettime_nsec_np(CLOCK_UPTIME_RAW) / 1000) }
}
