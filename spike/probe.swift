import AppKit
import Carbon

func prop(_ s: TISInputSource, _ k: CFString) -> String {
  guard let p = TISGetInputSourceProperty(s, k) else { return "nil" }
  return "\(Unmanaged<CFTypeRef>.fromOpaque(p).takeUnretainedValue())"
}
print("PROBE accessibility", AXIsProcessTrusted(), "listen", CGPreflightListenEventAccess(), "post", CGPreflightPostEventAccess(), "secure", IsSecureEventInputEnabled())
let all = TISCreateInputSourceList(nil, true).takeRetainedValue() as! [TISInputSource]
let on = TISCreateInputSourceList(nil, false).takeRetainedValue() as! [TISInputSource]
print("PROBE sources installed", all.count, "enabled", on.map { prop($0, kTISPropertyInputSourceID) })
for id in ["com.apple.keylayout.Russian", "com.apple.keylayout.US"] {
  guard let s = all.first(where: { prop($0, kTISPropertyInputSourceID) == id }) else { print("PROBE missing", id); continue }
  let data = TISGetInputSourceProperty(s, kTISPropertyUnicodeKeyLayoutData)
  print("PROBE", id, "enable", TISEnableInputSource(s), "select", TISSelectInputSource(s), "layout data", data != nil,
        "languages", prop(s, kTISPropertyInputSourceLanguages).prefix(40))
  RunLoop.current.run(until: Date().addingTimeInterval(0.5))
  print("PROBE current", prop(TISCopyCurrentKeyboardLayoutInputSource().takeRetainedValue(), kTISPropertyInputSourceID))
  if let data {
    let d = Unmanaged<CFData>.fromOpaque(data).takeUnretainedValue() as Data
    d.withUnsafeBytes { raw in
      var dead: UInt32 = 0; var n = 0; var c = [UniChar](repeating: 0, count: 8)
      let st = UCKeyTranslate(raw.baseAddress!.assumingMemoryBound(to: UCKeyboardLayout.self), 5, UInt16(kUCKeyActionDown), 0, UInt32(LMGetKbdType()), 1, &dead, 8, &n, &c)
      print("PROBE key 5 types", st, String(utf16CodeUnits: c, count: n), "keyboard type", LMGetKbdType())
    }
  }
}
var seen = 0
for (name, opt) in [("listen", CGEventTapOptions.listenOnly), ("filter", .defaultTap)] {
  seen = 0
  let tap = CGEvent.tapCreate(tap: .cgSessionEventTap, place: .headInsertEventTap, options: opt, eventsOfInterest: 1 << CGEventType.keyDown.rawValue, callback: { _, _, e, _ in
    seen += e.getIntegerValueField(.eventSourceUserData) == 0x4E41 ? 1 : 100; return Unmanaged.passUnretained(e) }, userInfo: nil)
  if let tap {
    CFRunLoopAddSource(CFRunLoopGetCurrent(), CFMachPortCreateRunLoopSource(nil, tap, 0), .commonModes)
    for _ in 0..<3 {
      let e = CGEvent(keyboardEventSource: nil, virtualKey: 0, keyDown: true)!
      e.setIntegerValueField(.eventSourceUserData, value: 0x4E41); e.post(tap: .cgSessionEventTap)
    }
    RunLoop.current.run(until: Date().addingTimeInterval(1))
    CFMachPortInvalidate(tap)
  }
  print("PROBE tap", name, tap != nil, "own events seen", seen)
}
