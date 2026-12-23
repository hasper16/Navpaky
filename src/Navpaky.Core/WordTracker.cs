using System.Globalization;
using Navpaky.Core.Detection;

namespace Navpaky.Core {
  /// <summary>
  /// Holds the Keystrokes of the current Word and applies the keys that build and end it.
  /// </summary>
  internal sealed class WordTracker {
    private const KeyModifiers _shortcutModifiers =
        KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Windows;

    private readonly List<Keystroke> _keystrokes = [];

    // Set when a Keystroke of the current Word was dropped; the rest of that Word is not kept.
    private bool _spoiled;

    public IReadOnlyList<Keystroke> Keystrokes => _keystrokes;

    // Whether a Word has begun: it has Keystrokes, or lost them and is no longer kept.
    public bool IsUnderway => _keystrokes.Count > 0 || _spoiled;

    // Whether the user switched Layout themselves since the Word began.
    public bool LayoutSwitchedByUser { get; private set; }

    // Whether the user switched Layout after the Word began, so its Keystrokes are not all in
    // one Layout.
    public bool LayoutSwitchedInside { get; private set; }

    // Whether the Word is not kept because one of its keys could not be confirmed outside a
    // Password Field.
    public bool Unconfirmed { get; private set; }

    // Takes the Key Map of the current Layout, if known, to tell which Keystrokes typed the
    // character that Backspace removes.
    public void Add(KeyDown keyDown, KeyMap? layout) {
      if (EndsWord(keyDown)) {
        Clear();
        return;
      }

      if (_spoiled) {
        return;
      }

      if (keyDown.Kind == KeyKind.Character) {
        _keystrokes.Add(keyDown.Keystroke);
      } else if (keyDown.Kind == KeyKind.Backspace && _keystrokes.Count > 0) {
        RemoveLastCharacter(layout);
      } else {
        // Modifiers and other keys pressed alone neither build nor end the Word.
      }
    }

    public void Clear() {
      _keystrokes.Clear();
      _spoiled = false;
      LayoutSwitchedByUser = false;
      LayoutSwitchedInside = false;
      Unconfirmed = false;
    }

    public void MarkLayoutSwitchedByUser() {
      LayoutSwitchedByUser = true;
      LayoutSwitchedInside |= IsUnderway;
    }

    // Drops a key whose focus is unknown. A key that ends the Word still ends it; any other key
    // spoils the Word, because keeping the rest would leave a Word missing a Keystroke.
    public void Drop(KeyDown keyDown) {
      bool wasUnconfirmed = Unconfirmed;
      Clear();
      _spoiled = !EndsWord(keyDown);

      // An earlier unconfirmed key of the same Word still explains why it is not kept.
      Unconfirmed = _spoiled && (wasUnconfirmed || !keyDown.FocusConfirmed);
    }

    // Keystrokes were lost somewhere in the current Word, so none of it is kept until it ends.
    public void Spoil() {
      Clear();
      _spoiled = true;
    }

    internal static bool EndsWord(KeyDown keyDown) {
      return keyDown.Kind switch {
        KeyKind.Space or KeyKind.Enter or KeyKind.Tab or KeyKind.Navigation => true,
        KeyKind.Modifier => false,
        _ => (keyDown.Modifiers & _shortcutModifiers) != 0,
      };
    }

    // The index of the first key of the last character; null when Backspace leaves a part of it.
    private static int? StartOfLastCharacter(TypedKeys typed) {
      int last = typed.Texts.Count - 1;

      // A waiting dead key is on no screen yet, and Backspace takes it alone.
      if (typed.Waiting is not null) {
        return last;
      }

      // Keys that typed nothing go along with the character before them.
      while (last > 0 && typed.Texts[last] is { Length: 0 }) {
        last--;
      }

      // An accent and a letter that did not combine: one of the two stays on screen.
      if (typed.Texts[last] is { Length: > 1 } text
          && new StringInfo(text).LengthInTextElements > 1) {
        return null;
      }

      return last > 0 && typed.Texts[last - 1] is null ? last - 1 : last;
    }

    private void RemoveLastCharacter(KeyMap? layout) {
      int? start = _keystrokes.Count - 1;
      if (layout?.RenderKeys(_keystrokes) is { } typed) {
        start = StartOfLastCharacter(typed);
      } else if (layout is not null && _keystrokes.Exists(layout.IsDeadKey)) {
        // Without the combinations of a dead key nobody can tell what is left on screen.
        start = null;
      } else {
        // An unknown key typed one character.
      }

      if (start is { } first) {
        _keystrokes.RemoveRange(first, _keystrokes.Count - first);
      } else {
        Spoil();
      }
    }
  }
}
