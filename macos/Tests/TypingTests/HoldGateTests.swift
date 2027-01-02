import CoreGraphics
import EngineLibrary
import Testing

@testable import Typing

final class HoldGateTests {
  private static let g: UInt16 = 5
  private static let space: UInt16 = 49

  private var gate = HoldGate()

  private func holds(
    _ keyCode: UInt16, _ phase: TappedKey.Phase = .down, flags: CGEventFlags = [], at sequence: Int,
    triggers: HeldTriggerKeys = [.space]
  ) -> Bool {
    gate.holds(
      TappedKey(phase: phase, keyCode: keyCode, flags: flags, time: 1), sequence: sequence,
      triggers: triggers)
  }

  @Test func holdsATriggerKeyAfterALetter() {
    #expect(!holds(Self.g, at: 1))
    #expect(holds(Self.space, at: 2))
  }

  @Test func letsATriggerKeyThroughThatTheEngineDoesNotWantOrThatEndsNoWord() {
    #expect(!holds(Self.space, at: 1))
    #expect(!holds(Self.g, at: 2))
    #expect(!holds(Self.space, at: 3, triggers: [.enter]))
  }

  @Test(arguments: [CGEventFlags.maskCommand, .maskControl, .maskAlternate])
  func letsShortcutsThrough(flags: CGEventFlags) {
    #expect(!holds(Self.g, at: 1))
    #expect(!holds(Self.space, flags: flags, at: 2))
    #expect(!holds(Self.g, flags: .maskCommand, at: 3))
    #expect(!holds(Self.space, at: 4))
  }

  @Test func holdsEveryKeyUntilTheLastHeldOneCameBack() {
    _ = holds(Self.g, at: 1)
    _ = holds(Self.space, at: 2)
    #expect(holds(Self.g, .up, at: 3))
    #expect(holds(Self.g, at: 4))

    gate.ownKeyPassed(sequence: 2)
    #expect(gate.isHolding)
    #expect(holds(Self.g, .up, at: 5))

    gate.ownKeyPassed(sequence: 5)
    #expect(!gate.isHolding)
    #expect(!holds(Self.g, at: 6))
  }

  @Test func modifiersDoNotEndTheWord() {
    _ = holds(Self.g, at: 1)
    #expect(!holds(56, .modifiers, at: 2))
    #expect(holds(Self.space, at: 3))
  }
}
