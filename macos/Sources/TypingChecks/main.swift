// Programs that the tests start as separate processes. They print no typed text.

import EngineLibrary
import Foundation

@testable import Typing

func say(_ line: String) {
  FileHandle.standardOutput.write(Data("\(line)\n".utf8))
}

switch CommandLine.arguments.dropFirst().first {
case "engine":
  let engine = try Engine(start: StartMessage())
  say("ready")
  // Returns when a signal was handled, so the process would then end with status 0.
  withExtendedLifetime(engine) { _ = pause() }

case "window":
  TextWindow().run()

case "run":
  // The whole program; each report is a line.
  let program = TypingProgram(
    permissions: Permissions(MacAccess()), report: { say("\($0)") }, stopped: { say("\($0)") })
  say(program.start() ? "ready" : "refused")
  withExtendedLifetime(program) { RunLoop.main.run() }

case "hold":
  // Stands for a program whose worker hangs: it holds a Space and never gives it back.
  let link = TapLink()
  link.heldTriggerKeys.store(HeldTriggerKeys.space.rawValue, ordering: .releasing)
  let watchdog = Watchdog()
  if !CommandLine.arguments.contains("--no-watchdog") { watchdog.start(link: link) }
  let tap = EventTap()
  say(tap.start(link: link) ? "ready" : "refused")
  link.arrived.wait()
  while link.heldSince.load(ordering: .acquiring) == 0 { usleep(1000) }
  say("held")
  while true { sleep(1000) }

default:
  exit(EX_USAGE)
}
