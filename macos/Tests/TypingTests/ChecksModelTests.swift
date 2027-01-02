import Testing
import Typing

@testable import NavpakyPrototype

extension WithKeyboard {
  @MainActor
  struct ChecksModelTests {
    @Test func stepsWithoutPermissionsRunWhenAllPermissionsAreMissing() async throws {
      try await TestLayouts.withUSAndRussian {
        let access = FakeAccess(27, 3)
        let model = ChecksModel(access: access)

        #expect(model.steps.map(\.isGranted) == [false, false, true])
        #expect(model.steps[0].state.contains("Not done"))
        #expect(model.steps[0].state.contains("System & App Protection Override"))
        #expect(!model.steps[0].state.contains("Accessibility"))
        #expect(model.activeLayout == TestLayouts.us)

        model.select(TestLayouts.russian)

        #expect(model.activeLayout == TestLayouts.russian)
        #expect(InputSource.active?.id == TestLayouts.russian)
        #expect(!model.isTyping)
        #expect(access.requests.isEmpty)
      }
    }

    @Test func asksForPermissionsOnlyWhenTheUserStartsTheStep() {
      let access = FakeAccess()
      let model = ChecksModel(access: access)
      #expect(access.requests.isEmpty)

      model.startTyping()

      #expect(access.requests == ["post", "trust"])
      #expect(!model.isTyping)
    }

    @Test func showsWhatWasDoneWithoutText() {
      let model = ChecksModel(access: FakeAccess())

      model.add(.started)
      model.add(.corrected(microseconds: 12_345))
      model.add(.notCorrected)
      model.add(.readKey)

      #expect(model.results == ["Typing started", "Word corrected in 12.3 ms", "Word left alone"])
    }
  }
}
