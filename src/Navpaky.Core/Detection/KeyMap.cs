using System.Collections.Frozen;
using System.Globalization;
using Navpaky.Core.Languages;

namespace Navpaky.Core.Detection {
  /// <summary>
  /// Holds what every printable key types in one Layout.
  /// </summary>
  public sealed class KeyMap {
    private const ushort _spaceScanCode = 0x39;
    private const string _space = " ";

    // The simplest first.
    private static readonly (bool Shift, bool AltGr)[] _layers = [
        (false, false), (true, false), (false, true), (true, true)];

    private readonly FrozenDictionary<ushort, KeyMapEntry> _byScanCode;
    private readonly FrozenDictionary<string, FrozenDictionary<string, string>> _combinations;

    // Only harnesses and a converted selection type with Caps Lock.
    private readonly Lazy<FrozenDictionary<string, Keystroke[]>> _byText;
    private readonly Lazy<FrozenDictionary<string, Keystroke[]>> _byTextWithCapsLock;

    /// <summary>
    /// Initializes a new instance of the <see cref="KeyMap" /> class.
    /// </summary>
    /// <param name="layout">The Layout the keys belong to.</param>
    /// <param name="entries">The keys, one entry per scan code.</param>
    /// <param name="deadKeys">
    /// The dead keys, one per accent, or <see langword="null" /> when there are none or their
    /// combinations are unknown. The default is <see langword="null" />.
    /// </param>
    /// <exception cref="ArgumentException">
    /// Two entries share a scan code, or two dead keys share an accent.
    /// </exception>
    public KeyMap(
        LayoutId layout,
        IEnumerable<KeyMapEntry> entries,
        IEnumerable<DeadKey>? deadKeys = null) {
      Layout = layout;
      DeadKeys = [.. deadKeys ?? []];
      Entries = [.. entries.OrderBy(entry => entry.ScanCode)];
      _byScanCode = Entries.ToFrozenDictionary(entry => entry.ScanCode);
      _combinations = DeadKeys.ToFrozenDictionary(
          deadKey => deadKey.Accent, deadKey => deadKey.Combinations.ToFrozenDictionary());
      _byText = new(() => IndexByText(capsLock: false));
      _byTextWithCapsLock = new(() => IndexByText(capsLock: true));
    }

    /// <summary>
    /// Gets the Layout the keys belong to.
    /// </summary>
    public LayoutId Layout { get; }

    /// <summary>
    /// Gets the keys, ordered by scan code.
    /// </summary>
    public IReadOnlyList<KeyMapEntry> Entries { get; }

    /// <summary>
    /// Gets the dead keys whose combinations are known.
    /// </summary>
    public IReadOnlyList<DeadKey> DeadKeys { get; }

    /// <summary>
    /// Returns the Rendering of a Word in this Layout.
    /// </summary>
    /// <remarks>
    /// Caps Lock affects each key as it does in Windows. A dead key combines with the character
    /// after it; one at the end gives its accent.
    /// </remarks>
    /// <param name="word">The Keystrokes of the Word.</param>
    /// <returns>
    /// The Rendering, or <see langword="null" /> when Navpaky cannot tell what a Keystroke types:
    /// a key this Layout does not list, AltGr with a key that types nothing or a combining mark
    /// with it, or a dead key with unknown combinations.
    /// </returns>
    public string? Render(IReadOnlyList<Keystroke> word) {
      return RenderKeys(word)?.Text;
    }

    /// <summary>
    /// Returns the text a Word shows when this Layout is the one it is typed in.
    /// </summary>
    /// <param name="word">The Keystrokes of the Word.</param>
    /// <returns>
    /// The Rendering, or <see langword="null" /> when there is none or its last dead key still
    /// waits for the next character, so its accent is not on screen.
    /// </returns>
    public string? RenderOnScreen(IReadOnlyList<Keystroke> word) {
      return RenderKeys(word) is { Waiting: null } typed ? typed.Text : null;
    }

    /// <summary>
    /// Returns the Space that completes a dead key, pressed right after a Keystroke.
    /// </summary>
    internal static Keystroke SpaceLike(Keystroke keystroke) {
      return new Keystroke(_spaceScanCode, Shift: false, keystroke.CapsLock);
    }

    /// <summary>
    /// Returns what each Keystroke of a Word types in this Layout.
    /// </summary>
    /// <param name="word">The Keystrokes of the Word.</param>
    /// <returns>
    /// The texts, or <see langword="null" /> when the Word has no Rendering.
    /// </returns>
    internal TypedKeys? RenderKeys(IReadOnlyList<Keystroke> word) {
      var texts = new string?[word.Count];
      string? accent = null;
      for (int i = 0; i < word.Count; i++) {
        if (TextOf(word[i]) is not (string text, bool dead)) {
          return null;
        }

        if (accent is not null) {
          if (Combine(accent, text) is not { Length: > 0 } combined) {
            return null;
          }

          (texts[i], accent) = (combined, null);
        } else if (dead) {
          accent = text;
        } else {
          texts[i] = text;
        }
      }

      if (accent is null) {
        return new TypedKeys(texts, null);
      }

      return CombinationOf(accent, _space) is { Length: > 0 } waiting
          ? new TypedKeys(texts, waiting)
          : null;
    }

