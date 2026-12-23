using Navpaky.Core;
using Navpaky.Win32.Keyboard;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using Xunit;

namespace Navpaky.Win32.Tests.Keyboard {
  // Design D1 and D4: what the hook holds back while a Correction may be applied.
  public sealed class HoldGateTests {
    private const ushort _letterScan = 0x22;
    private const ushort _spaceScan = 0x39;
    private const ushort _zScan = 0x2C;
    private const ushort _ctrlScan = 0x1D;
    private const ushort _altScan = 0x38;

    // The left Ctrl that Windows adds to AltGr.
    private const ushort _addedCtrlScan = 0x21D;
    private const ushort _shiftScan = 0x2A;
    private const ushort _winScan = 0x5B;

    private readonly HoldGate _gate = new();
    private long _sequence;
    private long _tick = 1000;

    public HoldGateTests() {
      _gate.UsePolicy(new HookPolicy(
          [(ushort)VIRTUAL_KEY.VK_SPACE, (ushort)VIRTUAL_KEY.VK_RETURN],
          [_letterScan, _zScan],
          [_letterScan]));
    }

    [Fact]
    public void TriggerKeyAfterACharacterKeyIsHeld() {
      Letter();

      Assert.Equal(Holding.Held, Space());
    }

    [Fact]
    public void TriggerKeyAfterAnotherTriggerKeyPasses() {
      Letter();
      Space();
      _gate.Release(_sequence - 1);

      Assert.Equal(Holding.None, Space());
    }

    [Fact]
    public void KeyThatIsNoTriggerPassesAfterACharacterKey() {
      Letter();

      Assert.Equal(Holding.None, Down(VIRTUAL_KEY.VK_TAB, 0x0F));
    }

    [Fact]
    public void TriggerKeyWithCtrlPasses() {
      Letter();
      Down(VIRTUAL_KEY.VK_LCONTROL, _ctrlScan);

      Assert.Equal(Holding.None, Space());
    }

    [Fact]
    public void ShiftBetweenTheCharacterAndTheTriggerKeepsTheHold() {
      Letter();
      Down(VIRTUAL_KEY.VK_LSHIFT, 0x2A);

      Assert.Equal(Holding.Held, Space());
    }

    [Fact]
    public void LetterTypedWithCtrlIsNoCharacter() {
      Down(VIRTUAL_KEY.VK_LCONTROL, _ctrlScan);
      Letter();
      Up(VIRTUAL_KEY.VK_LCONTROL, _ctrlScan);

      Assert.Equal(Holding.None, Space());
    }

    [Fact]
    public void EveryKeyEventIsHeldUntilTheWorkerReleasesTheLastHeldOne() {
      Letter();
      Space();
      Holding up = Up(VIRTUAL_KEY.VK_SPACE, _spaceScan);
      Holding next = Letter();

      Assert.Equal((Holding.Held, Holding.Held), (up, next));
    }

    [Fact]
    public void ReleasingAnEarlierHeldKeyKeepsHolding() {
      Letter();
      Space();
      long space = _sequence - 1;
      Letter();

      _gate.Release(space);

      Assert.Equal(Holding.Held, Letter());
    }

    [Fact]
    public void ReleasingTheLastHeldKeyEndsTheHold() {
      Letter();
      Space();
      Letter();
      _gate.Release(_sequence - 1);

      Assert.Equal(Holding.None, Down(VIRTUAL_KEY.VK_TAB, 0x0F));
    }

    [Fact]
    public void KeyLaterThan150MillisecondsIntoTheHoldOpensTheValve() {
      Letter();
      Space();
      _tick += 151;

      Holding late = Letter();

      Assert.Equal(Holding.None, late);
      Assert.Equal(1, _gate.Timeouts);
    }

    [Fact]
    public void OpenValveLetsKeysPassUntilTheWorkerCatchesUp() {
      Letter();
      Space();
      _tick += 151;
      Letter();

      Holding trigger = Space();

      Assert.Equal(Holding.None, trigger);
      Assert.Equal(1, _gate.Timeouts);
    }

