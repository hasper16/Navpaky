import Carbon
import EngineLibrary
import Foundation
import Testing

@testable import Typing

extension WithKeyboard {
  /// The whole way from a key to the Layout Switch, in the window of another process.
  ///
  /// No check prints a text: the window says only where two texts differ.
  @MainActor
  struct CorrectionTests {
    @Test func replacesTheWordAndSwitchesTheLayout() async throws {
      try await inField("text") { window, program in
        Keyboard.type(Keyboard.word)

        try await window.expect("text", toHold: "привет ")
        #expect(try await isActive(TestLayouts.russian))
        let output = try program.end()
        #expect(output.count { $0 == "\(TypingReport.readKey)" } == Keyboard.word.count)
        #expect(output.contains("\(TypingReport.switchedLayout(true))"))
      }
    }

    @Test func replacesTheFirstWordInAWindowOpenedLater() async throws {
      try await TestLayouts.withUSAndRussian {
        let program = try CheckProcess("run")
        defer { _ = try? program.end() }
        #expect(try program.readLine() == "\(TypingReport.started)")
        let window = try await CheckProcess.window(focus: "text")
        defer { _ = try? window.end() }
        try await Task.sleep(for: .seconds(1))

        Keyboard.type(Keyboard.word)

        try await window.expect("text", toHold: "привет ")
      }
    }

    @Test func leavesARightWordAlone() async throws {
      try await inField("text") { window, _ in
        Keyboard.type(Keyboard.rightWord)

        try await window.expect("text", toHold: "hello ")
        try await Task.sleep(for: .milliseconds(500))
        try await window.expect("text", toHold: "hello ")
        #expect(InputSource.active?.id == TestLayouts.us)
      }
    }

    @Test(arguments: [0, 1_000, 5_000] as [useconds_t])
    func keysTypedDuringTheReplacementComeAfterIt(pause: useconds_t) async throws {
      try await inField("text") { window, program in
        // With its first key the program learns the focus; only then it holds a Space (design D3).
        Keyboard.type(Keyboard.rightWord)
        try await window.expect("text", toHold: "hello ")

        for _ in 0..<5 { Keyboard.type(Keyboard.word, pause: pause) }

        let expected = "hello " + String(repeating: "привет ", count: 5)
        try await window.expect("text", toHold: expected)

        // For the report, docs/research/macos-typing.md.
        let memory = try program.residentMemory()
        let times = try program.end().filter { $0.hasPrefix("corrected") }
        print("Pause \(pause): \(times.joined(separator: ", ")); memory \(memory) KB")
      }
    }

    @Test func readsNothingInAPasswordField() async throws {
      try await inField("secure") { window, program in
        Keyboard.type(Keyboard.word)

        try await window.expect("secure", toHold: "ghbdtn ")
        let output = try program.end()
        #expect(!output.contains("\(TypingReport.readKey)"))
      }
    }

    @Test func printsNoText() async throws {
      try await inField("text") { window, program in
        Keyboard.type(Keyboard.word)
        try await window.expect("text", toHold: "привет ")

        let output = try program.end().joined(separator: "\n")
        let hasText = ["ghbdtn", "привет"].contains(where: output.contains)
        #expect(!hasText)
        #expect(output.contains("corrected(microseconds: "))
      }
    }

    private func inField(
      _ field: String, _ body: @MainActor (CheckProcess, CheckProcess) async throws -> Void
    ) async throws {
      try await TestLayouts.withUSAndRussian {
        let window = try await CheckProcess.window(focus: field)
        defer { _ = try? window.end() }
        let program = try CheckProcess("run")
        defer { _ = try? program.end() }
        #expect(try program.readLine() == "\(TypingReport.started)")
        try await body(window, program)
      }
    }

    private func isActive(_ layout: String) async throws -> Bool {
      for _ in 0..<50 where InputSource.active?.id != layout {
        try await Task.sleep(for: .milliseconds(100))
      }
      return InputSource.active?.id == layout
    }
  }
}
