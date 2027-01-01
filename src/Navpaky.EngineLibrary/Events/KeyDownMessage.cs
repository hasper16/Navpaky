using Navpaky.Core;
using Navpaky.Core.Detection;

namespace Navpaky.EngineLibrary.Events {
  internal sealed record KeyDownMessage(
      long Time,
      ushort ScanCode,
      KeyKind Kind,
      bool Shift,
      bool CapsLock,
      bool AltGr,
      bool Control,
      bool Alt,
      bool Windows,
      bool FocusConfirmed,
      bool Held) : EventMessage(Time) {
    protected override InputEvent ToEvent(TimeSpan time, LayoutNumbers layouts) {
      KeyModifiers modifiers = (Shift ? KeyModifiers.Shift : KeyModifiers.None)
          | (Control ? KeyModifiers.Control : KeyModifiers.None)
          | (Alt ? KeyModifiers.Alt : KeyModifiers.None)
          | (Windows ? KeyModifiers.Windows : KeyModifiers.None);
      var keystroke = new Keystroke(ScanCode, Shift, CapsLock, AltGr);
      return new KeyDown(time, keystroke, Kind, modifiers, FocusConfirmed, Held);
    }
  }
}