    [Fact]
    public void KeyWithin150MillisecondsStaysHeld() {
      Letter();
      Space();
      _tick += 150;

      Assert.Equal(Holding.Held, Letter());
      Assert.Equal(0, _gate.Timeouts);
    }

    // Fix 2.2 of add-final-acceptance: keys wait for a replacement typed in parts.
    [Fact]
    public void WorkerProgressKeepsTheHoldPast150Milliseconds() {
      Letter();
      Space();
      _tick += 100;
      _gate.NoteProgress(_tick);
      _tick += 100;

      Assert.Equal(Holding.Held, Letter());
      Assert.Equal(0, _gate.Timeouts);
    }

    [Fact]
    public void ValveOpens150MillisecondsAfterTheLastProgress() {
      Letter();
      Space();
      _gate.NoteProgress(_tick + 100);
      _tick += 251;

      Assert.Equal(Holding.None, Letter());
      Assert.Equal(1, _gate.Timeouts);
    }

    [Fact]
    public void FullRingNeverHolds() {
      Letter();

      Assert.Equal(Holding.None, Space(hasRoom: false));
    }

    [Fact]
    public void WithoutAPolicyNothingIsHeld() {
      var gate = new HoldGate();
      gate.Judge(RawInputKind.KeyDown, 0x47, _letterScan, false, 0, _tick, true);

      Holding space = gate.Judge(
          RawInputKind.KeyDown, (ushort)VIRTUAL_KEY.VK_SPACE, _spaceScan, false, 1, _tick, true);

      Assert.Equal(Holding.None, space);
    }

    [Fact]
    public void ClickDuringTheHoldComesAfterTheHeldKey() {
      Letter();
      Space();
      long space = _sequence - 1;

      _gate.NoteClick(_sequence++);

      Assert.True(_gate.ClickedAfter(space));
    }

    [Fact]
    public void ClickBeforeTheTriggerKeyDoesNotCount() {
      _gate.NoteClick(_sequence++);
      Letter();
      Space();

      Assert.False(_gate.ClickedAfter(_sequence - 1));
    }

    [Fact]
    public void CtrlZRightAfterTheArmedTriggerIsAnUndoRequest() {
      ArmedCorrection();
      Down(VIRTUAL_KEY.VK_LCONTROL, _ctrlScan);

      Assert.Equal(Holding.UndoRequest, Down(VIRTUAL_KEY.VK_Z, _zScan));
    }

    [Fact]
    public void CtrlZAfterAnotherKeyPasses() {
      ArmedCorrection();
      Letter();
      Down(VIRTUAL_KEY.VK_LCONTROL, _ctrlScan);

      Assert.Equal(Holding.None, Down(VIRTUAL_KEY.VK_Z, _zScan));
    }

    [Fact]
    public void CtrlAltZPasses() {
      ArmedCorrection();
      Down(VIRTUAL_KEY.VK_LCONTROL, _ctrlScan);
      Down(VIRTUAL_KEY.VK_LMENU, 0x38);

      Assert.Equal(Holding.None, Down(VIRTUAL_KEY.VK_Z, _zScan));
    }

    [Fact]
    public void ZWithoutCtrlPasses() {
      ArmedCorrection();

      Assert.Equal(Holding.None, Down(VIRTUAL_KEY.VK_Z, _zScan));
    }

    [Fact]
    public void CtrlZWithNothingArmedPasses() {
      Down(VIRTUAL_KEY.VK_LCONTROL, _ctrlScan);

      Assert.Equal(Holding.None, Down(VIRTUAL_KEY.VK_Z, _zScan));
    }

    [Fact]
    public void ComboHotkeyIsHeldAsAHotkey() {
      _gate.UseHotkey(new HotkeyDetector(Hotkey.WinSpace, _ => true));
      Down(VIRTUAL_KEY.VK_LWIN, _winScan);

      Assert.Equal(Holding.Hotkey, Space());
    }

