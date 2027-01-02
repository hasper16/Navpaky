import CNavpakyEngine
import Foundation

/// Why the engine library could not be used.
///
/// It carries numbers only, because messages and answers hold typed text.
public enum EngineError: Error, Equatable {
  /// The library was built for another version of the interface.
  case wrongVersion

  /// A status other than 0, as listed in `navpaky_engine.h`.
  case status(Int32)

  /// A message could not be written, or an answer could not be read.
  case unreadable
}

/// One engine of the library; used from one thread only, never from a keyboard callback.
public final class Engine {
  /// The version of the interface that the loaded library has.
  public static var version: Int32 { navpaky_engine_version() }

  private let number: UInt64

  /// Creates an engine.
  public init(start: StartMessage) throws(EngineError) {
    guard Self.version == NAVPAKY_ENGINE_VERSION else { throw .wrongVersion }
    let message = try Self.write(start)
    var number: UInt64 = 0
    // Unsafe: the C interface takes a pointer; the library copies the text before it returns.
    let status = message.withUnsafeBytes { bytes in
      navpaky_engine_create(
        bytes.assumingMemoryBound(to: UInt8.self).baseAddress, Int32(bytes.count), &number)
    }
    guard status == NAVPAKY_ENGINE_OK else { throw .status(status) }
    self.number = number
  }

  deinit {
    navpaky_engine_destroy(number)
  }

  /// Gives the engine an event that happened at `time`, in microseconds, and returns what to do.
  public func handle(_ event: Event, at time: Int64) throws(EngineError) -> Answer {
    let message = try Self.write(EventMessage(time: time, event: event))
    // Unsafe: the library returns a pointer to its own memory, which is copied and given back.
    var answer: UnsafeMutablePointer<UInt8>?
    var length: Int32 = 0
    let status = message.withUnsafeBytes { bytes in
      navpaky_engine_handle(
        number, bytes.assumingMemoryBound(to: UInt8.self).baseAddress, Int32(bytes.count), &answer,
        &length)
    }
    defer { navpaky_engine_free(answer) }
    guard status == NAVPAKY_ENGINE_OK, let answer else { throw .status(status) }
    do {
      return try JSONDecoder().decode(Answer.self, from: Data(bytes: answer, count: Int(length)))
    } catch {
      throw .unreadable
    }
  }

  private static func write(_ message: some Encodable) throws(EngineError) -> Data {
    do {
      return try JSONEncoder().encode(message)
    } catch {
      throw .unreadable
    }
  }
}
