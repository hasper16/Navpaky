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
  /// The longest wait for one answer of an application, in seconds.
  private static let timeout: Float = 0.1

  private let system = AXUIElementCreateSystemWide()

  init() {
    AXUIElementSetMessagingTimeout(system, Self.timeout)
  }

  /// Returns the focused control, or `nil` when it or its kind is not known.
  func read() -> Focus? {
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
    guard let parameter = AXValueCreate(.cfRange, &range) else { return nil }
    var text: CFTypeRef?
    AXUIElementCopyParameterizedAttributeValue(
      element, kAXStringForRangeParameterizedAttribute as CFString, parameter, &text)
    return text as? String
  }

  private func copy(
    _ attribute: String, of element: AXUIElement
  ) -> (value: CFTypeRef?, error: AXError) {
    var value: CFTypeRef?
    let error = AXUIElementCopyAttributeValue(element, attribute as CFString, &value)
    return (value, error)
  }
}
