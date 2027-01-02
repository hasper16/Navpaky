import Dispatch
import EngineLibrary
import Synchronization

/// Carries events other than keys from the main thread to the worker.
final class Mailbox: Sendable {
  private let events = Mutex<[(time: Int64, event: Event)]>([])
  private let arrived: DispatchSemaphore

  /// Creates a mailbox that wakes the worker with `arrived`.
  init(arrived: DispatchSemaphore) {
    self.arrived = arrived
  }

  func send(_ event: Event) {
    let time = Clock.now
    events.withLock { $0.append((time, event)) }
    arrived.signal()
  }

  /// Takes all events, oldest first.
  func take() -> [(time: Int64, event: Event)] {
    events.withLock { events in
      defer { events = [] }
      return events
    }
  }
}
