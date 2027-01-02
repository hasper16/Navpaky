import CNavpakyEngine
import Foundation

/// Why the engine library refused a call.
public enum EngineError: Error, Equatable {
  /// The library was built for another version of the interface.
  case wrongVersion

  /// A status other than 0, as listed in `navpaky_engine.h`.
  case status(Int32)
}

/// One engine of the library; used from one thread only, never from a keyboard callback.
///
/// Errors carry numbers only, because messages and answers hold typed text.
public final class Engine {
  /// The version of the interface that the loaded library has.
  public static var version: Int32 { navpaky_engine_version() }

  private let number: UInt64

  /// Creates an engine from a start message.
  public init(start: Data) throws(EngineError) {
    guard Self.version == NAVPAKY_ENGINE_VERSION else { throw .wrongVersion }
    var number: UInt64 = 0
    // Unsafe: the C interface takes a pointer; the library copies the text before it returns.
    let status = start.withUnsafeBytes { bytes in
      navpaky_engine_create(
        bytes.assumingMemoryBound(to: UInt8.self).baseAddress, Int32(bytes.count), &number)
    }
    guard status == NAVPAKY_ENGINE_OK else { throw .status(status) }
    self.number = number
  }

  deinit {
    navpaky_engine_destroy(number)
  }
}
