namespace Navpaky.Core.Detection {
  /// <summary>
  /// Holds what each Keystroke of a Word typed in one Layout.
  /// </summary>
  /// <param name="Texts">
  /// The text each Keystroke put on screen, or <see langword="null" /> for a dead key, whose
  /// accent shows with the next Keystroke.
  /// </param>
  /// <param name="Waiting">
  /// What the dead key at the end gives before a Space, or <see langword="null" /> when none waits
  /// for the next character.
  /// </param>
  internal sealed record TypedKeys(IReadOnlyList<string?> Texts, string? Waiting) {
    // With the accent of a waiting dead key, which is not on screen yet.
    public string Text => string.Concat(Texts) + Waiting;

    // The Keystroke that put the character at an index of the text on screen.
    public int KeyAt(int index) {
      int key = 0;
      for (int end = Texts[0]?.Length ?? 0; end <= index; end += Texts[key]?.Length ?? 0) {
        key++;
      }

      return key;
    }

    // The text a Keystroke took part in: that of a dead key shows with the next Keystroke.
    public string TextOfKey(int key) {
      return Texts[key] ?? Texts.ElementAtOrDefault(key + 1) ?? Waiting ?? string.Empty;
    }
  }
}
