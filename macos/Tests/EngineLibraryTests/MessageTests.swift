import Foundation
import Testing

@testable import EngineLibrary

/// Compares the messages with the examples of `docs/engine-library.md`.
///
/// Nothing but the name of an example is printed when one differs.
struct MessageTests {
  @Test func startIsWrittenAsDocumented() throws {
    var example = try Document.object(Document.start())
    // The prototype keeps no word lists and cannot be paused.
    example["words"] = nil
    var settings = try #require(example["settings"] as? [String: Any])
    settings["pausedUntil"] = nil
    example["settings"] = settings

    try expect(StartMessage(excludedApps: ["com.example.terminal"]), toBe: example, "start")
  }

  @Test func eventsAreWrittenAsDocumented() throws {
    let polish = InstalledLayout(
      id: "com.example.polish",
      language: "pl",
      keys: [
        KeyMapEntry(
          scanCode: 44, normal: "z", shifted: "Z", capsLock: true, altGr: "ż", shiftedAltGr: "Ż",
          capsLockAltGr: true),
        KeyMapEntry(scanCode: 41, normal: "`", shifted: "~", deadShifted: true),
      ],
      deadKeys: [DeadKey(accent: "~", combinations: ["a": "ą", "e": "ę"])])
    let events: [String: Event] = [
      "keyDown": .keyDown(KeyDown(scanCode: 34, kind: .character, focusConfirmed: true)),
      "mouseClick": .mouseClick,
      "focusChanged": .focusChanged(app: "com.example.editor", isPassword: false),
      "focusLost": .focusLost,
      "inputLost": .inputLost,
      "layoutsInstalledChanged": .layoutsInstalledChanged([
        InstalledLayout(id: "com.example.input-method"), polish,
      ]),
      "layoutChanged": .layoutChanged("com.example.polish", byUser: true),
      "timePassed": .timePassed,
      "replacementFinished": .replacementFinished(applied: true),
    ]

    for (type, event) in events {
      let example = try #require(
        Document.examples(of: "event").map(Document.object).first { $0["type"] as? String == type })
      try expect(
        EventMessage(time: 1_000_000, event: event), toBe: Self.withDefaults(example), type)
    }
  }

  @Test func answerIsReadAsDocumented() throws {
    let example = try #require(Document.examples(of: "answer").first)

    let isSame =
      try JSONDecoder().decode(Answer.self, from: example)
      == Answer(
        actions: [.switchLayout("com.example.polish")],
        state: EngineState(heldTriggerKeys: [.space, .enter], timePassedAt: 121_000_000))

    #expect(isSame)
  }

  @Test func actionsAreReadAsDocumented() throws {
    let replacement = Replacement(
      expected: "ghbdtn", replacement: "привет", erase: 6, mustMatch: false)

    for example in try Document.examples(of: "action") {
      let type = try #require(Document.object(example)["type"] as? String)
      let expected: Action =
        switch type {
        case "replaceText": .replaceText(replacement)
        case "switchLayout": .switchLayout("com.example.polish")
        default: .other
        }
      let isSame = try JSONDecoder().decode(Action.self, from: example) == expected
      #expect(isSame, "\(type)")
    }
  }

  private func expect(
    _ message: some Encodable, toBe example: [String: Any], _ name: String,
    sourceLocation: SourceLocation = #_sourceLocation
  ) throws {
    let written = try Document.object(JSONEncoder().encode(message))
    let isSame = NSDictionary(dictionary: written).isEqual(to: example)
    #expect(isSame, "\(name)", sourceLocation: sourceLocation)
  }

  /// Adds the optional fields of a key that an example leaves out, because they are written always.
  private static func withDefaults(_ event: [String: Any]) -> [String: Any] {
    guard let layouts = event["layouts"] as? [[String: Any]] else { return event }
    let optional = ["capsLockAltGr": false, "deadAltGr": false, "deadShiftedAltGr": false]
    var event = event
    event["layouts"] = layouts.map { layout in
      guard let keys = layout["keys"] as? [[String: Any]] else { return layout }
      var layout = layout
      layout["keys"] = keys.map { $0.merging(optional) { given, _ in given } }
      return layout
    }
    return event
  }
}