    [Fact]
    public void WinReleaseWaitsBehindTheHotkey() {
      // The worker injects the masking key first, so Start does not open.
      _gate.UseHotkey(new HotkeyDetector(Hotkey.WinSpace, _ => true));
      Down(VIRTUAL_KEY.VK_LWIN, _winScan);
      Space();

      Assert.Equal(Holding.Swallowed, Up(VIRTUAL_KEY.VK_SPACE, _spaceScan));
      Assert.Equal(Holding.Held, Up(VIRTUAL_KEY.VK_LWIN, _winScan));
    }

    [Fact]
    public void SwallowedKeyStartsNoHold() {
      _gate.UseHotkey(new HotkeyDetector(Hotkey.CtrlSpace, _ => true));
      Down(VIRTUAL_KEY.VK_LCONTROL, _ctrlScan);
      Space();
      _gate.Release(_sequence - 1);
      Up(VIRTUAL_KEY.VK_SPACE, _spaceScan);

      Assert.Equal(Holding.None, Up(VIRTUAL_KEY.VK_LCONTROL, _ctrlScan));
    }

    [Fact]
    public void SecondTapOfADoubleTapIsHeldToGoOnLater() {
      _gate.UseHotkey(new HotkeyDetector(Hotkey.DoubleShift, _ => true));
      Down(VIRTUAL_KEY.VK_LSHIFT, _shiftScan);
      Up(VIRTUAL_KEY.VK_LSHIFT, _shiftScan);
      Down(VIRTUAL_KEY.VK_LSHIFT, _shiftScan);

      Assert.Equal(Holding.HotkeyTap, Up(VIRTUAL_KEY.VK_LSHIFT, _shiftScan));
    }

    [Fact]
    public void CtrlZAfterAManualCorrectionByDoubleTapIsAnUndoRequest() {
      _gate.UseHotkey(new HotkeyDetector(Hotkey.DoubleShift, _ => true));
      Down(VIRTUAL_KEY.VK_LSHIFT, _shiftScan);
      Up(VIRTUAL_KEY.VK_LSHIFT, _shiftScan);
      Down(VIRTUAL_KEY.VK_LSHIFT, _shiftScan);
      Up(VIRTUAL_KEY.VK_LSHIFT, _shiftScan);
      long tap = _sequence - 1;
      _gate.Release(tap);
      _gate.ArmUndo(tap);
      Down(VIRTUAL_KEY.VK_LCONTROL, _ctrlScan);

      Assert.Equal(Holding.UndoRequest, Down(VIRTUAL_KEY.VK_Z, _zScan));
    }

    [Fact]
    public void SwallowedRepeatKeepsTheUndoArmedForTheHotkey() {
      _gate.UseHotkey(new HotkeyDetector(Hotkey.CtrlSpace, _ => true));
      Down(VIRTUAL_KEY.VK_LCONTROL, _ctrlScan);
      Space();
      long press = _sequence - 1;
      _gate.Release(press);
      _gate.ArmUndo(press);
      Space();
      Up(VIRTUAL_KEY.VK_SPACE, _spaceScan);

      Assert.Equal(Holding.UndoRequest, Down(VIRTUAL_KEY.VK_Z, _zScan));
    }

    [Fact]
    public void HotkeyWithAFullQueuePasses() {
      _gate.UseHotkey(new HotkeyDetector(Hotkey.CtrlSpace, _ => true));
      Down(VIRTUAL_KEY.VK_LCONTROL, _ctrlScan);

      Assert.Equal(Holding.None, Space(hasRoom: false));
    }

    [Fact]
    public void TriggerKeyAfterAnAltGrLetterIsHeld() {
      AltGr(() => Letter());

      Assert.Equal(Holding.Held, Space());
    }

    [Fact]
    public void TriggerKeyAfterAltGrWithAKeyThatTypesNothingPasses() {
      AltGr(() => Down(VIRTUAL_KEY.VK_Z, _zScan));

      Assert.Equal(Holding.None, Space());
    }

    [Fact]
    public void TriggerKeyWithAltGrDownPasses() {
      Holding space = Holding.Held;
      AltGr(() => {
        Letter();
        space = Space();
      });

      Assert.Equal(Holding.None, space);
    }

