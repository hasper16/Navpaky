using Navpaky.Core;
using Navpaky.Core.Detection;
using Navpaky.Core.Languages;
using Navpaky.Core.Words;

namespace Navpaky.DesktopChecks {
  // Takes Words for the checks from the shipped Language Profiles, the most frequent first, and
  // asks the engine what it does with them among the Layouts loaded now. Its Words never leave
  // the process.
  internal sealed class WordFinder {
    // Shorter Words wait for the next one, and longer ones only take time.
    private const int _shortest = 4;
    private const int _longest = 8;

    private static readonly Settings _settings = new();

    private readonly LanguageSet _languages;
    private readonly LayoutsInstalledChanged _installed;
    private readonly HashSet<string> _used;
    private readonly Dictionary<LayoutId, KeyMap> _maps;
    private readonly Dictionary<LayoutId, KeyFinder> _keys;

    // An Undo makes a Word a Protected Word, and one text can be a Word of two Languages typed in
    // two Layouts, so the used texts are shared by a whole run.
    public WordFinder(
        LanguageSet languages, LayoutsInstalledChanged installed, HashSet<string> used) {
      _languages = languages;
      _installed = installed;
      _used = used;
      _maps = installed.KeyMaps.ToDictionary(map => map.Layout);
      _keys = _maps.ToDictionary(map => map.Key, map => new KeyFinder(map.Value));
    }

    public Rehearsal Rehearse(LayoutId layout, Settings settings, WordLists? words = null) {
      return new Rehearsal(_languages, _installed, layout, settings, words);
    }

    public IReadOnlyList<Keystroke> KeysOf(LayoutId layout, string text) {
      return _keys[layout].KeysOf(text)
          ?? throw new RecoveryException("The Layout does not type this text.");
    }

    // What the keys show in the Layout.
    public string TextOf(LayoutId layout, IReadOnlyList<Keystroke> keys) {
      return _maps[layout].Render(keys)
          ?? throw new RecoveryException("The Layout types no text with these keys.");
    }

    // A word of the target Layout's Language that Navpaky corrects at once when it is typed in
    // the other Layout.
    public WrongWord Corrected(
        LayoutId typedIn, LayoutId target, Func<Keystroke, bool>? beginsWith = null) {
      var found =
          from word in Words(target)
          where beginsWith?.Invoke(word.Keys[0]) != false
          let wrong = AsTyped(word, typedIn)
          where wrong is not null
          let done = Rehearse(typedIn, _settings).Type(wrong.Keys).Space()
          where done.Replacements == 1 && done.Layout == target
              && done.Text == wrong.Corrected + " "
          select wrong;
      return Take(found);
    }

    // A word that is right as typed and stays so.
    public WrongWord Kept(LayoutId layout, Func<IReadOnlyList<Keystroke>, bool>? keys = null) {
      var found =
          from word in Words(layout, withAltGr: true)
          where keys?.Invoke(word.Keys) != false
          let done = Rehearse(layout, _settings).Type(word.Keys).Space()
          where done.Replacements == 0 && done.Text == word.Text + " "
          select new WrongWord(word.Keys, word.Text, word.Text);
      return Take(found);
    }

    // A word whose last letter is a dead key where it is typed: the Space after it completes the
    // dead key, so it is corrected only together with the word after it, which must be given.
    public WrongWord EndingInDeadKey(LayoutId typedIn, LayoutId target, string next) {
      IReadOnlyList<Keystroke> after = KeysOf(target, $" {next} ");
      var found =
          from word in Words(target)
          where _keys[typedIn].IsDead(word.Keys[^1])
              && !word.Keys.SkipLast(1).Any(_keys[typedIn].IsDead)
          let done = Rehearse(typedIn, _settings).Type(word.Keys).Type(after)
          where done.Replacements > 0 && done.Layout == target
              && done.Text == $"{word.Text} {next} "
          select new WrongWord(word.Keys, _maps[typedIn].Render(word.Keys)!, word.Text);
      return Take(found);
    }

    // A rare word that Navpaky leaves until the user corrects it with the Hotkey once.
    public WrongWord Learned(LayoutId typedIn, LayoutId target) {
      var found =
          from word in Words(target, rarestFirst: true)
          let wrong = AsTyped(word, typedIn)
          where wrong is not null && IsLearned(wrong, typedIn, target)
          select wrong;
      return Take(found);
    }

    private static bool IsWritable(string word) {
      return word.Length is >= _shortest and <= _longest && word.All(char.IsLetter);
    }

    private bool IsLearned(WrongWord word, LayoutId typedIn, LayoutId target) {
      Rehearsal run = Rehearse(typedIn, _settings).Type(word.Keys).Space();
      if (run.Replacements != 0) {
        return false;
      }

      run.Hotkey();
      if (run.Replacements != 1 || run.Layout != target || run.Text != word.Corrected + " ") {
        return false;
      }

      // The same engine, and so the same Learned Words, back in the first Layout.
      return run.SwitchTo(typedIn).Type(word.Keys).Space().Text
          == $"{word.Corrected} {word.Corrected} ";
    }

    private WrongWord Take(IEnumerable<WrongWord> found) {
      WrongWord word = found.FirstOrDefault(word => !_used.Contains(WordLists.Key(word.Typed)))
          ?? throw new RecoveryException("The engine corrects no such Word.");
      _used.Add(WordLists.Key(word.Typed));
      return word;
    }

    private IEnumerable<(string Text, IReadOnlyList<Keystroke> Keys)> Words(
        LayoutId layout, bool withAltGr = false, bool rarestFirst = false) {
      LanguageProfile profile = _languages.ProfileFor(layout)
          ?? throw new RecoveryException("No Language Profile covers this Layout.");
      IEnumerable<string> words = profile.CommonWordRanks
          .OrderBy(word => rarestFirst ? -word.Value : word.Value)
          .Select(word => word.Key)
          .Where(IsWritable);
      foreach (string word in words) {
        if (_keys[layout].KeysOf(word) is { } keys
            && (withAltGr || !keys.Any(key => key.AltGr))) {
          yield return (word, keys);
        }
      }
    }

    // Without a dead key where it is typed, so each key shows its own character.
    private WrongWord? AsTyped(
        (string Text, IReadOnlyList<Keystroke> Keys) word, LayoutId typedIn) {
      if (word.Keys.Any(_keys[typedIn].IsDead)) {
        return null;
      }

      string typed = _maps[typedIn].RenderOnScreen(word.Keys) ?? string.Empty;
      return typed.Length > 0 && typed != word.Text
          ? new WrongWord(word.Keys, typed, word.Text)
          : null;
    }
  }
}
