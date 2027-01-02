/// What a key does, apart from the text it types.
public enum KeyKind: String, Encodable, Sendable {
  case character
  case backspace
  case space
  case enter
  case tab
  case navigation
  case modifier
  case other
}

/// A key that went down.
public struct KeyDown: Encodable, Equatable, Sendable {
  /// The position of the key as a number of scan code set 1, or 0 for keys outside the table.
  public var scanCode: UInt16

  /// What the key does.
  public var kind: KeyKind

  /// Whether Shift was down.
  public var shift = false

  /// Whether Caps Lock was on.
  public var capsLock = false

  /// Whether Option was down.
  public var altGr = false

  /// Whether Control was down.
  public var control = false

  /// Whether the key is a shortcut with Alt; on macOS Option types text instead.
  public var alt = false

  /// Whether Command was down.
  public var windows = false

  /// Whether the focused control is known not to be a Password Field.
  public var focusConfirmed = false

  /// Whether the key is kept from the application until the answer.
  public var held = false

  /// Creates a key without modifiers.
  public init(scanCode: UInt16, kind: KeyKind, focusConfirmed: Bool = false, held: Bool = false) {
    self.scanCode = scanCode
    self.kind = kind
    self.focusConfirmed = focusConfirmed
    self.held = held
  }
}

/// Something the engine has to know, as described in `docs/engine-library.md`.
public enum Event: Equatable, Sendable {
  case keyDown(KeyDown)
  case mouseClick
  case focusChanged(app: String, isPassword: Bool)
  case focusLost
  case inputLost
  case layoutsInstalledChanged([InstalledLayout])
  case layoutChanged(String, byUser: Bool)
  case replacementFinished(applied: Bool)
  case timePassed
}

/// An event as it is written for the library.
struct EventMessage: Encodable {
  private enum Key: String, CodingKey {
    case type
    case time
    case app
    case isPassword
    case isElevated
    case layouts
    case layout
    case byUser
    case applied
  }

  let time: Int64
  let event: Event

  func encode(to encoder: any Encoder) throws {
    var container = encoder.container(keyedBy: Key.self)
    try container.encode(time, forKey: .time)
    switch event {
    case .keyDown(let key):
      try container.encode("keyDown", forKey: .type)
      try key.encode(to: encoder)
    case .mouseClick:
      try container.encode("mouseClick", forKey: .type)
    case .focusChanged(let app, let isPassword):
      try container.encode("focusChanged", forKey: .type)
      try container.encode(app, forKey: .app)
      try container.encode(isPassword, forKey: .isPassword)
      try container.encode(false, forKey: .isElevated)
    case .focusLost:
      try container.encode("focusLost", forKey: .type)
    case .inputLost:
      try container.encode("inputLost", forKey: .type)
    case .layoutsInstalledChanged(let layouts):
      try container.encode("layoutsInstalledChanged", forKey: .type)
      try container.encode(layouts, forKey: .layouts)
    case .layoutChanged(let layout, let byUser):
      try container.encode("layoutChanged", forKey: .type)
      try container.encode(layout, forKey: .layout)
      try container.encode(byUser, forKey: .byUser)
    case .replacementFinished(let applied):
      try container.encode("replacementFinished", forKey: .type)
      try container.encode(applied, forKey: .applied)
    case .timePassed:
      try container.encode("timePassed", forKey: .type)
    }
  }
}
