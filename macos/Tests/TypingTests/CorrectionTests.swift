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
        Keyboard.type(Keyboard.word.dropLast())
        // The program holds this Space, and then everything typed until the Word is replaced.
        Keyboard.type([kVK_Space] + (0..<4).flatMap { _ in Keyboard.word }, pause: pause)

        let expected = String(repeating: "привет ", count: 5)
        try await window.expect("text", toHold: expected)

        // For the report, docs/research/macos-typing.md.
        let memory = try program.residentMemory()
        let output = try program.end()
        let corrected = Self.times(of: "corrected", in: output)
        let looks = Self.times(of: "lookedAtFocus", in: output)
        let held = Self.times(of: "gaveBack", in: output)
        print("Pause \(pause): corrected \(corrected), held \(held) µs, \(memory) KB")
        print("Pause \(pause): looks \(looks) µs")
        #expect(output.allSatisfy { !$0.contains("isKnown: false") })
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

    /// An application that answers each question after 80 ms, so two take longer than a look may.
    @Test func aSlowApplicationGetsItsKeysInTime() async throws {
      try await inField("text", canBeSlow: true) { window, program in
        Keyboard.type(Keyboard.word.dropLast())
        try await window.expect("text", toHold: "ghbdtn")
        #expect(try window.ask("slow 80") == "ok")

        Keyboard.type([kVK_Space] + Keyboard.word + Keyboard.word)

        try await window.expect("text", toHold: String(repeating: "ghbdtn ", count: 3))
        #expect(program.isRunning)
        let output = try program.end()
        print("Slow: \(output.filter { $0.hasPrefix("lookedAt") || $0.hasPrefix("gaveBack") })")
        // Both questions were slow: the program gave up after the 100 ms of one look.
        #expect(Self.times(of: "lookedAtFocus", in: output).contains { $0 >= 90_000 })
        let held = Self.times(of: "gaveBack", in: output)
        #expect(!held.isEmpty)
        #expect(held.allSatisfy { $0 <= Self.limit })
      }
    }

    @Test func anApplicationWithoutAnAnswerGetsItsKeysInTime() async throws {
      try await inField("text") { window, program in
        Keyboard.type(Keyboard.word.dropLast())
        try await window.expect("text", toHold: "ghbdtn")
        #expect(try window.ask("hang 3000") == "ok")

        Keyboard.type([kVK_Space] + Keyboard.word)

        try await window.expect("text", toHold: "ghbdtn ghbdtn ")
        #expect(program.isRunning)
        let held = Self.times(of: "gaveBack", in: try program.end())
        #expect(!held.isEmpty)
        #expect(held.allSatisfy { $0 <= Self.limit })
      }
    }

    /// The longest time a key is held, in microseconds (design D6).
    private static let limit = 300_000

    /// Returns the numbers of the reports of one kind.
    private static func times(of kind: String, in output: [String]) -> [Int] {
      output.filter { $0.hasPrefix(kind) }.compactMap { Int($0.filter(\.isNumber)) }
    }

    private func inField(
      _ field: String, canBeSlow: Bool = false,
      _ body: @MainActor (CheckProcess, CheckProcess) async throws -> Void
    ) async throws {
      try await TestLayouts.withUSAndRussian {
        let window = try await CheckProcess.window(focus: field, canBeSlow: canBeSlow)
        defer { _ = try? window.end() }
        // The first key keeps a new window busy for 0.1 seconds and more on the runner.
        Keyboard.type([kVK_ANSI_H])
        try await window.expect(field, toHold: "h")
        #expect(try window.ask("focus \(field)") == "ok")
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
