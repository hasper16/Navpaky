using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Navpaky.Core;
using Navpaky.Core.Languages;
using Navpaky.Core.Words;

namespace Navpaky.App.ViewModels {
  // The Protected Words and Learned Words editors. The engine owns the lists (design D5 of
  // add-word-learning): edits go to it as events and the lists come back as snapshots.
  internal sealed class WordsViewModel : ObservableObject {
    // A chip per word would freeze Settings with a long list (design D10 of
    // improve-quick-panel-and-word-lists).
    private const int _maxShown = 100;

    private readonly Action<WordListEdited> _edit;
    private readonly Func<TimeSpan> _now;

    // What the lists show, worked out when it is first read: the lists also change while no
    // window shows them.
    private Matches<string>? _protected;
    private Matches<LearnedEntry>? _learned;

    public WordsViewModel(Action<WordListEdited> edit, Func<TimeSpan> now) {
      _edit = edit;
      _now = now;
    }

    public WordListsDocument Lists { get; private set; } = WordListsDocument.Empty;

    public string Search {
      get;
      set {
        field = value;
        Changed();
      }
    } = string.Empty;

    public IReadOnlyList<string> Protected => FindProtected().Shown;

    public string ProtectedNote => Note(FindProtected());

    public IReadOnlyList<LearnedEntry> Learned => FindLearned().Shown;

    public string LearnedNote => Note(FindLearned());

    public void Show(WordListsDocument lists) {
      Lists = lists;
      Changed();
    }

    public void Refresh() {
      OnPropertyChanged(string.Empty);
    }

    public bool AddProtected(string text) {
      return Send(text, word => WordListEdited.Protect(_now(), word));
    }

    public void RemoveProtected(string text) {
      _edit(WordListEdited.Unprotect(_now(), text));
    }

    public bool AddLearned(string text, Language language) {
      return Send(text, word => WordListEdited.Learn(_now(), word, language));
    }

    public void RemoveLearned(LearnedEntry word) {
      _edit(WordListEdited.Unlearn(_now(), word.Text, word.Language));
    }

    private Matches<string> FindProtected() {
      return _protected ??= Find(Lists.Protected.Select(word => word.Text), text => text);
    }

    private Matches<LearnedEntry> FindLearned() {
      return _learned ??= Find(
          Lists.Learned.Select(word => new LearnedEntry(word.Text, word.Language)),
          word => word.Text);
    }

    private Matches<T> Find<T>(IEnumerable<T> words, Func<T, string> textOf) {
      // The lists hold words in this form already.
      string part = WordNormaliser.Normalise(Search.Trim());
      T[] found = [.. words
          .Where(word => textOf(word).Contains(part, StringComparison.Ordinal))
          .OrderBy(textOf, StringComparer.CurrentCultureIgnoreCase)];
      return new Matches<T>(found.Length > _maxShown ? found[.._maxShown] : found, found.Length);
    }

    private string Note<T>(Matches<T> matches) {
      int hidden = matches.Count - matches.Shown.Count;
      if (hidden > 0) {
        return UiText.Plural(
            Strings.Culture ?? CultureInfo.CurrentUICulture, "WordsMore", hidden);
      }

      return matches.Count == 0 && Search.Trim().Length > 0
          ? Strings.WordsNothingFound
          : string.Empty;
    }

    private void Changed() {
      _protected = null;
      _learned = null;
      Refresh();
    }

    // A word is one run of characters: Navpaky compares Words, which end at a space.
    private bool Send(string text, Func<string, WordListEdited> edit) {
      string word = text.Trim();
      if (word.Length == 0 || word.Any(char.IsWhiteSpace)) {
        return false;
      }

      _edit(edit(word));
      return true;
    }

    private sealed record Matches<T>(IReadOnlyList<T> Shown, int Count);
  }
}
