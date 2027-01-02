import Foundation
import Observation
import Typing

/// What the window shows and what its buttons do.
@MainActor
@Observable
final class ChecksModel {
  /// A step of the program and whether macOS allows it.
  struct Step: Identifiable {
    let id: Permissions.Step
    let name: String
    let isGranted: Bool

    /// What to tell the user about the permission.
    let state: String
  }

  private(set) var steps: [Step] = []
  private(set) var layouts: [String] = []
  private(set) var activeLayout: String?
  private(set) var isTyping = false

  /// What was done since the start, without any text.
  private(set) var results: [String] = []

  /// How long the question for the focus took since the start, or `nil` before the first.
  var focusTimes: String? {
    guard let slowest = looks.max() else { return nil }
    let sorted = looks.sorted()
    let median = Self.milliseconds(sorted[sorted.count / 2])
    let high = Self.milliseconds(sorted[sorted.count * 99 / 100])
    return "median \(median), 99% \(high), slowest \(Self.milliseconds(slowest))"
      + "; unknown for \(unknownLooks) of \(sorted.count)"
  }

  private let permissions: Permissions
  private var looks: [Int64] = []
  private var unknownLooks = 0

  @ObservationIgnored private var program: TypingProgram?

  init(access: any SystemAccess = MacAccess()) {
    permissions = Permissions(access)
    refresh()
  }

  /// Looks at the permissions and the Layouts again.
  func refresh() {
    steps = Permissions.Step.allCases.map { step in
      let isGranted = permissions.isGranted(for: step)
      return Step(id: step, name: step.name, isGranted: isGranted, state: state(step, isGranted))
    }
    layouts = InputSource.all().map(\.id)
    activeLayout = InputSource.active?.id
  }

  /// Switches to a Layout.
  func select(_ layout: String) {
    let isDone = InputSource.select(layout)
    results.append(isDone ? "Layout switched" : "Layout not switched")
    refresh()
  }

  /// Starts correcting Words, and lets macOS ask for the permissions that are missing.
  func startTyping() {
    for step in Permissions.Step.allCases { permissions.request(for: step) }
    refresh()
    guard let file = Bundle.main.executableURL else { return }
    let program = TypingProgram(
      permissions: permissions, guardProgram: file,
      report: { [weak self] report in
        guard let self else { return }
        DispatchQueue.main.async { MainActor.assumeIsolated { self.add(report) } }
      },
      stopped: { [weak self] reason in self?.ended(reason) })
    switch program.start() {
    case nil:
      isTyping = true
      self.program = program
    case .noPermission: results.append("Typing not done: a permission is missing")
    case .some(let reason): ended(reason)
    }
  }

  /// Stops correcting Words.
  func stopTyping() {
    program?.stop()
    ended(.asked)
  }

  /// Adds a line about a step that was done.
  func add(_ report: TypingReport) {
    switch report {
    case .readKey, .gaveBack: break
    case .lookedAtFocus(let microseconds, let isKnown):
      looks.append(microseconds)
      if !isKnown { unknownLooks += 1 }
    case .started: results.append("Typing started")
    case .corrected(let microseconds):
      results.append("Word corrected in \(Self.milliseconds(microseconds))")
    case .notCorrected: results.append("Word left alone")
    case .switchedLayout(let isDone):
      results.append(isDone ? "Layout switched" : "Layout not switched")
      refresh()
    case .failed: results.append("The engine failed")
    }
  }

  private static func milliseconds(_ microseconds: Int64) -> String {
    let number = (Double(microseconds) / 1000).formatted(
      .number.precision(.fractionLength(1)).locale(Locale(identifier: "en")))
    return "\(number) ms"
  }

  private func ended(_ reason: TypingProgram.Stop) {
    program = nil
    isTyping = false
    refresh()
    switch reason {
    case .asked: results.append("Typing stopped")
    case .noPermission: results.append("Typing stopped: the permission was taken away")
    case .noGuard: results.append("Typing not done: the keyboard could not be guarded")
    case .engineFailed: results.append("Typing stopped: the engine failed")
    }
  }

  private func state(_ step: Permissions.Step, _ isGranted: Bool) -> String {
    guard step != .switchLayouts else { return "Needs no permission" }
    return isGranted
      ? "Allowed under \(permissions.settingName)"
      : "Not done: needs \(permissions.settingName) in System Settings, Privacy & Security"
  }
}

extension Permissions.Step {
  fileprivate var name: String {
    switch self {
    case .holdAndRetypeKeys: "Hold and retype keys"
    case .readFocusedControl: "See Password Fields and check the Word before replacing it"
    case .switchLayouts: "List and switch Layouts"
    }
  }
}
