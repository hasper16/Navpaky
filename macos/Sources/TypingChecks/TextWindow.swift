import AppKit

/// A window with a text field and a secure field.
///
/// It reads commands from standard input and answers each with one line:
///
/// - `focus text`, `focus secure`: empties both fields and moves the caret there; `ok`, or `no`
///   while the window does not have the keyboard.
/// - `compare text <expected>`, `compare secure <expected>`: `same`, or where the texts differ.
@MainActor
final class TextWindow {
  private let window = NSWindow(
    contentRect: NSRect(x: 200, y: 200, width: 600, height: 300), styleMask: [.titled],
    backing: .buffered, defer: false)
  private let text = NSTextView(frame: NSRect(x: 0, y: 50, width: 600, height: 250))
  private let secure = NSSecureTextField(frame: NSRect(x: 0, y: 10, width: 600, height: 30))

  func run() {
    text.isRichText = false
    text.isContinuousSpellCheckingEnabled = false
    text.isAutomaticSpellingCorrectionEnabled = false
    text.isAutomaticTextReplacementEnabled = false
    text.isAutomaticTextCompletionEnabled = false
    text.inlinePredictionType = .no
    window.contentView?.addSubview(text)
    window.contentView?.addSubview(secure)
    let application = NSApplication.shared
    application.setActivationPolicy(.regular)
    window.makeKeyAndOrderFront(nil)
    Thread.detachNewThread { [self] in
      while let line = readLine() {
        DispatchQueue.main.sync { MainActor.assumeIsolated { say(answer(line)) } }
      }
      exit(EX_OK)
    }
    application.run()
  }

  private func answer(_ line: String) -> String {
    let words = line.split(separator: " ", maxSplits: 2, omittingEmptySubsequences: false)
    guard words.count >= 2 else { return "unknown" }
    let isText = words[1] == "text"
    switch words[0] {
    case "focus":
      NSApplication.shared.activate()
      window.makeKeyAndOrderFront(nil)
      text.string = ""
      secure.stringValue = ""
      guard window.makeFirstResponder(isText ? text : secure) else { return "no" }
      return NSApplication.shared.isActive && window.isKeyWindow ? "ok" : "no"
    case "compare":
      let expected = words.count > 2 ? String(words[2]) : ""
      return Self.compare(isText ? text.string : secure.stringValue, with: expected)
    default:
      return "unknown"
    }
  }

  /// Says where two texts differ, without the texts.
  private static func compare(_ actual: String, with expected: String) -> String {
    guard actual != expected else { return "same" }
    let position = zip(actual, expected).prefix { $0 == $1 }.count
    return "differs at \(position): \(actual.count) characters instead of \(expected.count)"
  }
}
