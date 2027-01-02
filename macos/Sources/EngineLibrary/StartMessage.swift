/// A key that ends a Word and asks for its Correction.
public enum TriggerKey: String, Codable, Sendable {
  case space
  case enter
  case tab
}

/// Creates an engine with the prototype's fixed settings and without word lists.
public struct StartMessage: Encodable, Sendable {
  private struct Settings: Encodable {
    let autoCorrectionEnabled = true
    let triggerKeys: [TriggerKey] = [.space, .enter, .tab]
    let excludedApps: [String]
    let skipAfterManualLayoutSwitch = true
    let sensitivity = "balanced"
    let statisticsEnabled = false
    let analysisLogEnabled = false
    let repeatedHotkeyFixesPreviousWord = false
    let correctSwappedLetters = false
    let correctNeighbouringKey = false
    let correctUkrainianEAndY = false
  }

  private let settings: Settings

  /// Creates the message with the names of the applications to leave alone.
  public init(excludedApps: [String] = []) {
    settings = Settings(excludedApps: excludedApps)
  }
}
