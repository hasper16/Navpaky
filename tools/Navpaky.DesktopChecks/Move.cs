using Navpaky.Core.Detection;
using Navpaky.Core.Languages;

namespace Navpaky.DesktopChecks {
  // One thing the user does; the same moves go to the desktop and to the Rehearsal.
  internal sealed record Move(MoveKind Kind, IReadOnlyList<Keystroke> Keys, LayoutId Layout) {
    public static Move Hotkey { get; } = new(MoveKind.Hotkey, [], default);

    public static Move HotkeyOnAllText { get; } = new(MoveKind.HotkeyOnAllText, [], default);

    public static Move Undo { get; } = new(MoveKind.Undo, [], default);

    public static Move Type(params IEnumerable<Keystroke> keys) {
      return new Move(MoveKind.Type, [.. keys], default);
    }

    public static Move TypeAtOnce(params IEnumerable<Keystroke> keys) {
      return new Move(MoveKind.TypeAtOnce, [.. keys], default);
    }

    public static Move SwitchTo(LayoutId layout) {
      return new Move(MoveKind.SwitchLayout, [], layout);
    }
  }
}
