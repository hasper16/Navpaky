import Darwin
import Foundation
import Synchronization

/// Ends the process when it keeps the keyboard, so that the keyboard works again (design D3a).
///
/// A thread of its own ends the process when a key is held too long; it takes no lock and waits for
/// nobody. It also gives a second process, the guard, a sign of life. The guard kills this process
/// when the signs stop, because then the thread stands still too.
final class Watchdog: Sendable {
  /// The argument that makes a program the guard of the one that started it.
  static let guardArgument = "--guard"

  /// The longest time a key is held, in microseconds.
  static let limit: Int64 = 1_000_000

  /// The longest time without a sign of life, in milliseconds.
  private static let guardLimit: Int32 = 3_000

  private static let period: useconds_t = 100_000

  private let isStopped = Atomic<Bool>(false)

  /// Watches the tap of `link` until `stop` is called, and starts `guardProgram` as the guard.
  func start(link: TapLink, guardProgram: URL) throws {
    let signs = try Self.startGuard(guardProgram)
    let thread = Thread {
      // The guard ends when the pipe is closed, also by the end of this process.
      defer { close(signs) }
      while !self.isStopped.load(ordering: .relaxed) {
        usleep(Self.period)
        let since = link.heldSince.load(ordering: .acquiring)
        // Nothing is cleaned up: a hung part could stop that too.
        if since != 0, Clock.now - since > Self.limit { _exit(EX_SOFTWARE) }
        var sign: UInt8 = 0
        // Unsafe: the C function reads the one byte during the call.
        _ = write(signs, &sign, 1)
      }
    }
    thread.qualityOfService = .userInteractive
    thread.start()
  }

  /// Stops watching.
  func stop() {
    isStopped.store(true, ordering: .relaxed)
  }

  /// Runs as the guard: kills the program that started it when its signs of life stop.
  static func runGuard() -> Never {
    let parent = getppid()
    var input = pollfd(fd: STDIN_FILENO, events: Int16(POLLIN), revents: 0)
    while true {
      // Unsafe: both C functions use the variables only during the call.
      let count = poll(&input, 1, guardLimit)
      if count < 0, errno == EINTR { continue }
      guard count > 0 else { break }
      var sign: UInt8 = 0
      guard read(STDIN_FILENO, &sign, 1) > 0 else { exit(EX_OK) }
    }
    // Another parent means that the program has ended already.
    if getppid() == parent { kill(parent, SIGKILL) }
    exit(EX_OK)
  }

  /// Starts the guard and returns the descriptor that takes the signs of life.
  private static func startGuard(_ program: URL) throws -> Int32 {
    let pipe = Pipe()
    let process = Process()
    process.executableURL = program
    process.arguments = [guardArgument]
    process.standardInput = pipe
    process.standardOutput = FileHandle.nullDevice
    process.standardError = FileHandle.nullDevice
    try process.run()
    let signs = dup(pipe.fileHandleForWriting.fileDescriptor)
    // A guard that has ended or hangs must neither end nor stop this process.
    _ = fcntl(signs, F_SETNOSIGPIPE, 1)
    _ = fcntl(signs, F_SETFL, O_NONBLOCK)
    return signs
  }
}

/// Makes this process the guard, and does not return, when a program started it as one.
///
/// Call it first in each program that uses `TypingProgram`.
public func runAsGuardIfAsked() {
  if CommandLine.arguments.dropFirst().first == Watchdog.guardArgument { Watchdog.runGuard() }
}
