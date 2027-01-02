using Navpaky.Win32.Keyboard;
using Navpaky.Win32.Replacement;

namespace Navpaky.Win32 {
  /// <summary>
  /// Decides what becomes of a key that waited while the text it asked for was replaced.
  /// </summary>
  internal static class HeldKey {
    /// <summary>
    /// Returns whether the key goes on to the application.
    /// </summary>
    /// <param name="holding">Why the hook held the key back.</param>
    /// <param name="result">
    /// What became of the replacement, or <see langword="null" /> when none was asked for.
    /// </param>
    public static bool GoesOn(Holding holding, ReplacementResult? result) {
      return holding switch {
        Holding.Held or Holding.HotkeyTap => true,

        // A stopped Undo keeps its Ctrl+Z: another window could be in front by now.
        Holding.UndoRequest => !IsReplaced(result) && result != ReplacementResult.Cut,
        _ => false,
      };
    }

    /// <summary>
    /// Returns whether the whole text was replaced.
    /// </summary>
    public static bool IsReplaced(ReplacementResult? result) {
      return result is ReplacementResult.Verified or ReplacementResult.Retyped;
    }
  }
}
