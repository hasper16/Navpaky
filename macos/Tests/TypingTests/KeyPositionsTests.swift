import EngineLibrary
import Foundation
import Testing
import Typing

struct KeyPositionsTests {
  /// The rows of the key table in `docs/engine-library.md`: macOS number and scan code.
  private static func documented() throws -> [(keyCode: UInt16, scanCode: UInt16)] {
    let path = URL(filePath: #filePath)
      .appending(path: "../../../../docs/engine-library.md").standardizedFileURL
    return try String(contentsOf: path, encoding: .utf8)
      .matches(of: /\| (\d+) \| `kVK_\w+` \| (\d+) \|/)
      .map { (try #require(UInt16($0.2)), try #require(UInt16($0.1))) }
  }

  @Test func ansiKeysHaveTheDocumentedScanCodes() throws {
    let positions = KeyPositions(isISO: false)
    let rows = try Self.documented()

    #expect(rows.count == 52)
    for row in rows {
      #expect(positions.scanCode(of: row.keyCode) == row.scanCode, "macOS key \(row.keyCode)")
    }
  }

  @Test func isoKeyboardSwapsTheKeysLeftOf1AndLeftOfZ() throws {
    let positions = KeyPositions(isISO: true)

    for row in try Self.documented() {
      let expected: UInt16 =
        switch row.keyCode {
        case 10: 41
        case 50: 86
        default: row.scanCode
        }
      #expect(positions.scanCode(of: row.keyCode) == expected, "macOS key \(row.keyCode)")
    }
  }

  @Test func keysOutsideTheTableHaveNoScanCode() {
    #expect(KeyPositions(isISO: false).scanCode(of: 122) == 0)
  }

  @Test(
    arguments: [
      (0, .character), (10, .character), (82, .character), (49, .space), (36, .enter),
      (76, .enter), (48, .tab), (51, .backspace), (123, .navigation), (117, .navigation),
      (53, .navigation), (56, .modifier), (58, .modifier), (55, .modifier), (122, .other),
    ] as [(UInt16, KeyKind)])
  func kindOfAKey(keyCode: UInt16, kind: KeyKind) {
    #expect(KeyPositions.kind(of: keyCode) == kind)
  }

  @Test func everyPrintableKeyIsReadOnce() {
    for isISO in [false, true] {
      let scanCodes = KeyPositions(isISO: isISO).printableKeys.map(\.scanCode)
      #expect(scanCodes.count == 48)
      #expect(Set(scanCodes).count == 48)
    }
  }
}
