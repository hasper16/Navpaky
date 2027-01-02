import AppKit

/// A window with a text field and a secure field.
///
/// It reads commands from standard input and answers each with one line:
///
/// - `focus text`, `focus secure`: empties both fields and moves the caret there; `ok`, or what
///   is missing while the window does not have the keyboard.
/// - `slow <ms>`: takes that long for each answer to Accessibility from now on, in a window that
///   can be slow; `ok`.
/// - `hang <ms>`: answers `ok` and then nobody for that long.
/// - `compare text <expected>`, `compare secure <expected>`: `same`, or where the texts differ.
@MainActor
final class TextWindow {
  private let window = NSWindow(
    contentRect: NSRect(x: 200, y: 200, width: 600, height: 300), styleMask: [.titled],
    backing: .buffered, defer: false)
  private let text: NSTextView
  private let secure = NSSecureTextField(frame: NSRect(x: 0, y: 10, width: 600, height: 30))

  private let canBeSlow: Bool

  init(canBeSlow: Bool) {
    self.canBeSlow = canBeSlow
    let frame = NSRect(x: 0, y: 50, width: 600, height: 250)
    text = canBeSlow ? SlowTextView(frame: frame) : NSTextView(frame: frame)
  }

  func run() {
    text.isRichText = false
    text.isContinuousSpellCheckingEnabled = false
    text.isAutomaticSpellingCorrectionEnabled = false
    text.isAutomaticTextReplacementEnabled = false
    text.isAutomaticTextCompletionEnabled = false
    text.inlinePredictionType = .no
    window.contentView?.addSubview(text)
    window.contentView?.addSubview(secure)
    let application = canBeSlow ? SlowApplication.shared : NSApplication.shared
    application.setActivationPolicy(.regular)
    // Above all other windows, so that a click always meets it.
    window.level = .floating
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
      return focus(isText ? text : secure)
    case "slow":
      Slowness.delay = useconds_t(words[1]).map { $0 * 1000 } ?? 0
      return "ok"
    case "hang":
      let delay = useconds_t(words[1]).map { $0 * 1000 } ?? 0
      DispatchQueue.main.async { usleep(delay) }
      return "ok"
    case "compare":
      let expected = words.count > 2 ? String(words[2]) : ""
      return Self.compare(isText ? text.string : secure.stringValue, with: expected)
    default:
      return "unknown"
    }
  }

  private func focus(_ field: NSView) -> String {
    guard NSApplication.shared.isActive, window.isKeyWindow else {
      click(field)
      let front = NSWorkspace.shared.frontmostApplication?.bundleIdentifier ?? "none"
      return "active \(NSApplication.shared.isActive), key \(window.isKeyWindow), front \(front)"
    }
    text.string = ""
    secure.stringValue = ""
    return window.makeFirstResponder(field) ? "ok" : "refused"
  }

  /// Clicks a field as a user does: macOS ignores a background program that activates itself.
  private func click(_ field: NSView) {
    let frame = window.convertToScreen(field.convert(field.bounds, to: nil))
    // AppKit counts from the bottom of the first screen, CoreGraphics from its top.
    let height = NSScreen.screens.first?.frame.height ?? 0
    let point = CGPoint(x: frame.midX, y: height - frame.midY)
    for type in [CGEventType.leftMouseDown, .leftMouseUp] {
      CGEvent(
        mouseEventSource: nil, mouseType: type, mouseCursorPosition: point, mouseButton: .left)?
        .post(tap: .cghidEventTap)
    }
  }

  /// Says where two texts differ, without the texts.
  private static func compare(_ actual: String, with expected: String) -> String {
    guard actual != expected else { return "same" }
    let position = zip(actual, expected).prefix { $0 == $1 }.count
    return "differs at \(position): \(actual.count) characters instead of \(expected.count)"
  }
}

/// How long the window takes for each answer to Accessibility, in microseconds.
@MainActor
private enum Slowness {
  static var delay: useconds_t = 0
}

private final class SlowApplication: NSApplication {
  override func accessibilityApplicationFocusedUIElement() -> Any? {
    usleep(Slowness.delay)
    // The method of the superclass only returns what was set.
    return keyWindow?.firstResponder
  }
}

private final class SlowTextView: NSTextView {
  override func accessibilitySubrole() -> NSAccessibility.Subrole? {
    usleep(Slowness.delay)
    return super.accessibilitySubrole()
  }
}
