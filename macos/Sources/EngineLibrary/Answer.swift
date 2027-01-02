/// What the engine wants done after an event, and how it stands.
public struct Answer: Decodable, Equatable, Sendable {
  /// The actions to carry out, in their order.
  public let actions: [Action]

  /// How the engine stands after the event.
  public let state: EngineState
}

/// How the engine stands after an event.
public struct EngineState: Decodable, Equatable, Sendable {
  /// The keys to keep from the application until the answer to them.
  public let heldTriggerKeys: [TriggerKey]

  /// When to send `Event.timePassed`, in microseconds.
  public let timePassedAt: Int64?
}

/// The text to put in place of the one before the caret.
public struct Replacement: Decodable, Equatable, Sendable {
  /// The text that should stand before the caret.
  public let expected: String

  /// The text to type.
  public let replacement: String

  /// How many times to press Backspace.
  public let erase: Int

  /// Whether to change nothing when the text before the caret cannot be read.
  public let mustMatch: Bool
}

/// Something to carry out for the engine.
public enum Action: Decodable, Equatable, Sendable {
  case replaceText(Replacement)
  case switchLayout(String)

  /// An action the prototype has no use for, such as a counter of the statistics.
  case other

  private enum Key: CodingKey {
    case type
    case layout
  }

  /// Reads an action by its type.
  public init(from decoder: any Decoder) throws {
    let container = try decoder.container(keyedBy: Key.self)
    switch try container.decode(String.self, forKey: .type) {
    case "replaceText":
      self = .replaceText(try Replacement(from: decoder))
    case "switchLayout":
      self = .switchLayout(try container.decode(String.self, forKey: .layout))
    default:
      self = .other
    }
  }
}
