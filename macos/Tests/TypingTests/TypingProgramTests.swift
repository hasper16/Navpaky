import Testing
import Typing

extension WithKeyboard {
  @MainActor
  struct TypingProgramTests {
    @Test(arguments: [(false, true), (true, false)])
    func readsNoKeysWithoutAPermission(canPostKeys: Bool, isTrusted: Bool) {
      let access = FakeAccess(canPostKeys: canPostKeys, isTrusted: isTrusted)
      let program = TypingProgram(
        permissions: Permissions(access), report: { _ in }, stopped: { _ in })

      #expect(!program.start())

      #expect(!program.isRunning)
      #expect(access.requests.isEmpty)
    }

    @Test func stopsReadingKeysWhenThePermissionIsTakenAway() async throws {
      let access = FakeAccess(canPostKeys: true, isTrusted: true)
      var reasons: [TypingProgram.Stop] = []
      let program = TypingProgram(
        permissions: Permissions(access), report: { _ in }, stopped: { reasons.append($0) })
      #expect(program.start())
      #expect(program.isRunning)

      access.canPostKeys = false
      for _ in 0..<50 where program.isRunning { try await Task.sleep(for: .milliseconds(100)) }

      #expect(!program.isRunning)
      #expect(reasons == [.noPermission])
    }
  }
}
