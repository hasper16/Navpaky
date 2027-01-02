// Programs that the tests start as separate processes. They print no typed text.

import EngineLibrary
import Foundation

switch CommandLine.arguments.dropFirst().first {
case "engine":
  let engine = try Engine(start: FileHandle.standardInput.readDataToEndOfFile())
  FileHandle.standardOutput.write(Data("ready\n".utf8))
  // Returns when a signal was handled, so the process would then end with status 0.
  withExtendedLifetime(engine) { _ = pause() }
default:
  exit(64)
}
