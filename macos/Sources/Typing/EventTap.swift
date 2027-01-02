import CoreGraphics
import EngineLibrary
import Foundation
import Synchronization

/// Reads the user's keys and clicks on a thread of its own, and holds keys for the worker.
final class EventTap: Sendable {
  private static let types: [CGEventType] = [
    .keyDown, .keyUp, .flagsChanged, .leftMouseDown, .rightMouseDown, .otherMouseDown,
  ]

  /// How long the thread reads before it looks whether to stop.
  private static let slice: CFTimeInterval = 0.05

  private let isStopping = Atomic<Bool>(false)
  private let hasStarted = Atomic<Bool>(false)
  private let answered = DispatchSemaphore(value: 0)
  private let ended = DispatchSemaphore(value: 0)

  /// Starts reading and returns whether macOS allows the tap.
  func start(link: TapLink) -> Bool {
    let thread = Thread { self.run(link: link) }
    thread.qualityOfService = .userInteractive
    thread.start()
    answered.wait()
    return hasStarted.load(ordering: .acquiring)
  }

  /// Removes the tap; keys reach applications untouched when this returns.
  func stop() {
    isStopping.store(true, ordering: .releasing)
    ended.wait()
    ended.signal()
  }

  private func run(link: TapLink) {
    defer { ended.signal() }
    let handler = TapHandler(link: link)
    let mask = Self.types.reduce(CGEventMask(0)) { $0 | CGEventMask(1) << $1.rawValue }
    // Unsafe: the C callback gets the handler as a pointer. The handler lives until the tap is
    // invalid, and both are used on this thread only.
    let tap = CGEvent.tapCreate(
      tap: .cgSessionEventTap, place: .headInsertEventTap, options: .defaultTap,
      eventsOfInterest: mask,
      callback: { _, type, event, handler in
        guard let handler else { return Unmanaged.passUnretained(event) }
        return Unmanaged<TapHandler>.fromOpaque(handler).takeUnretainedValue().holds(type, event)
          ? nil : Unmanaged.passUnretained(event)
      },
      userInfo: Unmanaged.passUnretained(handler).toOpaque())
    hasStarted.store(tap != nil, ordering: .releasing)
    answered.signal()
    guard let tap else { return }
    handler.turnOn = { CGEvent.tapEnable(tap: tap, enable: true) }
    CFRunLoopAddSource(
      CFRunLoopGetCurrent(), CFMachPortCreateRunLoopSource(nil, tap, 0), .defaultMode)
    withExtendedLifetime(handler) {
      while !isStopping.load(ordering: .acquiring) {
        CFRunLoopRunInMode(.defaultMode, Self.slice, false)
      }
      CFMachPortInvalidate(tap)
    }
  }
}

/// Handles each event of the tap; used on the tap thread only.
final class TapHandler {
  /// Turns the tap on again after macOS turned it off.
  var turnOn: () -> Void = {}

  private let link: TapLink
  private var gate = HoldGate()

  /// Whether keys were missed because the queue was full.
  private var hasMissed = false

  init(link: TapLink) {
    self.link = link
  }

  /// Copies an event for the worker and returns whether to keep it from the application.
  func holds(_ type: CGEventType, _ event: CGEvent) -> Bool {
    let now = Clock.now
    let phase: TappedKey.Phase
    switch type {
    case .tapDisabledByTimeout, .tapDisabledByUserInput:
      gate.reset()
      link.heldSince.store(0, ordering: .releasing)
      send(TappedKey(phase: .lost, time: now))
      turnOn()
      return false
    case .keyDown: phase = .down
    case .keyUp: phase = .up
    case .flagsChanged: phase = .modifiers
    default:
      if let sequence = send(TappedKey(phase: .click, time: now)) {
        link.lastPassed.store(sequence, ordering: .releasing)
      }
      return false
    }

    if let own = OwnMark.sequence(of: event.getIntegerValueField(.eventSourceUserData)) {
      if own != 0, gate.isHolding {
        gate.ownKeyPassed(sequence: own)
        link.heldSince.store(gate.isHolding ? now : 0, ordering: .releasing)
      }
      return false
    }

    var key = TappedKey(
      phase: phase,
      keyCode: UInt16(truncatingIfNeeded: event.getIntegerValueField(.keyboardEventKeycode)),
      flags: event.flags,
      time: now,
      isRepeat: event.getIntegerValueField(.keyboardEventAutorepeat) != 0)
    let wasHolding = gate.isHolding
    key.isHeld = gate.holds(
      key, sequence: link.keys.nextSequence,
      triggers: HeldTriggerKeys(rawValue: link.heldTriggerKeys.load(ordering: .acquiring)))
    guard let sequence = send(key) else {
      // The worker does not know this key, so it would never come back.
      gate.reset()
      return false
    }
    if phase == .down, !key.isHeld { link.lastPassed.store(sequence, ordering: .releasing) }
    if key.isHeld, !wasHolding { link.heldSince.store(now, ordering: .releasing) }
    return key.isHeld
  }

  @discardableResult
  private func send(_ key: TappedKey) -> Int? {
    if hasMissed {
      guard link.keys.push(TappedKey(phase: .lost, time: key.time)) != nil else { return nil }
      link.arrived.signal()
      hasMissed = false
    }
    let sequence = link.keys.push(key)
    hasMissed = sequence == nil
    if sequence != nil { link.arrived.signal() }
    return sequence
  }
}
