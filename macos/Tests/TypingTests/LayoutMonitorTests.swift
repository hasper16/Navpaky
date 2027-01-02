import EngineLibrary
import Foundation
import Testing
import Typing

extension WithKeyboard {
  @MainActor
  struct LayoutMonitorTests {
    @Test func reportsTheInstalledLayoutsAndTheActiveOneAtStart() async throws {
      try await withUSAndRussian { _, events in
        guard case .layoutsInstalledChanged(let layouts) = try await events.next() else {
          Issue.record("The installed Layouts come first")
          return
        }
        #expect(Set(layouts.map(\.id)).isSuperset(of: [TestLayouts.us, TestLayouts.russian]))
        #expect(try await events.next() == .layoutChanged(TestLayouts.us, byUser: false))
      }
    }

    @Test func reportsItsOwnSwitchesOnceAndThoseOfOthersAsTheUsers() async throws {
      try await withUSAndRussian { monitor, events in
        _ = try await events.next()
        _ = try await events.next()

        #expect(monitor.select(TestLayouts.russian))
        #expect(try await events.next() == .layoutChanged(TestLayouts.russian, byUser: false))
        #expect(InputSource.active?.id == TestLayouts.russian)

        // Long enough for a second report of the same switch, which would come before the next one.
        try await Task.sleep(for: .milliseconds(500))
        try TestLayouts.select(TestLayouts.us)
        #expect(try await events.next() == .layoutChanged(TestLayouts.us, byUser: true))
      }
    }

    @Test func refusesALayoutThatIsNotInstalled() async throws {
      try await withUSAndRussian { monitor, _ in
        #expect(!monitor.select("com.example.none"))
      }
    }

    private func withUSAndRussian(
      _ body: @MainActor (LayoutMonitor, EventRecorder) async throws -> Void
    ) async throws {
      try await TestLayouts.withUSAndRussian {
        let events = EventRecorder()
        try await body(LayoutMonitor(report: events.record), events)
      }
    }
  }
}

/// Keeps the reported events until a test takes them.
@MainActor
final class EventRecorder {
  private var events: [Event] = []

  func record(_ event: Event) {
    events.append(event)
  }

  /// Returns the next event, and waits for it up to five seconds.
  func next() async throws -> Event {
    for _ in 0..<500 where events.isEmpty {
      try await Task.sleep(for: .milliseconds(10))
    }
    try #require(!events.isEmpty)
    return events.removeFirst()
  }
}
