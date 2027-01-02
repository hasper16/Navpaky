import Carbon
import EngineLibrary
import Foundation

/// Watches and switches the Layout, and reports both as events for the engine.
@MainActor
public final class LayoutMonitor {
  private let report: @MainActor (Event) -> Void
  private var active: String?

  /// Reports the installed Layouts and the active one, and then each change until the monitor is
  /// released.
  public init(report: @escaping @MainActor (Event) -> Void) {
    self.report = report
    observe(kTISNotifyEnabledKeyboardInputSourcesChanged) { $0.reportInstalled() }
    observe(kTISNotifySelectedKeyboardInputSourceChanged) { $0.reportActive(byUser: true) }
    reportInstalled()
    reportActive(byUser: false)
  }

  /// Switches to a Layout for the engine and returns whether macOS did it.
  public func select(_ id: String) -> Bool {
    guard let source = InputSource.all().first(where: { $0.id == id }), source.select() else {
      return false
    }
    reportChange(to: id, byUser: false)
    return true
  }

  private func observe(
    _ name: CFString, _ handler: @escaping @MainActor (LayoutMonitor) -> Void
  ) {
    DistributedNotificationCenter.default().addObserver(
      forName: Notification.Name(name as String), object: nil, queue: .main
    ) { [weak self] _ in
      MainActor.assumeIsolated {
        guard let self else { return }
        handler(self)
      }
    }
  }

  private func reportInstalled() {
    report(.layoutsInstalledChanged(InputSource.all().map { $0.layout() }))
  }

  private func reportActive(byUser: Bool) {
    guard let id = InputSource.active?.id else { return }
    reportChange(to: id, byUser: byUser)
  }

  /// macOS can tell of one switch twice, and tells of those made here too.
  private func reportChange(to id: String, byUser: Bool) {
    guard id != active else { return }
    active = id
    report(.layoutChanged(id, byUser: byUser))
  }
}
