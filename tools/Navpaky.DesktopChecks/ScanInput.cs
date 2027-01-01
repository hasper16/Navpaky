using System.Runtime.InteropServices;
using Navpaky.Core.Detection;
using Windows.Win32;
using Windows.Win32.UI.Input.KeyboardAndMouse;

namespace Navpaky.DesktopChecks {
  // Sends keys by scan code alone, so Windows maps each through the Layout of the window, as for a
  // real keyboard. AltGr is the right Alt: Windows itself adds the left Ctrl to it.
  internal static class ScanInput {
    private const ushort _shift = 0x2A;
    private const ushort _control = 0x1D;
    private const ushort _alt = 0x38;
    private const ushort _k = 0x25;

    private static readonly TimeSpan _keyGap = TimeSpan.FromMilliseconds(40);

    // The left and the right key of each modifier.
    private static readonly VIRTUAL_KEY[] _modifiers = [
        VIRTUAL_KEY.VK_LSHIFT, VIRTUAL_KEY.VK_RSHIFT, VIRTUAL_KEY.VK_LCONTROL,
        VIRTUAL_KEY.VK_RCONTROL, VIRTUAL_KEY.VK_LMENU, VIRTUAL_KEY.VK_RMENU,
        VIRTUAL_KEY.VK_LWIN, VIRTUAL_KEY.VK_RWIN];

    // Codes of the modifiers Windows has down now, or "none".
    public static string ModifiersDown() {
      VIRTUAL_KEY[] down = [.. _modifiers.Where(key => PInvoke.GetAsyncKeyState((int)key) < 0)];
      return down.Length == 0 ? "none" : string.Join('/', down);
    }

    public static void Type(IEnumerable<Keystroke> keys) {
      foreach (Keystroke key in keys) {
        Send(Stroke(key));
        Thread.Sleep(_keyGap);
      }
    }

    public static void TypeAtOnce(IEnumerable<Keystroke> keys) {
      Send([.. keys.SelectMany(Stroke)]);
    }

    // The Hotkey of the scenarios, Ctrl+Alt+K, and keys right behind it in the same call, so they
    // reach Navpaky while it still corrects.
    public static void Hotkey(params IEnumerable<Keystroke> behind) {
      Send([.. HotkeyKeys(), .. behind.SelectMany(Stroke)]);
    }

    // AltGr goes down right behind the Hotkey and stays down after the letter, so it is held
    // from before the Correction to ReleaseAltGr.
    public static void HotkeyThenHoldAltGr(Keystroke letter) {
      Send([
          .. HotkeyKeys(),
          Key(_alt, up: false, extended: true),
          Key(letter.ScanCode, up: false),
          Key(letter.ScanCode, up: true)]);
    }

    public static void ReleaseAltGr() {
      Send([Key(_alt, up: true, extended: true)]);
    }

    private static INPUT[] HotkeyKeys() {
      return [
          Key(_control, up: false),
          Key(_alt, up: false),
          Key(_k, up: false),
          Key(_k, up: true),
          Key(_alt, up: true),
          Key(_control, up: true)];
    }

    private static INPUT[] Stroke(Keystroke key) {
      INPUT[] press = [Key(key.ScanCode, up: false), Key(key.ScanCode, up: true)];
      if (key.Shift) {
        press = [Key(_shift, up: false), .. press, Key(_shift, up: true)];
      }

      return key.AltGr
          ? [
              Key(_alt, up: false, extended: true),
              .. press,
              Key(_alt, up: true, extended: true)]
          : press;
    }

    private static INPUT Key(ushort scanCode, bool up, bool extended = false) {
      KEYBD_EVENT_FLAGS flags = KEYBD_EVENT_FLAGS.KEYEVENTF_SCANCODE;
      flags |= up ? KEYBD_EVENT_FLAGS.KEYEVENTF_KEYUP : 0;
      flags |= extended ? KEYBD_EVENT_FLAGS.KEYEVENTF_EXTENDEDKEY : 0;
      return new INPUT {
        type = INPUT_TYPE.INPUT_KEYBOARD,
        Anonymous = new INPUT._Anonymous_e__Union {
          ki = new KEYBDINPUT { wScan = scanCode, dwFlags = flags },
        },
      };
    }

    private static void Send(INPUT[] inputs) {
      PInvoke.SendInput(inputs, Marshal.SizeOf<INPUT>());
    }
  }
}
