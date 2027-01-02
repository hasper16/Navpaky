import Carbon
import Foundation
import Testing

extension WithKeyboard {
  /// The keyboard works again after a program that holds a key was killed, stopped or hangs.
  @MainActor
  struct SurvivalTests {
    @Test func killedWhileHoldingAKey() async throws {
      try await afterHolding { program in
        program.send(SIGKILL)
        try await Task.sleep(for: .milliseconds(500))
        return "gh"
      }
    }

    @Test func stoppedWhileHoldingAKey() async throws {
      try await afterHolding { program in
        program.send(SIGSTOP)
        try await Task.sleep(for: .seconds(5))
        return "gh"
      }
    }

    @Test func hungWhileHoldingAKey() async throws {
      try await afterHolding { program in
        try await Task.sleep(for: .seconds(5))
        #expect(!program.isRunning)
        #expect(!program.isRunning && program.exitStatus == EX_SOFTWARE)
        return "gh"
      }
    }

    /// Shows that the test above sees a keyboard that does not come back.
    @Test func withoutTheWatchdogTheKeyIsLost() async throws {
      try await afterHolding(arguments: "--no-watchdog") { program in
        try await Task.sleep(for: .seconds(5))
        #expect(program.isRunning)
        return "g"
      }
    }

    /// Types "g" and a Space that the program holds, lets `body` do something to the program,
    /// types "h" and expects the text that `body` returns.
    private func afterHolding(
      arguments: String = "", _ body: @MainActor (CheckProcess) async throws -> String
    ) async throws {
      try await TestLayouts.withUSAndRussian {
        let window = try await CheckProcess.window(focus: "text")
        defer { _ = try? window.end() }
        let program = try CheckProcess("hold", arguments)
        defer { _ = try? program.end() }
        #expect(try program.readLine() == "ready")
        Keyboard.type([kVK_ANSI_G, kVK_Space])
        #expect(try program.readLine() == "held")
        try await window.expect("text", toHold: "g")

        let expected = try await body(program)
        Keyboard.type([kVK_ANSI_H])

        try await Task.sleep(for: .milliseconds(500))
        try await window.expect("text", toHold: expected)
      }
    }
  }
}
