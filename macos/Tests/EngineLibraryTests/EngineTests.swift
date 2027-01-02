import EngineLibrary
import Foundation
import Testing

@Suite(.timeLimit(.minutes(1)))
struct EngineTests {
  @Test func createsAnEngineOfTheVersionInTheHeader() throws {
    _ = try Engine(start: StartMessage())

    #expect(Engine.version == 1)
  }

  @Test func refusesAnEventWithANegativeTime() throws {
    let engine = try Engine(start: StartMessage())

    #expect(throws: EngineError.status(2)) { try engine.handle(.timePassed, at: -1) }
  }

  @Test func answersAnEvent() throws {
    let engine = try Engine(start: StartMessage())

    let isEmpty = try engine.handle(.mouseClick, at: 1).actions.isEmpty

    #expect(isEmpty)
  }

  @Test func childProcessesStillEndNormally() throws {
    let engine = try Engine(start: StartMessage())

    try withExtendedLifetime(engine) {
      let process = try Process.run(URL(filePath: "/usr/bin/false"), arguments: [])
      process.waitUntilExit()

      #expect(process.terminationReason == .exit)
      #expect(process.terminationStatus == 1)
    }
  }

  @Test func terminationSignalStillEndsAProgramWithAnEngine() throws {
    let output = Pipe()
    let process = Process()
    process.executableURL =
      URL(filePath: #filePath)
      .appending(path: "../../../.build/debug/TypingChecks").standardizedFileURL
    process.arguments = ["engine"]
    process.standardOutput = output
    try process.run()
    let ready = try output.fileHandleForReading.read(upToCount: 6)
    #expect(ready == Data("ready\n".utf8))

    process.terminate()
    process.waitUntilExit()

    #expect(process.terminationReason == .uncaughtSignal)
    #expect(process.terminationStatus == SIGTERM)
  }
}
