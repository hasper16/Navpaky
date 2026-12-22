using Navpaky.Core.Detection;
using Navpaky.Core.Languages;

namespace Navpaky.Core {
  /// <summary>
  /// Holds one Word before the caret for a repeated Hotkey: how it was typed and what is on
  /// screen now.
  /// </summary>
  internal sealed class EarlierWord {
    public required IReadOnlyList<Keystroke> Keystrokes { get; init; }

    public required LayoutId Layout { get; init; }

    // The Word on screen.
    public required string Text { get; set; }

    // The spaces between the Word and the next one, or the caret.
    public required string Spaces { get; set; }

    // Whether a Correction or an Undo touched the Word, so the Hotkey passes over it.
    public bool Settled { get; set; }
  }
}
