using System.ComponentModel;
using System.Globalization;
using System.Runtime.InteropServices;
using Navpaky.Core.Detection;
using Navpaky.Core.Languages;
using Navpaky.Win32.Layouts;
using Windows.Win32;
using Windows.Win32.UI.Input.KeyboardAndMouse;

namespace Navpaky.Win32 {
  /// <summary>
  /// Reads what the printable keys of a Layout type, using <c>ToUnicodeEx</c>, and what its dead
  /// keys combine to, from its file (ADR 0006).
  /// </summary>
  public static class KeyMapReader {
    private const byte _keyDown = 0x80;
    private const byte _toggledOn = 0x01;

    // Bit 2 of ToUnicodeEx flags: leave the keyboard state alone, so a dead key read here does
    // not change the next character the user types.
    private const uint _keepKeyboardState = 0x4;

    /// <summary>
    /// Gets the scan codes of the 48 printable keys: the 47 keys of an ANSI keyboard, from the key
    /// left of 1 through the slash key, and the ISO key between Left Shift and Z.
    /// </summary>
    public static IReadOnlyList<ushort> PrintableScanCodes { get; } = [
        0x29, .. Range(0x02, 0x0D), .. Range(0x10, 0x1B), 0x2B, .. Range(0x1E, 0x28),
        .. Range(0x2C, 0x35), 0x56];

    /// <summary>
    /// Reads the printable keys of a Layout.
    /// </summary>
    /// <remarks>
    /// A Layout that is not loaded in the session is loaded for the read and unloaded afterwards.
    /// </remarks>
    /// <param name="layout">The Layout to read.</param>
    /// <param name="reportProblem">
    /// The sink for the reason why the combinations of the Layout's dead keys are unknown, or
    /// <see langword="null" />. It is called at most once. The default is
    /// <see langword="null" />.
    /// </param>
    /// <returns>The Key Map of the Layout.</returns>
    /// <exception cref="Win32Exception">Windows cannot load the Layout.</exception>
    public static KeyMap Read(
        LayoutId layout, Action<LayoutFileProblem>? reportProblem = null) {
      int loadedBefore = LoadedLayoutCount();
      string klid = layout.Value.ToString("X8", CultureInfo.InvariantCulture);
      using UnloadKeyboardLayoutSafeHandle hkl = PInvoke.LoadKeyboardLayout(
          klid, ACTIVATE_KEYBOARD_LAYOUT_FLAGS.KLF_NOTELLSHELL);
      if (hkl.IsInvalid) {
        throw new Win32Exception(Marshal.GetLastPInvokeError());
      }

      bool loadedHere = LoadedLayoutCount() > loadedBefore;
      try {
        KeyMapEntry[] keys = [.. PrintableScanCodes.Select(scanCode => ReadKey(hkl, scanCode))];
        return new KeyMap(layout, keys, ReadDeadKeys(layout, keys, reportProblem));
      } finally {
        // The handle unloads the Layout when disposed; keep a Layout the session already had.
        if (!loadedHere) {
          hkl.SetHandleAsInvalid();
        }
      }
    }

    /// <summary>
    /// Returns the text without the control characters some keys give, which are no text.
    /// </summary>
    internal static string Printable(string text) {
      return text.Any(char.IsControl) ? string.Concat(text.Where(c => !char.IsControl(c))) : text;
    }

    private static IEnumerable<ushort> Range(ushort first, ushort last) {
      return Enumerable.Range(first, last - first + 1).Select(code => (ushort)code);
    }

    // Most Layouts have no dead key, so their file is not opened at all.
    private static IReadOnlyList<DeadKey>? ReadDeadKeys(
        LayoutId layout, KeyMapEntry[] keys, Action<LayoutFileProblem>? reportProblem) {
      bool hasDeadKey = keys.Any(key =>
          key.DeadNormal || key.DeadShifted || key.DeadAltGr || key.DeadShiftedAltGr);
      if (!hasDeadKey) {
        return null;
      }

      IReadOnlyList<DeadKey>? deadKeys =
          LayoutFile.ReadDeadKeys(layout, keys, out LayoutFileProblem? problem);
      if (problem is { } reason) {
        reportProblem?.Invoke(reason);
      }

      return deadKeys;
    }

