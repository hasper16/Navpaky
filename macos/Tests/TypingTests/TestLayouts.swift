import Carbon
import Testing
import Typing

/// Changes the Layouts of the Mac that runs the tests, and puts them back.
@MainActor
enum TestLayouts {
  static let us = "com.apple.keylayout.US"
  static let russian = "com.apple.keylayout.Russian"

  /// Runs `body` with both Layouts enabled and US active.
  static func withUSAndRussian(_ body: @MainActor () async throws -> Void) async throws {
    let active = try #require(InputSource.active?.id)
    let enabled = Set(InputSource.all().map(\.id))
    for id in [us, russian] { #expect(TISEnableInputSource(try source(id)) == noErr) }
    try select(us)
    // The notifications of these changes must not reach the test.
    try await Task.sleep(for: .milliseconds(500))

    let result: Result<Void, any Error>
    do {
      result = .success(try await body())
    } catch {
      result = .failure(error)
    }

    try select(active)
    for id in [us, russian] where !enabled.contains(id) {
      TISDisableInputSource(try source(id))
    }
    try result.get()
  }

  static func select(_ id: String) throws {
    #expect(TISSelectInputSource(try source(id)) == noErr)
  }

  private static func source(_ id: String) throws -> TISInputSource {
    let filter = [kTISPropertyInputSourceID as String: id] as CFDictionary
    let sources = TISCreateInputSourceList(filter, true)?.takeRetainedValue() as? [TISInputSource]
    return try #require(sources?.first)
  }
}
