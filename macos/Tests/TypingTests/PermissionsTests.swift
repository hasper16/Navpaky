import Foundation
import Testing
import Typing

/// Stands in for macOS, whose answers on a runner are always "granted".
private final class FakeAccess: SystemAccess {
  let version: OperatingSystemVersion
  let canPostKeys: Bool
  let isTrusted: Bool
  private(set) var requests: [String] = []

  init(_ major: Int = 26, _ minor: Int = 0, canPostKeys: Bool = false, isTrusted: Bool = false) {
    version = OperatingSystemVersion(majorVersion: major, minorVersion: minor, patchVersion: 0)
    self.canPostKeys = canPostKeys
    self.isTrusted = isTrusted
  }

  func requestPostingKeys() { requests.append("post") }
  func requestTrust() { requests.append("trust") }
}

@MainActor
struct PermissionsTests {
  @Test(arguments: [
    (14, 0, "Accessibility"),
    (26, 7, "Accessibility"),
    (27, 0, "Device Control and Data Access"),
    (27, 2, "Device Control and Data Access"),
    (27, 3, "System & App Protection Override"),
    (28, 0, "System & App Protection Override"),
  ])
  func settingIsNamedAsTheRunningVersionDoes(major: Int, minor: Int, name: String) {
    #expect(Permissions(FakeAccess(major, minor)).settingName == name)
  }

  @Test(arguments: [(false, false), (true, false), (false, true), (true, true)])
  func eachStepNeedsItsOwnPermission(canPostKeys: Bool, isTrusted: Bool) {
    let permissions = Permissions(FakeAccess(canPostKeys: canPostKeys, isTrusted: isTrusted))

    #expect(permissions.isGranted(for: .holdAndRetypeKeys) == canPostKeys)
    #expect(permissions.isGranted(for: .readFocusedControl) == isTrusted)
    #expect(permissions.isGranted(for: .switchLayouts))
  }

  @Test func asksOnlyForWhatIsMissing() {
    let access = FakeAccess(canPostKeys: true)
    let permissions = Permissions(access)
    #expect(access.requests.isEmpty)

    for step in Permissions.Step.allCases {
      permissions.request(for: step)
    }

    #expect(access.requests == ["trust"])
  }
}
