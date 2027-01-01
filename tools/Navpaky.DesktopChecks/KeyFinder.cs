using Navpaky.Core.Detection;

namespace Navpaky.DesktopChecks {
  // Finds the keys that type a text in one Layout.
  internal sealed class KeyFinder {
    private static readonly Keystroke _space = new(Rehearsal.SpaceScanCode, false, false);

    private readonly KeyMap _map;
    private readonly Dictionary<char, Keystroke[]> _keys = new() { [' '] = [_space] };

    // The simplest way to type a character wins: no modifier, Shift, AltGr, then a dead key.
    public KeyFinder(KeyMap map) {
      _map = map;
      Keystroke[] all = [.. Enumerable.Range(0, 4).SelectMany(held => map.Entries.Select(
          entry => new Keystroke(entry.ScanCode, (held & 1) != 0, false, (held & 2) != 0)))];
      foreach (Keystroke key in all) {
        Add(TextOf(key) is (string text, false) ? text : string.Empty, [key]);
      }

      Dictionary<char, Keystroke[]> direct = new(_keys);
      var combined =
          from key in all
          let typed = TextOf(key)
          where typed.Dead
          from deadKey in map.DeadKeys
          where deadKey.Accent == typed.Text
          from combination in deadKey.Combinations
          where combination.Key.Length == 1 && direct.ContainsKey(combination.Key[0])
          select (combination.Value, Keys: direct[combination.Key[0]].Prepend(key).ToArray());
      foreach ((string text, Keystroke[] keys) in combined) {
        Add(text, keys);
      }
    }

    public IReadOnlyList<Keystroke>? KeysOf(string text) {
      if (!text.All(_keys.ContainsKey)) {
        return null;
      }

      Keystroke[] keys = [.. text.SelectMany(character => _keys[character])];
      return _map.RenderOnScreen(keys) == text ? keys : null;
    }

    public bool IsDead(Keystroke key) {
      return TextOf(key).Dead;
    }

    private void Add(string text, Keystroke[] keys) {
      if (text.Length == 1) {
        _keys.TryAdd(text[0], keys);
      }
    }

    private (string Text, bool Dead) TextOf(Keystroke key) {
      return _map.Entries.FirstOrDefault(entry => entry.ScanCode == key.ScanCode)?.TextOf(key)
          ?? (string.Empty, false);
    }
  }
}
