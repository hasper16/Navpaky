import AppKit
import ApplicationServices

/// The control that gets the keys.
struct Focus: Equatable {
  let element: AXUIElement

  /// The bundle identifier of the application, or the path of a program without one.
  let app: String

  let isPassword: Bool
}

/// Asks Accessibility about the focused control; used on the worker thread only.
final class FocusReader {
  /// The longest time for all questions of one look, in microseconds.
  private static let lookLimit: Int64 = 100_000

  /// When to ask nothing more about the key that is handled.
  var deadline: Int64 = .max

  private let system = AXUIElementCreateSystemWide()

  private var lookEnd: Int64 = 0

  /// Returns the focused control, or `nil` when it or its kind is not known in time.
  func read() -> Focus? {
    startLook()
    guard let value = copy(kAXFocusedUIElementAttribute, of: system).value,
      CFGetTypeID(value) == AXUIElementGetTypeID()
    else { return nil }
    // The line above checked the type, which Swift cannot do for a Core Foundation type.
    let element = unsafeDowncast(value, to: AXUIElement.self)
    var process: pid_t = 0
    guard AXUIElementGetPid(element, &process) == .success,
      let app = NSRunningApplication(processIdentifier: process),
      let name = app.bundleIdentifier ?? app.executableURL?.path
    else { return nil }

    let subrole = copy(kAXSubroleAttribute, of: element)
    switch subrole.error {
    case .success, .noValue, .attributeUnsupported: break
    default: return nil
    }
    return Focus(
      element: element, app: name,
      isPassword: subrole.value as? String == kAXSecureTextFieldSubrole)
  }

  /// Returns up to `length` UTF-16 units before the caret, or `nil` when the control does not tell
  /// them or has a selection.
  func textBeforeCaret(in element: AXUIElement, length: Int) -> String? {
    startLook()
    guard let value = copy(kAXSelectedTextRangeAttribute, of: element).value,
      CFGetTypeID(value) == AXValueGetTypeID()
    else { return nil }
    var selection = CFRange()
    // The line above checked the type, which Swift cannot do for a Core Foundation type.
    guard AXValueGetValue(unsafeDowncast(value, to: AXValue.self), .cfRange, &selection),
      selection.length == 0
    else { return nil }
    let start = max(0, selection.location - length)
    var range = CFRange(location: start, length: selection.location - start)
    guard let parameter = AXValueCreate(.cfRange, &range), limitWait() else { return nil }
    var text: CFTypeRef?
    AXUIElementCopyParameterizedAttributeValue(
      element, kAXStringForRangeParameterizedAttribute as CFString, parameter, &text)
    return text as? String
  }

  private func startLook() {
    lookEnd = min(deadline, Clock.now + Self.lookLimit)
  }

  /// Lets the next question wait until the end of the look, and returns whether time is left.
  private func limitWait() -> Bool {
    let left = lookEnd - Clock.now
    guard left > 0 else { return false }
    // Set for the system-wide element, it counts for every element.
    AXUIElementSetMessagingTimeout(system, Float(left) / 1_000_000)
    return true
  }

  private func copy(
    _ attribute: String, of element: AXUIElement
  ) -> (value: CFTypeRef?, error: AXError) {
    guard limitWait() else { return (nil, .cannotComplete) }
    var value: CFTypeRef?
    let error = AXUIElementCopyAttributeValue(element, attribute as CFString, &value)
    return (value, error)
  }
}
