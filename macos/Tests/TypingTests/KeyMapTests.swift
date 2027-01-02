import EngineLibrary
import Testing
import Typing

/// Reads Key Maps of Layouts that come with macOS.
///
/// The characters are those of public Layouts, so a failure may name them.
@MainActor
struct KeyMapTests {
  private func layout(_ name: String) throws -> InstalledLayout {
    try #require(
      InputSource.all(includingDisabled: true).first { $0.id == "com.apple.keylayout.\(name)" }
    ).layout()
  }

  private func key(_ scanCode: UInt16, of layout: InstalledLayout) throws -> KeyMapEntry {
    try #require(layout.keys?.first { $0.scanCode == scanCode })
  }

  @Test func usLetterHasTextsWithShiftOptionAndCapsLock() throws {
    let layout = try layout("US")
    let a = try key(30, of: layout)

    #expect(layout.language == "en")
    #expect(layout.keys?.count == 48)
    #expect([a.normal, a.shifted, a.altGr, a.shiftedAltGr] == ["a", "A", "å", "Å"])
    #expect(a.capsLock)
    #expect(a.capsLocked == nil)
    #expect(a.capsLockedShifted == nil || a.capsLockedShifted == "A")
  }

  @Test func usDigitIgnoresCapsLock() throws {
    let one = try key(2, of: layout("US"))

    #expect([one.normal, one.shifted] == ["1", "!"])
    #expect(!one.capsLock)
    #expect(one.capsLocked == nil)
  }

  @Test func usDeadKeyCombinesWithTheNextLetter() throws {
    let layout = try layout("US")
    let e = try key(18, of: layout)
    let acute = try #require(layout.deadKeys?.first { $0.accent == "´" })

    #expect(e.altGr == "´")
    #expect(e.deadAltGr)
    #expect(!e.deadNormal)
    #expect(acute.combinations["e"] == "é")
    #expect(acute.combinations["E"] == "É")
    #expect(acute.combinations[" "] == "´")
    #expect(acute.combinations["q"] == nil)
  }

  @Test func russianAndUkrainianLetters() throws {
    let russian = try layout("Russian")
    let f = try key(33, of: russian)
    let bracket = try key(26, of: russian)
    #expect(russian.language == "ru")
    #expect([f.normal, f.shifted, bracket.normal, bracket.shifted] == ["а", "А", "х", "Х"])
    #expect(f.capsLock)

    let ukrainian = try layout("Ukrainian-PC")
    let s = try key(31, of: ukrainian)
    let quote = try key(40, of: ukrainian)
    #expect(ukrainian.language == "uk")
    #expect([s.normal, s.shifted, quote.normal] == ["і", "І", "є"])
  }

  @Test func polishLettersNeedOption() throws {
    let polish = try layout("PolishPro")
    let a = try key(30, of: polish)
    let x = try key(45, of: polish)

    #expect(polish.language == "pl")
    #expect([a.normal, a.altGr, a.shiftedAltGr, x.altGr] == ["a", "ą", "Ą", "ź"])
  }

  @Test func czechHasItsOwnCapsLockTextAndDeadKeysWithoutOption() throws {
    let czech = try layout("Czech")
    let two = try key(3, of: czech)
    let equal = try key(13, of: czech)
    let caron = try #require(czech.deadKeys?.first { $0.accent == "ˇ" })

    #expect(czech.language == "cs")
    #expect([two.normal, two.shifted, two.capsLocked] == ["ě", "2", "Ě"])
    // macOS types a plain apostrophe for the acute dead key and Space.
    #expect([equal.normal, equal.shifted] == ["'", "ˇ"])
    #expect(equal.deadNormal)
    #expect(equal.deadShifted)
    #expect(caron.combinations["c"] == "č")
    #expect(czech.deadKeys?.first { $0.accent == "'" }?.combinations["a"] == "á")
  }

  @Test func inputMethodHasNoKeys() throws {
    let source = try #require(
      InputSource.all(includingDisabled: true).first { $0.id.hasPrefix("com.apple.inputmethod.") })

    #expect(source.layout().keys == nil)
  }

  @Test func theEngineTakesEveryLayoutOfMacOS() throws {
    let engine = try Engine(start: StartMessage())
    for (index, source) in InputSource.all(includingDisabled: true).enumerated() {
      #expect(throws: Never.self, "\(source.id)") {
        try engine.handle(.layoutsInstalledChanged([source.layout()]), at: Int64(index + 1))
      }
    }
  }
}
