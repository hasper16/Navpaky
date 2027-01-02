import Synchronization

/// A queue of keys from the event tap to the worker, without locks and without allocation.
///
/// The tap thread alone writes the slots, `written` and `cleared`; the worker alone writes `read`.
final class KeyRing: Sendable {
  final class Slot: Sendable {
    let packed = Atomic<UInt64>(0)
    let time = Atomic<Int64>(0)
  }

  /// Internal for the test that read keys do not stay here.
  let slots: [Slot]
  private let written = Atomic<Int>(0)
  private let read = Atomic<Int>(0)
  private let cleared = Atomic<Int>(0)

  init(capacity: Int) {
    slots = (0..<capacity).map { _ in Slot() }
  }

  /// The number that the next key will get; for the tap thread.
  var nextSequence: Int { written.load(ordering: .relaxed) + 1 }

  /// Adds a key on the tap thread and returns its sequence number, which starts at 1, or `nil` when
  /// the queue is full.
  func push(_ key: TappedKey) -> Int? {
    let index = written.load(ordering: .relaxed)
    let taken = read.load(ordering: .acquiring)
    guard index - taken < slots.count else { return nil }
    // A read key may belong to a password, so it does not stay in memory.
    for old in cleared.load(ordering: .relaxed)..<taken {
      slots[old % slots.count].packed.store(0, ordering: .relaxed)
    }
    cleared.store(taken, ordering: .relaxed)
    let slot = slots[index % slots.count]
    slot.packed.store(key.packed, ordering: .relaxed)
    slot.time.store(key.time, ordering: .relaxed)
    written.store(index + 1, ordering: .releasing)
    return index + 1
  }

  /// Whether no key waits; for the worker thread.
  var isEmpty: Bool { read.load(ordering: .relaxed) == written.load(ordering: .acquiring) }

  /// Takes the oldest key on the worker thread.
  func pop() -> (sequence: Int, key: TappedKey)? {
    let index = read.load(ordering: .relaxed)
    guard index < written.load(ordering: .acquiring) else { return nil }
    let slot = slots[index % slots.count]
    let key = TappedKey(
      packed: slot.packed.load(ordering: .relaxed), time: slot.time.load(ordering: .relaxed))
    read.store(index + 1, ordering: .releasing)
    return (index + 1, key)
  }
}
