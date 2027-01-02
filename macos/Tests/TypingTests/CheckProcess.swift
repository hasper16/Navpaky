import Foundation
import Testing

/// A `TypingChecks` process.
///
/// Call `end` when it is no longer needed.
@MainActor
final class CheckProcess {
  /// The file of `TypingChecks`.
  static let program = URL(filePath: #filePath)
    .appending(path: "../../../.build/debug/TypingChecks").standardizedFileURL

  /// Everything the process printed so far.
  private(set) var output: [String] = []

  private let process = Process()
  private let input = Pipe()
  private let pipe = Pipe()

  init(_ arguments: String...) throws {
    process.executableURL = Self.program
    process.arguments = arguments
    process.standardInput = input
    process.standardOutput = pipe
    process.standardError = pipe
    try process.run()
  }

  var isRunning: Bool { process.isRunning }

  var exitStatus: Int32 { process.terminationStatus }

  func send(_ signal: Int32) {
    if process.isRunning { kill(process.processIdentifier, signal) }
  }

  /// Returns the resident memory of the process in kilobytes, as `ps` tells it.
  func residentMemory() throws -> String {
    let ps = Process()
    let output = Pipe()
    ps.executableURL = URL(filePath: "/bin/ps")
    ps.arguments = ["-o", "rss=", "-p", "\(process.processIdentifier)"]
    ps.standardOutput = output
    try ps.run()
    let data = try output.fileHandleForReading.readToEnd() ?? Data()
    return String(decoding: data, as: UTF8.self).trimmingCharacters(in: .whitespacesAndNewlines)
  }

  /// Sends a command and returns the line that answers it.
  func ask(_ command: String) throws -> String {
    try input.fileHandleForWriting.write(contentsOf: Data("\(command)\n".utf8))
    return try readLine()
  }

  /// Returns the next line, and waits for it.
  @discardableResult
  func readLine() throws -> String {
    var line = Data()
    while let byte = try pipe.fileHandleForReading.read(upToCount: 1), byte != Data("\n".utf8) {
      line += byte
    }
    output.append(String(decoding: line, as: UTF8.self))
    return output[output.count - 1]
  }

  /// Ends the process, also a stopped one, and returns everything it printed.
  @discardableResult
  func end() throws -> [String] {
    send(SIGKILL)
    process.waitUntilExit()
    let rest = try pipe.fileHandleForReading.readToEnd() ?? Data()
    output += String(decoding: rest, as: UTF8.self).split(separator: "\n").map(String.init)
    return output
  }
}

extension CheckProcess {
  /// Starts a window and waits until one of its fields has the keyboard.
  static func window(focus field: String, canBeSlow: Bool = false) async throws -> CheckProcess {
    let window = try CheckProcess("window", canBeSlow ? "--slow" : "")
    var answer = ""
    for _ in 0..<50 {
      answer = try window.ask("focus \(field)")
      if answer == "ok" { return window }
      try await Task.sleep(for: .milliseconds(200))
    }
    try window.end()
    try #require(answer == "ok", "The window did not get the keyboard")
    return window
  }

  /// Expects a field to hold exactly a text, and waits for it up to five seconds.
  ///
  /// A failure says where the texts differ, without the texts.
  func expect(
    _ field: String, toHold expected: String, sourceLocation: SourceLocation = #_sourceLocation
  ) async throws {
    var answer = ""
    for _ in 0..<50 {
      answer = try ask("compare \(field) \(expected)")
      if answer == "same" { break }
      try await Task.sleep(for: .milliseconds(100))
    }
    #expect(answer == "same", sourceLocation: sourceLocation)
  }
}
