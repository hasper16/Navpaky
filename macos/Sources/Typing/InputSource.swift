import Carbon
import EngineLibrary
import Foundation

/// A Layout or input method of macOS.
///
/// The header of Text Input Sources allows its functions on the main thread only.
@MainActor
public struct InputSource {
  /// The Languages that the engine knows.
  static let languages: Set<String> = [
    "en", "ru", "uk", "be", "bg", "kk", "ka", "hy", "he", "pl", "cs", "el", "de", "es", "fr", "it",
    "pt", "tr", "sk", "hu", "ro", "lt",
  ]

  /// The name macOS gives the source, such as `com.apple.keylayout.Russian`.
  public let id: String

  private let source: TISInputSource

  private init?(_ source: TISInputSource) {
    guard let id = Self.property(kTISPropertyInputSourceID, of: source) as? String,
      Self.property(kTISPropertyInputSourceIsSelectCapable, of: source) as? Bool == true,
      Self.property(kTISPropertyInputSourceCategory, of: source) as? String
        == kTISCategoryKeyboardInputSource as String
    else { return nil }
    self.id = id
    self.source = source
  }

  /// Returns the keyboard sources the user enabled, or all that are installed, which costs memory.
  public static func all(includingDisabled: Bool = false) -> [InputSource] {
    let sources = TISCreateInputSourceList(nil, includingDisabled)?.takeRetainedValue()
    return (sources as? [TISInputSource] ?? []).compactMap(InputSource.init)
  }

  /// The source that the keyboard uses now.
  public static var active: InputSource? {
    (TISCopyCurrentKeyboardInputSource()?.takeRetainedValue()).flatMap(InputSource.init)
  }

  /// Makes an enabled source the active one and returns whether macOS did it.
  public static func select(_ id: String) -> Bool {
    all().first { $0.id == id }?.select() ?? false
  }

  /// Makes this source the active one and returns whether macOS did it.
  func select() -> Bool {
    TISSelectInputSource(source) == noErr
  }

  /// Returns the source with its Key Map, as the engine takes it.
  public func layout() -> InstalledLayout {
    let language = (Self.property(kTISPropertyInputSourceLanguages, of: source) as? [String])?
      .lazy.compactMap { $0.split(separator: "-").first.map(String.init) }
      .first(where: Self.languages.contains)
    guard let data = Self.property(kTISPropertyUnicodeKeyLayoutData, of: source) as? Data else {
      return InstalledLayout(id: id, language: language)
    }
    let map = KeyMapReader(
      layoutData: data, keyboardType: UInt32(LMGetKbdType()), positions: .ofThisKeyboard
    ).read()
    return InstalledLayout(id: id, language: language, keys: map.keys, deadKeys: map.deadKeys)
  }

  private static func property(_ key: CFString, of source: TISInputSource) -> CFTypeRef? {
    // Unsafe: the C function returns an untyped pointer to an object that `source` owns.
    guard let value = TISGetInputSourceProperty(source, key) else { return nil }
    return Unmanaged<CFTypeRef>.fromOpaque(value).takeUnretainedValue()
  }
}

extension KeyPositions {
  /// The table for the keyboard used last.
  @MainActor static var ofThisKeyboard: KeyPositions {
    KeyPositions(
      isISO: KBGetLayoutType(Int16(LMGetKbdType())) == PhysicalKeyboardLayoutType(kKeyboardISO))
  }
}
