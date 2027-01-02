import EngineLibrary
import Foundation
import Testing

@Suite(.timeLimit(.minutes(1)))
struct EngineTests {
  @Test func createsAnEngineOfTheVersionInTheHeader() throws {
    _ = try Engine(start: Document.start())

    #expect(Engine.version == 1)
  }

  @Test func refusesHalfAMessage() {
    #expect(throws: EngineError.status(2)) { try Engine(start: Data("{".utf8)) }
  }

  @Test func childProcessesStillEndNormally() throws {
    let engine = try Engine(start: Document.start())

    try withExtendedLifetime(engine) {
      let process = try Process.run(URL(filePath: "/usr/bin/false"), arguments: [])
      process.waitUntilExit()

      #expect(process.terminationReason == .exit)
      #expect(process.terminationStatus == 1)
    }
  }

  @Test func terminationSignalStillEndsAProgramWithAnEngine() throws {
    let input = Pipe()
    let output = Pipe()
    let process = Process()
    process.executableURL = URL(filePath: #filePath)
      .appending(path: "../../../.build/debug/TypingChecks").standardizedFileURL
    process.arguments = ["engine"]
    process.standardInput = input
    process.standardOutput = output
    try process.run()
    try input.fileHandleForWriting.write(contentsOf: Document.start())
    try input.fileHandleForWriting.close()
    let ready = try output.fileHandleForReading.read(upToCount: 6)
    #expect(ready == Data("ready\n".utf8))

    process.terminate()
    process.waitUntilExit()

    #expect(process.terminationReason == .uncaughtSignal)
    #expect(process.terminationStatus == SIGTERM)
  }
}
