import Dispatch
import Synchronization

/// What the tap thread, the worker and the watchdog share.
///
/// Each value has one writer.
final class TapLink: Sendable {
  /// Written by the tap thread, read by the worker.
  let keys = KeyRing(capacity: 1024)

  /// Counts the keys in `keys`, so that the worker can wait for them.
  let arrived = DispatchSemaphore(value: 0)

  /// The Trigger Keys to hold, as `HeldTriggerKeys.rawValue`.
  ///
  /// Written by the worker.
  let heldTriggerKeys = Atomic<UInt64>(0)

  /// When the key that the tap waits for was held, or 0.
  ///
  /// Written by the tap thread.
  let heldSince = Atomic<Int64>(0)

  /// The sequence number of the last key or click that reached an application; it may have moved
  /// the focus.
  ///
  /// Written by the tap thread.
  let lastPassed = Atomic<Int>(0)

  /// How often another application became active.
  ///
  /// Written by the main thread.
  let activations = Atomic<Int>(0)
}
