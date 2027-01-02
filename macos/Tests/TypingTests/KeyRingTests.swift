import CoreGraphics
import Foundation
import Testing

@testable import Typing

struct KeyRingTests {
  @Test func givesKeysBackAsTheyWere() {
    let ring = KeyRing(capacity: 4)
    var key = TappedKey(
      phase: .up, keyCode: 126, flags: [.maskShift, .maskCommand], time: 1 << 52)
    key.isHeld = true
    key.isRepeat = true

    #expect(ring.push(key) == 1)
    #expect(ring.push(TappedKey(phase: .click, time: 7)) == 2)

    let first = ring.pop()
    #expect(first?.sequence == 1)
    #expect(first?.key == key)
    #expect(ring.pop()?.key == TappedKey(phase: .click, time: 7))
    #expect(ring.pop() == nil)
  }

  @Test func forgetsReadKeysWithTheNextOne() {
    let ring = KeyRing(capacity: 4)
    for _ in 0..<3 { _ = ring.push(TappedKey(phase: .down, keyCode: 5, time: 1)) }
    while ring.pop() != nil {}

    _ = ring.push(TappedKey(phase: .click, time: 2))

    #expect(ring.slots.count { $0.packed.load(ordering: .relaxed) != 0 } == 1)
  }

  @Test func refusesAKeyWhenFull() {
    let ring = KeyRing(capacity: 2)
    let key = TappedKey(phase: .down, keyCode: 1, time: 1)

    #expect(ring.push(key) != nil)
    #expect(ring.push(key) != nil)
    #expect(ring.push(key) == nil)
    _ = ring.pop()
    #expect(ring.push(key) == 3)
  }

  @Test(.timeLimit(.minutes(1))) func keepsTheOrderBetweenTwoThreads() {
    let ring = KeyRing(capacity: 64)
    let count: Int64 = 100_000
    Thread.detachNewThread {
      var time: Int64 = 1
      while time <= count {
        if ring.push(TappedKey(phase: .down, keyCode: UInt16(time % 128), time: time)) != nil {
          time += 1
        }
      }
    }

    var wrong = 0
    var expected: Int64 = 1
    while expected <= count {
      guard let (_, key) = ring.pop() else { continue }
      if key.time != expected || key.keyCode != UInt16(expected % 128) { wrong += 1 }
      expected += 1
    }
    #expect(wrong == 0)
  }
}
