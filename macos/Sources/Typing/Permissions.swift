import ApplicationServices
import Foundation

/// What macOS says about the permissions of this program.
@MainActor
public protocol SystemAccess: AnyObject {
  /// The running version of macOS.
  var version: OperatingSystemVersion { get }

  /// Whether the program may hold, drop and post keys.
  var canPostKeys: Bool { get }

  /// Whether the program may read the controls of other applications.
  var isTrusted: Bool { get }

  /// Lets macOS ask the user for `canPostKeys`.
  func requestPostingKeys()

  /// Lets macOS ask the user for `isTrusted`.
  func requestTrust()
}

/// The permissions of this program on the running Mac.
@MainActor
public final class MacAccess: SystemAccess {
  /// Creates the access; it asks the user nothing.
  public init() {}

  /// The running version of macOS.
  public var version: OperatingSystemVersion { ProcessInfo.processInfo.operatingSystemVersion }

  /// Whether the program may hold, drop and post keys.
  public var canPostKeys: Bool { CGPreflightPostEventAccess() }

  /// Whether the program may read the controls of other applications.
  public var isTrusted: Bool { AXIsProcessTrusted() }

  /// Lets macOS ask the user for `canPostKeys`.
  public func requestPostingKeys() {
    _ = CGRequestPostEventAccess()
  }

  /// Lets macOS ask the user for `isTrusted`.
  public func requestTrust() {
    // The text of `kAXTrustedCheckOptionPrompt`, which Swift 6 takes for a changeable variable.
    _ = AXIsProcessTrustedWithOptions(["AXTrustedCheckOptionPrompt": true] as CFDictionary)
  }
}

/// Tells which steps the program may do, and how macOS names the setting that allows them.
@MainActor
public struct Permissions {
  /// A step that the user can start.
  public enum Step: CaseIterable, Sendable {
    /// Keep a Trigger Key until the answer, erase the Word and type its Correction.
    case holdAndRetypeKeys

    /// Tell Password Fields and read the text before the caret.
    case readFocusedControl

    /// List and switch the Layouts, which needs no permission.
    case switchLayouts
  }

  private let access: any SystemAccess

  /// Creates the permissions from what macOS says.
  public init(_ access: any SystemAccess) {
    self.access = access
  }

  /// The setting under Privacy & Security that allows the steps.
  public var settingName: String {
    let version = (access.version.majorVersion, access.version.minorVersion)
    return if version >= (27, 3) {
      "System & App Protection Override"
    } else if version >= (27, 0) {
      "Device Control and Data Access"
    } else {
      "Accessibility"
    }
  }

  /// Returns whether macOS allows a step now.
  public func isGranted(for step: Step) -> Bool {
    switch step {
    case .holdAndRetypeKeys: access.canPostKeys
    case .readFocusedControl: access.isTrusted
    case .switchLayouts: true
    }
  }

  /// Lets macOS ask the user for a missing permission.
  ///
  /// Call it only when the user started `step`.
  public func request(for step: Step) {
    guard !isGranted(for: step) else { return }
    switch step {
    case .holdAndRetypeKeys: access.requestPostingKeys()
    case .readFocusedControl: access.requestTrust()
    case .switchLayouts: break
    }
  }
}
