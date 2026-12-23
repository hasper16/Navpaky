using Navpaky.Core.Detection;
using Navpaky.Core.Languages;

namespace Navpaky.Core {
  /// <summary>
  /// Holds the Words right before the caret, so that a repeated Hotkey can go back over them.
  /// </summary>
  /// <remarks>
  /// Joined with their spaces, they are exactly the text before the current Word; the engine
  /// empties the list as soon as that may no longer hold (design D2 of
  /// fix-earlier-words-by-hotkey).
  /// </remarks>
  internal sealed class EarlierWords {
    // Design decision: correcting the oldest Word types all of them again.
    private const int _maxWords = 10;

    // Every space costs a pause when the text after a Word is typed again.
    private const int _maxSpaces = 2;

    // Oldest first.
    private readonly List<EarlierWord> _words = [];

    public bool IsEmpty => _words.Count == 0;

    // The Words neither a Correction nor an Undo touched, the nearest to the caret first.
    public IEnumerable<EarlierWord> Unsettled =>
        _words.AsEnumerable().Reverse().Where(word => !word.Settled);

    public void Add(EarlierWord word) {
      _words.Add(word);
      if (_words.Count > _maxWords) {
        _words.RemoveAt(0);
      }
    }

    // A Space typed where no Word is underway.
    public void AddSpace() {
      if (IsEmpty) {
        return;
      }

      EarlierWord last = _words[^1];
      if (last.Spaces.Length == _maxSpaces) {
        Clear();
      } else {
        last.Spaces += " ";
      }
    }

    public void Clear() {
      _words.Clear();
    }

    // The Words a Correction of the last ones covers; fewer when not all of them are known.
    public IReadOnlyList<EarlierWord> Last(int count) {
      return [.. _words.TakeLast(count)];
    }

    // Everything between a Word and the caret.
    public string TextAfter(EarlierWord word) {
      return word.Spaces + string.Concat(
          _words.Skip(_words.IndexOf(word) + 1).Select(later => later.Text + later.Spaces));
    }

    // Notes what a Correction or its Undo left on screen for the Words it covered.
    public void Settle(IReadOnlyList<EarlierWord> words, string text) {
      string[] texts = words.Count == 1 ? [text] : text.Split(' ');
      if (texts.Length != words.Count) {
        Clear();
        return;
      }

      foreach ((EarlierWord word, string shown) in words.Zip(texts)) {
        word.Text = shown;
        word.Settled = true;
      }
    }
  }
}
