import Darwin
import Foundation
import Synchronization

/// Ends the process when a key is held too long, so that the keyboard works again (design D3a).
///
/// It runs on a thread of its own, takes no lock and waits for nobody.
final class Watchdog: Sendable {
  /// The longest time a key is held, in microseconds.
  static let limit: Int64 = 1_000_000

  private static let period: useconds_t = 100_000

  private let isStopped = Atomic<Bool>(false)

  /// Watches the tap of `link` until `stop` is called.
  func start(link: TapLink) {
    let thread = Thread {
      while !self.isStopped.load(ordering: .relaxed) {
        usleep(Self.period)
        let since = link.heldSince.load(ordering: .acquiring)
        // Nothing is cleaned up: a hung part could stop that too.
        if since != 0, Clock.now - since > Self.limit { _exit(EX_SOFTWARE) }
      }
    }
    thread.qualityOfService = .userInteractive
    thread.start()
  }

  /// Stops watching.
  func stop() {
    isStopped.store(true, ordering: .relaxed)
  }
}
