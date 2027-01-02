import AppKit
import Carbon
import EngineLibrary
import Foundation
import Synchronization

/// Corrects Words while it runs: the event tap, the worker with the engine, the watchdog and the
/// Layouts together.
@MainActor
public final class TypingProgram {
  /// Why the program does not read keys.
  public enum Stop: Equatable, Sendable {
    /// It was asked to stop.
    case asked

    /// The permission to hold and retype keys is missing.
    case noPermission

    /// The process that gives the keyboard back could not be started.
    case noGuard

    /// The engine failed.
    case engineFailed
  }

  /// What a running program consists of.
  private struct Parts {
    let tap: EventTap
    let watchdog: Watchdog
    let worker: WorkerThread
    let monitor: LayoutMonitor
    let timer: Timer
    let activation: any NSObjectProtocol
    let activity: any NSObjectProtocol
  }

  /// How often to look at the permission and at secure event input, in seconds.
  private static let checkPeriod: TimeInterval = 0.1

  /// Gets each step that was done.
  ///
  /// Called on the worker thread.
  private let report: @Sendable (TypingReport) -> Void

  /// Gets the reason when the program stops without being asked.
  private let stopped: (Stop) -> Void

  private let permissions: Permissions
  private let guardProgram: URL
  private var parts: Parts?
  private var wasSecure = false

  /// Creates a program that does nothing yet.
  ///
  /// `guardProgram` is the file of a program that calls `runAsGuardIfAsked`.
  public init(
    permissions: Permissions, guardProgram: URL,
    report: @escaping @Sendable (TypingReport) -> Void,
    stopped: @escaping (Stop) -> Void
  ) {
    self.permissions = permissions
    self.guardProgram = guardProgram
    self.report = report
    self.stopped = stopped
  }

  /// Whether keys are read.
  public var isRunning: Bool { parts != nil }

  /// Starts reading keys and returns what prevents it.
  ///
  /// Words are corrected from the report `started` on.
  public func start() -> Stop? {
    guard parts == nil else { return nil }
    guard isAllowed else { return .noPermission }
    let link = TapLink()
    let mailbox = Mailbox(arrived: link.arrived)
    let monitor = LayoutMonitor(report: mailbox.send)
    let worker = WorkerThread(
      link: link, mailbox: mailbox, positions: .ofThisKeyboard, report: report,
      selectLayout: { [weak monitor] id in
        guard let monitor else { return false }
        return DispatchQueue.main.sync { MainActor.assumeIsolated { monitor.select(id) } }
      },
      failed: { [weak self] in
        guard let self else { return }
        DispatchQueue.main.async { MainActor.assumeIsolated { self.end(.engineFailed) } }
      })
    let watchdog = Watchdog()
    let tap = EventTap()
    do {
      try watchdog.start(link: link, guardProgram: guardProgram)
    } catch {
      return .noGuard
    }
    guard tap.start(link: link) else {
      watchdog.stop()
      return .noPermission
    }
    worker.start()
    let timer = Timer.scheduledTimer(withTimeInterval: Self.checkPeriod, repeats: true) {
      [weak self] _ in
      MainActor.assumeIsolated { self?.check(mailbox) }
    }
    // Only a hint to ask early: whether a key may be read is asked again for each key.
    let activation = NSWorkspace.shared.notificationCenter.addObserver(
      forName: NSWorkspace.didActivateApplicationNotification, object: nil, queue: .main
    ) { _ in
      link.activations.add(1, ordering: .releasing)
      link.arrived.signal()
    }
    parts = Parts(
      tap: tap, watchdog: watchdog, worker: worker, monitor: monitor, timer: timer,
      activation: activation,
      // App Nap would slow the signs of life, and the guard would end a healthy program.
      activity: ProcessInfo.processInfo.beginActivity(
        options: .userInitiatedAllowingIdleSystemSleep, reason: "Correcting words while typing"))
    return nil
  }

  /// Stops reading keys; they reach applications untouched when this returns.
  public func stop() {
    end(.asked)
  }

  private var isAllowed: Bool {
    permissions.isGranted(for: .holdAndRetypeKeys)
      && permissions.isGranted(for: .readFocusedControl)
  }

  private func check(_ mailbox: Mailbox) {
    guard isAllowed else { return end(.noPermission) }
    // While a program protects a password, macOS gives the tap no keys.
    let isSecure = IsSecureEventInputEnabled()
    if isSecure, !wasSecure { mailbox.send(.focusLost) }
    wasSecure = isSecure
  }

  private func end(_ reason: Stop) {
    guard let parts else { return }
    self.parts = nil
    parts.timer.invalidate()
    ProcessInfo.processInfo.endActivity(parts.activity)
    NSWorkspace.shared.notificationCenter.removeObserver(parts.activation)
    parts.tap.stop()
    parts.worker.stop()
    parts.watchdog.stop()
    if reason != .asked { stopped(reason) }
  }
}

/// Runs a `TypingWorker` on a thread of its own.
private final class WorkerThread: Sendable {
  private let isStopping = Atomic<Bool>(false)
  private let link: TapLink
  private let body: @Sendable (WorkerThread) -> Void

  init(
    link: TapLink, mailbox: Mailbox, positions: KeyPositions,
    report: @escaping @Sendable (TypingReport) -> Void,
    selectLayout: @escaping @Sendable (String) -> Bool, failed: @escaping @Sendable () -> Void
  ) {
    self.link = link
    body = { thread in
      do throws(EngineError) {
        let worker = try TypingWorker(
          link: link, mailbox: mailbox, positions: positions, selectLayout: selectLayout,
          report: report)
        if !worker.run(isStopping: thread.isStopping) { failed() }
      } catch {
        report(.failed(error))
        failed()
      }
    }
  }

  func start() {
    let thread = Thread { self.body(self) }
    thread.qualityOfService = .userInteractive
    thread.start()
  }

  /// Lets the worker post the keys still held and end.
  ///
  /// It does not wait, because the worker may be waiting for the main thread.
  func stop() {
    isStopping.store(true, ordering: .releasing)
    link.arrived.signal()
  }
}
