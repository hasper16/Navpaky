using System.Text.Json.Serialization;

namespace Navpaky.Core.Detection {
  /// <summary>
  /// Holds what one key types in a Layout without and with Shift, AltGr and Caps Lock.
  /// </summary>
  /// <param name="ScanCode">The scan code of the key.</param>
  /// <param name="Normal">The text the key types without Shift.</param>
  /// <param name="Shifted">The text the key types with Shift.</param>
  /// <param name="CapsLock">
  /// <see langword="true" /> if Caps Lock swaps the two texts, as it does for letters; otherwise,
  /// <see langword="false" />.
  /// </param>
  /// <param name="DeadNormal">
  /// <see langword="true" /> if the key is a dead key without Shift; otherwise,
  /// <see langword="false" />.
  /// </param>
  /// <param name="DeadShifted">
  /// <see langword="true" /> if the key is a dead key with Shift; otherwise,
  /// <see langword="false" />.
  /// </param>
  /// <param name="AltGr">
  /// The text the key types with AltGr, or <see langword="null" /> when it types none. The default
  /// is <see langword="null" />.
  /// </param>
  /// <param name="ShiftedAltGr">
  /// The text the key types with Shift and AltGr, or <see langword="null" /> when it types none.
  /// The default is <see langword="null" />.
  /// </param>
  /// <param name="CapsLockAltGr">
  /// <see langword="true" /> if Caps Lock swaps the two AltGr texts; otherwise,
  /// <see langword="false" />. The default is <see langword="false" />.
  /// </param>
  /// <param name="DeadAltGr">
  /// <see langword="true" /> if the key is a dead key with AltGr; otherwise,
  /// <see langword="false" />. The default is <see langword="false" />.
  /// </param>
  /// <param name="DeadShiftedAltGr">
  /// <see langword="true" /> if the key is a dead key with Shift and AltGr; otherwise,
  /// <see langword="false" />. The default is <see langword="false" />.
  /// </param>
  /// <param name="CapsLocked">
  /// The text the key types with Caps Lock on, or <see langword="null" /> when
  /// <paramref name="CapsLock" /> describes it. Czech types "ě", "2" with Shift and "Ě" with Caps
  /// Lock. The default is <see langword="null" />.
  /// </param>
  /// <param name="CapsLockedShifted">
  /// The same for Caps Lock with Shift. The default is <see langword="null" />.
  /// </param>
  /// <param name="CapsLockedAltGr">
  /// The same for Caps Lock with AltGr. The default is <see langword="null" />.
  /// </param>
  /// <param name="CapsLockedShiftedAltGr">
  /// The same for Caps Lock with Shift and AltGr. The default is <see langword="null" />.
  /// </param>
  public sealed record KeyMapEntry(
      ushort ScanCode,
      string Normal,
      string Shifted,
      bool CapsLock,
      bool DeadNormal,
      bool DeadShifted,
      [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
      string? AltGr = null,
      [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
      string? ShiftedAltGr = null,
      [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
      bool CapsLockAltGr = false,
      [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
      bool DeadAltGr = false,
      [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
      bool DeadShiftedAltGr = false,
      [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
      string? CapsLocked = null,
      [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
      string? CapsLockedShifted = null,
      [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
      string? CapsLockedAltGr = null,
      [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
      string? CapsLockedShiftedAltGr = null) {
    /// <summary>
    /// Returns what the key types with the modifiers of a Keystroke.
    /// </summary>
    /// <param name="keystroke">The Keystroke of this key.</param>
    /// <returns>
    /// The text, empty when the key types nothing, and whether it is the accent of a dead key.
    /// </returns>
    internal (string Text, bool Dead) TextOf(Keystroke keystroke) {
      if (keystroke.CapsLock && OwnCapsLockText(keystroke) is { } own) {
        return (own, false);
      }

      bool swaps = keystroke.CapsLock && (keystroke.AltGr ? CapsLockAltGr : CapsLock);
      return (keystroke.AltGr, keystroke.Shift ^ swaps) switch {
        (false, false) => (Normal, DeadNormal),
        (false, true) => (Shifted, DeadShifted),
        (true, false) => (AltGr ?? string.Empty, DeadAltGr),
        (true, true) => (ShiftedAltGr ?? string.Empty, DeadShiftedAltGr),
      };
    }

    private string? OwnCapsLockText(Keystroke keystroke) {
      return (keystroke.AltGr, keystroke.Shift) switch {
        (false, false) => CapsLocked,
        (false, true) => CapsLockedShifted,
        (true, false) => CapsLockedAltGr,
        (true, true) => CapsLockedShiftedAltGr,
      };
    }
  }
}