    private static int LoadedLayoutCount() {
      return PInvoke.GetKeyboardLayoutList([]);
    }

    private static KeyMapEntry ReadKey(SafeHandle hkl, ushort scanCode) {
      uint virtualKey = PInvoke.MapVirtualKeyEx(
          scanCode, MAP_VIRTUAL_KEY_TYPE.MAPVK_VSC_TO_VK, hkl);
      Layer plain = ReadLayer(hkl, virtualKey, scanCode, altGr: false);
      Layer altGr = ReadLayer(hkl, virtualKey, scanCode, altGr: true);
      return new KeyMapEntry(
          scanCode,
          plain.Normal.Text,
          plain.Shifted.Text,
          plain.CapsLock,
          plain.Normal.Dead,
          plain.Shifted.Dead,
          altGr.Normal.Text.Length == 0 ? null : altGr.Normal.Text,
          altGr.Shifted.Text.Length == 0 ? null : altGr.Shifted.Text,
          altGr.CapsLock,
          altGr.Normal.Dead,
          altGr.Shifted.Dead,
          plain.CapsLocked,
          plain.CapsLockedShifted,
          altGr.CapsLocked,
          altGr.CapsLockedShifted);
    }

    private static Layer ReadLayer(
        SafeHandle hkl, uint virtualKey, ushort scanCode, bool altGr) {
      (string Text, bool Dead) normal = Type(hkl, virtualKey, new(scanCode, false, false, altGr));
      (string Text, bool Dead) shifted = Type(hkl, virtualKey, new(scanCode, true, false, altGr));
      (string Text, bool Dead) locked = Type(hkl, virtualKey, new(scanCode, false, true, altGr));
      (string Text, bool Dead) lockedShifted =
          Type(hkl, virtualKey, new(scanCode, true, true, altGr));
      bool capsLock = locked.Text == shifted.Text && locked.Text != normal.Text;
      var (expected, expectedShifted) = capsLock ? (shifted, normal) : (normal, shifted);
      return new Layer(
          normal,
          shifted,
          capsLock,
          locked == expected ? null : locked.Text,
          lockedShifted == expectedShifted ? null : lockedShifted.Text);
    }

    private static (string Text, bool Dead) Type(
        SafeHandle hkl, uint virtualKey, Keystroke keystroke) {
      Span<byte> state = stackalloc byte[256];
      state.Clear();
      if (keystroke.Shift) {
        state[(int)VIRTUAL_KEY.VK_SHIFT] = _keyDown;
      }

      if (keystroke.CapsLock) {
        state[(int)VIRTUAL_KEY.VK_CAPITAL] = _toggledOn;
      }

      // Windows treats Ctrl+Alt as AltGr.
      if (keystroke.AltGr) {
        state[(int)VIRTUAL_KEY.VK_CONTROL] = _keyDown;
        state[(int)VIRTUAL_KEY.VK_MENU] = _keyDown;
      }

      Span<char> buffer = stackalloc char[8];
      int written = PInvoke.ToUnicodeEx(
          virtualKey, keystroke.ScanCode, state, buffer, _keepKeyboardState, hkl);
      return written < 0
          ? (buffer[..1].ToString(), true)
          : (Printable(buffer[..written].ToString()), false);
    }

    // What a key types with or without AltGr. The Caps Lock texts are there only when CapsLock
    // does not describe them.
    private sealed record Layer(
        (string Text, bool Dead) Normal,
        (string Text, bool Dead) Shifted,
        bool CapsLock,
        string? CapsLocked,
        string? CapsLockedShifted);
  }
}