    [Fact]
    public void LeftCtrlWithLeftAltIsAShortcutWhereAltGrTypes() {
      Down(VIRTUAL_KEY.VK_LCONTROL, _ctrlScan);
      Down(VIRTUAL_KEY.VK_LMENU, _altScan);
      Letter();
      Up(VIRTUAL_KEY.VK_LMENU, _altScan);
      Up(VIRTUAL_KEY.VK_LCONTROL, _ctrlScan);

      Assert.Equal(Holding.None, Space());
    }

    // Sending held keys on makes Windows report the added Ctrl again, after AltGr went up.
    [Fact]
    public void AddedCtrlWithoutAltGrIsNoCtrl() {
      Down(VIRTUAL_KEY.VK_LCONTROL, _addedCtrlScan);
      Letter();

      Assert.Equal(Holding.Held, Space());
    }

    [Fact]
    public void HotkeyLeavesAltGrLettersAlone() {
      _gate.UseHotkey(new HotkeyDetector(CtrlAlt(VIRTUAL_KEY.VK_G), _ => true));
      Holding letter = Holding.Hotkey;
      AltGr(() => letter = Letter());

      Assert.Equal(Holding.None, letter);
    }

    [Fact]
    public void HotkeyFiresWithAltGrAndAKeyThatTypesNothing() {
      _gate.UseHotkey(new HotkeyDetector(CtrlAlt(VIRTUAL_KEY.VK_Z), _ => true));
      Holding key = Holding.None;
      AltGr(() => key = Down(VIRTUAL_KEY.VK_Z, _zScan));

      Assert.Equal(Holding.Hotkey, key);
    }

    [Fact]
    public void JudgingAllocatesNothing() {
      _gate.UseHotkey(new HotkeyDetector(CtrlAlt(VIRTUAL_KEY.VK_G), _ => true));
      TypeAltGrWord();

      long before = GC.GetAllocatedBytesForCurrentThread();
      for (int i = 0; i < 100; i++) {
        TypeAltGrWord();
      }

      Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    private static Hotkey CtrlAlt(VIRTUAL_KEY key) {
      return Hotkey.Custom(KeyModifiers.Control | KeyModifiers.Alt, (ushort)key);
    }

    private void TypeAltGrWord() {
      Letter();
      PressAltGr();
      Letter();
      ReleaseAltGr();
      Space();
      _gate.Release(_sequence);
    }

    private void AltGr(Action keys) {
      PressAltGr();
      keys();
      ReleaseAltGr();
    }

    private void PressAltGr() {
      Down(VIRTUAL_KEY.VK_LCONTROL, _addedCtrlScan);
      Down(VIRTUAL_KEY.VK_RMENU, _altScan);
    }

    private void ReleaseAltGr() {
      Up(VIRTUAL_KEY.VK_LCONTROL, _addedCtrlScan);
      Up(VIRTUAL_KEY.VK_RMENU, _altScan);
    }

    // A Word, a held Space the worker corrected and released, and the Undo armed for it.
    private void ArmedCorrection() {
      Letter();
      Space();
      long trigger = _sequence - 1;
      _gate.Release(trigger);
      _gate.ArmUndo(trigger);
      Up(VIRTUAL_KEY.VK_SPACE, _spaceScan);
    }

    private Holding Letter() {
      Holding holding = Down((VIRTUAL_KEY)0x47, _letterScan);
      Up((VIRTUAL_KEY)0x47, _letterScan);
      return holding;
    }

    private Holding Space(bool hasRoom = true) {
      return Judge(RawInputKind.KeyDown, VIRTUAL_KEY.VK_SPACE, _spaceScan, hasRoom);
    }

    private Holding Down(VIRTUAL_KEY key, ushort scanCode) {
      return Judge(RawInputKind.KeyDown, key, scanCode, hasRoom: true);
    }

    private Holding Up(VIRTUAL_KEY key, ushort scanCode) {
      return Judge(RawInputKind.KeyUp, key, scanCode, hasRoom: true);
    }

    private Holding Judge(RawInputKind kind, VIRTUAL_KEY key, ushort scanCode, bool hasRoom) {
      return _gate.Judge(kind, (ushort)key, scanCode, false, _sequence++, _tick, hasRoom);
    }
  }
}
