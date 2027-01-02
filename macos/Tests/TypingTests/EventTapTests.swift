import Carbon
import CoreGraphics
import Foundation
import Testing

@testable import Typing

extension WithKeyboard {
  struct EventTapTests {
    private let link = TapLink()

    private func nextKey() throws -> TappedKey {
      try #require(link.arrived.wait(timeout: .now() + 5) == .success)
      return try #require(link.keys.pop()).key
    }

    @Test func keysArriveInTheirOrder() throws {
      let tap = EventTap()
      #expect(tap.start(link: link))
      defer { tap.stop() }
      // Keys that type nothing wherever the focus is.
      let keys = (0..<20).flatMap { _ in [kVK_F13, kVK_F14, kVK_F15] }

      Keyboard.type(keys, pause: 0)

      for key in keys {
        let down = try nextKey()
        let up = try nextKey()
        #expect([down.keyCode, up.keyCode] == [UInt16(key), UInt16(key)])
        #expect([down.phase, up.phase] == [.down, .up])
        #expect(down.time <= up.time)
      }
    }

    @Test func aStoppedTapReadsNothing() throws {
      let tap = EventTap()
      #expect(tap.start(link: link))
      tap.stop()

      Keyboard.type([kVK_F13])

      #expect(link.arrived.wait(timeout: .now() + 0.5) == .timedOut)
    }
  }
}

struct TapHandlerTests {
  private let link = TapLink()

  private func event(_ key: Int, mark: Int64 = 0) throws -> CGEvent {
    let event = try #require(
      CGEvent(keyboardEventSource: nil, virtualKey: CGKeyCode(key), keyDown: true))
    event.setIntegerValueField(.eventSourceUserData, value: mark)
    return event
  }

  @Test func passesItsOwnKeysOnWithoutReadingThem() throws {
    let handler = TapHandler(link: link)

    #expect(!handler.holds(.keyDown, try event(kVK_ANSI_G, mark: OwnMark.mark())))

    #expect(link.keys.pop() == nil)
  }

  @Test func holdsUntilTheKeyComesBack() throws {
    link.heldTriggerKeys.store(HeldTriggerKeys.space.rawValue, ordering: .relaxed)
    let handler = TapHandler(link: link)

    #expect(!handler.holds(.keyDown, try event(kVK_ANSI_G)))
    #expect(handler.holds(.keyDown, try event(kVK_Space)))
    #expect(link.heldSince.load(ordering: .relaxed) != 0)
    #expect(link.lastPassed.load(ordering: .relaxed) == 1)
    #expect(!handler.holds(.keyDown, try event(kVK_Space, mark: OwnMark.mark(sequence: 2))))
    #expect(link.heldSince.load(ordering: .relaxed) == 0)
    #expect(!handler.holds(.keyDown, try event(kVK_ANSI_G)))
  }

  @Test(arguments: [CGEventType.tapDisabledByTimeout, .tapDisabledByUserInput])
  func aTapThatMacOSTurnedOffComesBack(type: CGEventType) throws {
    link.heldTriggerKeys.store(HeldTriggerKeys.space.rawValue, ordering: .relaxed)
    let handler = TapHandler(link: link)
    var isOn = false
    handler.turnOn = { isOn = true }
    _ = handler.holds(.keyDown, try event(kVK_ANSI_G))
    _ = handler.holds(.keyDown, try event(kVK_Space))

    #expect(!handler.holds(type, try event(kVK_ANSI_G)))

    #expect(isOn)
    #expect(link.heldSince.load(ordering: .relaxed) == 0)
    _ = link.keys.pop()
    _ = link.keys.pop()
    #expect(link.keys.pop()?.key.phase == .lost)
  }

  @Test func medianIsBelowOneMillisecond() throws {
    let handler = TapHandler(link: link)
    let key = try event(kVK_ANSI_G)
    let times = (0..<1000).map { _ in
      let start = ContinuousClock.now
      _ = handler.holds(.keyDown, key)
      return ContinuousClock.now - start
    }.sorted()

    print("Callback of the tap: median \(times[500]), slowest \(times[999])")
    #expect(times[500] < .milliseconds(1))
  }
}
