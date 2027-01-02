import EngineLibrary
import Foundation
import Synchronization

/// What the program did, without any text.
public enum TypingReport: Equatable, Sendable {
  /// The engine is loaded and knows the Layouts; keys typed before are not corrected.
  case started

  /// The program asked for the focus of a key, and knew it or gave up after this time.
  case lookedAtFocus(microseconds: Int64, isKnown: Bool)

  /// A held key was posted this long after it was pressed.
  case gaveBack(microseconds: Int64)

  /// The engine got a key.
  case readKey

  /// A Word was replaced; the time runs from the Trigger Key to the last posted key.
  case corrected(microseconds: Int64)

  /// A Word was left as it was, because the text, the focus or the caret had changed.
  case notCorrected

  /// The Layout was switched, or macOS refused.
  case switchedLayout(Bool)

  /// The engine failed, so the program reads no more keys.
  case failed(EngineError)
}

/// Owns the engine: feeds it the keys in their order and carries out its actions.
///
/// Everything here runs on the worker thread, so nothing in it is shared.
final class TypingWorker {
  /// How often and how long to wait for an application that has not shown the last letters yet.
  private static let readings = 10
  private static let pause: useconds_t = 10_000

  /// When to ask nothing more about a key, in microseconds after it was pressed (design D6).
  private static let keyLimit: Int64 = 250_000

  /// How often to ask an application that has just become active.
  ///
  /// Its first answer can take longer
  /// than one question waits.
  private static let looks = 5
  private static let lookPause: useconds_t = 50_000

  private let link: TapLink
  private let mailbox: Mailbox
  private let engine: Engine
  private let positions: KeyPositions
  private let selectLayout: (String) -> Bool
  private let report: (TypingReport) -> Void
  private let reader = FocusReader()
  private let typer = KeyTyper()

  private var focus: Focus?
  private var activations = -1

  /// Whether a key of the current Word was not read, so that the rest is not read either.
  private var skipsWord = false

  /// Whether a key posted in the current hold may move the focus later.
  private var mayMoveFocus = false
  private var lastTime: Int64 = 0
  private var timePassedAt: Int64?

  /// Creates the worker. `selectLayout` waits for the main thread.
  init(
    link: TapLink, mailbox: Mailbox, positions: KeyPositions,
    selectLayout: @escaping (String) -> Bool,
    report: @escaping (TypingReport) -> Void
  ) throws(EngineError) {
    self.link = link
    self.mailbox = mailbox
    self.positions = positions
    self.selectLayout = selectLayout
    self.report = report
    engine = try Engine(start: StartMessage())
  }

  /// Works until `isStopping` or a failure, posts the keys still held, and returns whether the
  /// engine still worked.
  func run(isStopping: borrowing Atomic<Bool>) -> Bool {
    defer {
      while let (sequence, key) = link.keys.pop() { postIfHeld(key, sequence) }
    }
    var hasStarted = false
    while !isStopping.load(ordering: .acquiring) {
      do throws(EngineError) {
        try work()
      } catch {
        link.heldTriggerKeys.store(0, ordering: .releasing)
        report(.failed(error))
        return false
      }
      if !hasStarted { report(.started) }
      hasStarted = true
      _ = link.arrived.wait(timeout: .now() + .milliseconds(250))
    }
    return true
  }

  private func work() throws(EngineError) {
    try readMail()
    try lookAhead()
    while let (sequence, key) = link.keys.pop() {
      try readMail()
      defer { postIfHeld(key, sequence) }
      try handle(key, sequence)
    }
    if let time = timePassedAt, Clock.now >= time { try tell(.timePassed) }
  }

  private func readMail() throws(EngineError) {
    for (time, event) in mailbox.take() { try tell(event, at: time) }
  }

  /// Learns the focus before the first key, at the start and after another application became
  /// active.
  private func lookAhead() throws(EngineError) {
    let current = link.activations.load(ordering: .acquiring)
    guard current != activations else { return }
    activations = current
    for _ in 0..<Self.looks where link.keys.isEmpty {
      reader.deadline = .max
      try learn(reader.read(), at: Clock.now)
      if focus != nil { return }
      usleep(Self.lookPause)
    }
  }

  private func postIfHeld(_ key: TappedKey, _ sequence: Int) {
    guard key.isHeld else { return }
    typer.post(key, sequence: sequence)
    if key.phase == .down { report(.gaveBack(microseconds: Clock.now - key.time)) }
  }

