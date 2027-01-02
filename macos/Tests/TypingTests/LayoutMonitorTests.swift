import Carbon
import EngineLibrary
import Foundation
import Testing
import Typing

/// Switches the Layout of the Mac it runs on, and puts back what it changed.
@MainActor
@Suite(.serialized, .timeLimit(.minutes(1)))
struct LayoutMonitorTests {
  private static let us = "com.apple.keylayout.US"
  private static let russian = "com.apple.keylayout.Russian"

  @Test func reportsTheInstalledLayoutsAndTheActiveOneAtStart() async throws {
    try await withUSAndRussian { _, events in
      guard case .layoutsInstalledChanged(let layouts) = try await events.next() else {
        Issue.record("The installed Layouts come first")
        return
      }
      #expect(Set(layouts.map(\.id)).isSuperset(of: [Self.us, Self.russian]))
      #expect(try await events.next() == .layoutChanged(Self.us, byUser: false))
    }
  }

  @Test func reportsItsOwnSwitchesOnceAndThoseOfOthersAsTheUsers() async throws {
    try await withUSAndRussian { monitor, events in
      _ = try await events.next()
      _ = try await events.next()

      #expect(monitor.select(Self.russian))
      #expect(try await events.next() == .layoutChanged(Self.russian, byUser: false))
      #expect(InputSource.active?.id == Self.russian)

      // Long enough for a second report of the same switch, which would come before the next one.
      try await Task.sleep(for: .milliseconds(500))
      try Self.select(Self.us)
      #expect(try await events.next() == .layoutChanged(Self.us, byUser: true))
    }
  }

  @Test func refusesALayoutThatIsNotInstalled() async throws {
    try await withUSAndRussian { monitor, _ in
      #expect(!monitor.select("com.example.none"))
    }
  }

  private func withUSAndRussian(
    _ body: (LayoutMonitor, EventReader) async throws -> Void
  ) async throws {
    let active = try #require(InputSource.active?.id)
    let enabled = Set(InputSource.all().map(\.id))
    for id in [Self.us, Self.russian] {
      #expect(TISEnableInputSource(try Self.source(id)) == noErr)
    }
    try Self.select(Self.us)
    // The notifications of the changes above must not reach the monitor.
    try await Task.sleep(for: .milliseconds(500))

    let (stream, continuation) = AsyncStream.makeStream(of: Event.self)
    let monitor = LayoutMonitor { continuation.yield($0) }
    let result: Result<Void, any Error>
    do {
      result = .success(try await body(monitor, EventReader(stream)))
    } catch {
      result = .failure(error)
    }

    try Self.select(active)
    for id in [Self.us, Self.russian] where !enabled.contains(id) {
      TISDisableInputSource(try Self.source(id))
    }
    try result.get()
  }

  private static func select(_ id: String) throws {
    #expect(TISSelectInputSource(try source(id)) == noErr)
  }

  private static func source(_ id: String) throws -> TISInputSource {
    let filter = [kTISPropertyInputSourceID as String: id] as CFDictionary
    let sources = TISCreateInputSourceList(filter, true)?.takeRetainedValue() as? [TISInputSource]
    return try #require(sources?.first)
  }
}

/// Gives the events of a stream one by one.
@MainActor
private final class EventReader {
  private var iterator: AsyncStream<Event>.Iterator

  init(_ stream: AsyncStream<Event>) {
    iterator = stream.makeAsyncIterator()
  }

  func next() async throws -> Event {
    try #require(await iterator.next(isolation: MainActor.shared))
  }
}