    /// <summary>
    /// Returns whether a Keystroke types text or is a dead key in this Layout.
    /// </summary>
    internal bool TypesText(Keystroke keystroke) {
      return _byScanCode.TryGetValue(keystroke.ScanCode, out KeyMapEntry? key)
          && key.TextOf(keystroke).Text.Length > 0;
    }

    /// <summary>
    /// Returns whether a Keystroke is a dead key in this Layout.
    /// </summary>
    internal bool IsDeadKey(Keystroke keystroke) {
      return _byScanCode.TryGetValue(keystroke.ScanCode, out KeyMapEntry? key)
          && key.TextOf(keystroke).Dead;
    }

    /// <summary>
    /// Returns the Keystrokes that type a text in this Layout.
    /// </summary>
    /// <remarks>
    /// An accent that only a dead key types gets a Space where it would combine with the next
    /// character; at the end of the text it is left waiting.
    /// </remarks>
    /// <param name="text">The text to type.</param>
    /// <param name="capsLock">
    /// <see langword="true" /> to type with Caps Lock on; otherwise, <see langword="false" />.
    /// </param>
    /// <returns>
    /// The Keystrokes, or <see langword="null" /> when a character has no key in this Layout.
    /// </returns>
    internal IReadOnlyList<Keystroke>? Type(string text, bool capsLock) {
      FrozenDictionary<string, Keystroke[]> byText =
          (capsLock ? _byTextWithCapsLock : _byText).Value;
      var word = new List<Keystroke>(text.Length);
      TextElementEnumerator characters = StringInfo.GetTextElementEnumerator(text);
      while (characters.MoveNext()) {
        if (!byText.TryGetValue(characters.GetTextElement(), out Keystroke[]? keys)) {
          return null;
        }

        if (EndsWithSpace(word) && !Combines(word[^2], keys)) {
          // Two dead keys that do not combine type both accents, so the second needs no Space.
          word.RemoveAt(word.Count - 1);
          word.Add(keys[0]);
        } else {
          word.AddRange(keys);
        }
      }

      if (EndsWithSpace(word)) {
        word.RemoveAt(word.Count - 1);
      }

      return word;
    }

    // Only a dead key gets a Space in Type.
    private static bool EndsWithSpace(IReadOnlyList<Keystroke> word) {
      return word.Count > 0 && word[^1].ScanCode == _spaceScanCode;
    }

    // Backspace after a combining mark may remove the mark alone, and an invisible character
    // cannot be checked on screen.
    private static bool IsMark(string text) {
      return text.Any(c => CharUnicodeInfo.GetUnicodeCategory(c) is
          UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark
          or UnicodeCategory.EnclosingMark or UnicodeCategory.Format);
    }

    // What a key types, or null when Navpaky cannot tell or could not follow it.
    private (string Text, bool Dead)? TextOf(Keystroke keystroke) {
      if (keystroke is { ScanCode: _spaceScanCode, AltGr: false }) {
        return (_space, false);
      }

      if (!_byScanCode.TryGetValue(keystroke.ScanCode, out KeyMapEntry? key)) {
        return null;
      }

      (string Text, bool Dead) typed = key.TextOf(keystroke);
      return keystroke.AltGr && (typed.Text.Length == 0 || IsMark(typed.Text)) ? null : typed;
    }

    private string? CombinationOf(string accent, string next) {
      return _combinations.TryGetValue(accent, out FrozenDictionary<string, string>? known)
          ? known.GetValueOrDefault(next)
          : null;
    }

    // What a waiting dead key and the next key give together; null or empty when unknown.
    private string? Combine(string accent, string next) {
      if (next.Length == 0 || !_combinations.ContainsKey(accent)) {
        return null;
      }

      return CombinationOf(accent, next) ?? accent + next;
    }

    // Whether a dead key needs a Space before the keys of the next character: together they would
    // give another text.
    private bool Combines(Keystroke deadKey, Keystroke[] next) {
      return (IsDeadKey(next[0]) && !EndsWithSpace(next))
          || RenderKeys([deadKey, next[0]]) is not { Waiting: null } together
          || RenderKeys([deadKey, SpaceLike(deadKey), next[0]])?.Text != together.Text;
    }

    // The simplest way to type each text wins, and a dead key is the last resort.
    private FrozenDictionary<string, Keystroke[]> IndexByText(bool capsLock) {
      Keystroke[] keystrokes = [.. _layers.SelectMany(held => Entries.Select(entry =>
          new Keystroke(entry.ScanCode, held.Shift, capsLock, held.AltGr)))];
      (string Text, Keystroke[] Keys)[] direct = [.. keystrokes
          .Where(keystroke => TextOf(keystroke) is { Text.Length: > 0, Dead: false })
          .Select(keystroke => (TextOf(keystroke)!.Value.Text, Keys: new[] { keystroke }))
          .DistinctBy(typed => typed.Text)];
      var combined =
          from deadKey in keystrokes.Where(IsDeadKey)
          let accent = _byScanCode[deadKey.ScanCode].TextOf(deadKey).Text
          from next in direct.Select(typed => typed.Keys[0]).Append(SpaceLike(deadKey))
          let text = CombinationOf(accent, TextOf(next)!.Value.Text)
          where !string.IsNullOrEmpty(text)
          select (Text: text, Keys: new[] { deadKey, next });
      return direct.Concat(combined).DistinctBy(typed => typed.Text)
          .ToFrozenDictionary(typed => typed.Text, typed => typed.Keys);
    }
  }
}