  private func handle(_ key: TappedKey, _ sequence: Int) throws(EngineError) {
    switch key.phase {
    case .up, .modifiers: break
    case .click:
      skipsWord = false
      try tell(.mouseClick, at: key.time)
    case .lost: try tell(.inputLost, at: key.time)
    case .down:
      guard try isReadable(key, sequence) else { return }
      report(.readKey)
      try tell(.keyDown(KeyDown(key, positions: positions)), at: key.time, sequence: sequence)
    }
  }

  /// Returns whether a key may be read: it went to a control that is known to be no Password Field.
  ///
  /// After a key that may not, the rest of its Word is not read either (design D6).
  private func isReadable(_ key: TappedKey, _ sequence: Int) throws(EngineError) -> Bool {
    let kind = KeyPositions.kind(of: key.keyCode)
    let isInWord = kind == .character || kind == .backspace
    let isShortcut = !key.flags.isDisjoint(with: [.maskCommand, .maskControl])
    if !key.isHeld { mayMoveFocus = false }
    defer {
      if isShortcut || !(isInWord || kind == .space) { mayMoveFocus = true }
    }
    if skipsWord, isInWord { return false }

    reader.deadline = key.time + Self.keyLimit
    var current: Focus?
    if !mayMoveFocus, !hasPassed(since: sequence) {
      let start = Clock.now
      current = reader.read()
      report(.lookedAtFocus(microseconds: Clock.now - start, isKnown: current != nil))
      // The answer may be about the control that a later key or click went to.
      if hasPassed(since: sequence) { current = nil }
    }
    try learn(current, at: key.time - 1)
    let isReadable = current?.isPassword == false
    skipsWord = !isReadable && isInWord
    return isReadable
  }

  private func hasPassed(since sequence: Int) -> Bool {
    link.lastPassed.load(ordering: .acquiring) > sequence
  }

  /// Tells the engine when the focused control is another one or not known.
  private func learn(_ current: Focus?, at time: Int64) throws(EngineError) {
    let last = focus
    focus = current
    if let current {
      guard current != last else { return }
      try tell(.focusChanged(app: current.app, isPassword: current.isPassword), at: time)
    } else if last != nil {
      try tell(.focusLost, at: time)
    }
  }

  /// Gives the engine an event and carries out its answer. `sequence` is the key that caused it.
  private func tell(
    _ event: Event, at time: Int64 = Clock.now, sequence: Int? = nil
  ) throws(EngineError) {
    // A held key is handled after events that happened later than it was pressed.
    lastTime = max(time, lastTime + 1)
    let answer = try engine.handle(event, at: lastTime)
    // Before the actions, whose own events bring newer answers.
    timePassedAt = answer.state.timePassedAt
    link.heldTriggerKeys.store(
      HeldTriggerKeys(answer.state.heldTriggerKeys).rawValue, ordering: .releasing)
    for action in answer.actions {
      switch action {
      case .replaceText(let replacement):
        let isApplied = replace(replacement, sequence: sequence)
        report(isApplied ? .corrected(microseconds: Clock.now - time) : .notCorrected)
        try tell(.replacementFinished(applied: isApplied), sequence: sequence)
      case .switchLayout(let layout):
        report(.switchedLayout(selectLayout(layout)))
        try readMail()
      case .other: break
      }
    }
  }

  private func replace(_ replacement: Replacement, sequence: Int?) -> Bool {
    guard let sequence, let focus, isBeforeCaret(replacement, in: focus), reader.read() == focus,
      !hasPassed(since: sequence)
    else { return false }
    typer.erase(replacement.erase)
    typer.type(replacement.replacement)
    return true
  }

  /// Compares the text before the caret, where the control tells it.
  private func isBeforeCaret(_ replacement: Replacement, in focus: Focus) -> Bool {
    let length = replacement.expected.utf16.count
    for reading in 1...Self.readings {
      guard let text = reader.textBeforeCaret(in: focus.element, length: length) else {
        return !replacement.mustMatch
      }
      if text == replacement.expected { return true }
      if reading < Self.readings { usleep(Self.pause) }
    }
    return false
  }
}

extension KeyDown {
  /// Translates a key pressed in a control that is known to be no Password Field.
  init(_ key: TappedKey, positions: KeyPositions) {
    self.init(
      scanCode: positions.scanCode(of: key.keyCode), kind: KeyPositions.kind(of: key.keyCode),
      focusConfirmed: true, held: key.isHeld)
    shift = key.flags.contains(.maskShift)
    capsLock = key.flags.contains(.maskAlphaShift)
    altGr = key.flags.contains(.maskAlternate)
    control = key.flags.contains(.maskControl)
    windows = key.flags.contains(.maskCommand)
  }
}
