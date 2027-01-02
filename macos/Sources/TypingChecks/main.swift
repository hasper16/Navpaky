// Programs that the tests start as separate processes. They print no typed text.

import EngineLibrary
import Foundation

@testable import Typing

func say(_ line: String) {
  FileHandle.standardOutput.write(Data("\(line)\n".utf8))
}

runAsGuardIfAsked()
let program = URL(filePath: CommandLine.arguments[0])

switch CommandLine.arguments.dropFirst().first {
case "engine":
  let engine = try Engine(start: StartMessage())
  say("ready")
  // Returns when a signal was handled, so the process would then end with status 0.
  withExtendedLifetime(engine) { _ = pause() }

case "window":
  TextWindow(canBeSlow: CommandLine.arguments.contains("--slow")).run()

case "run":
  // The whole program; each report is a line.
  let typing = TypingProgram(
    permissions: Permissions(MacAccess()), guardProgram: program, report: { say("\($0)") },
    stopped: { say("\($0)") })
  if let reason = typing.start() { say("\(reason)") }
  withExtendedLifetime(typing) { RunLoop.main.run() }

case "hold":
  // Stands for a program whose worker hangs: it holds a Space and never gives it back.
  let link = TapLink()
  link.heldTriggerKeys.store(HeldTriggerKeys.space.rawValue, ordering: .releasing)
  let watchdog = Watchdog()
  if !CommandLine.arguments.contains("--no-watchdog") {
    try watchdog.start(link: link, guardProgram: program)
  }
  let tap = EventTap()
  say(tap.start(link: link) ? "ready" : "refused")
  link.arrived.wait()
  while link.heldSince.load(ordering: .acquiring) == 0 { usleep(1000) }
  say("held")
  while true { sleep(1000) }

default:
  exit(EX_USAGE)
}
