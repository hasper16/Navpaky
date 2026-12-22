using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using Navpaky.Core.Words;

namespace Navpaky.App.ViewModels {
  // Moves the word lists to and from a file the user picked. Files are read and written off the
  // UI thread; the engine merges an import and answers through FinishAsync (design D7 to D9 of
  // improve-quick-panel-and-word-lists).
  internal sealed class WordTransferViewModel : ObservableObject {
    private readonly Func<WordListsDocument> _lists;
    private readonly Action<WordListsDocument> _import;
    private readonly Func<bool> _save;
    private readonly TimeProvider _clock;

    // Of the imports the engine has not answered yet; it answers in order.
    private readonly Queue<int> _rejected = new();

    // Built when read, so it follows the interface language.
    private Func<string> _status = () => string.Empty;

    public WordTransferViewModel(
        Func<WordListsDocument> lists,
        Action<WordListsDocument> import,
        Func<bool> save,
        TimeProvider clock) {
      _lists = lists;
      _import = import;
      _save = save;
      _clock = clock;
    }

    // False when the stored lists could not be opened at start: this session doesn't save, so an
    // import would be lost and an export would miss words. Also false without a running worker,
    // which would never answer.
    public bool IsAvailable { get; set; } = true;

    public string Status => _status();

    public bool CheckAvailable() {
      if (!IsAvailable) {
        Show(() => Strings.WordsUnavailable);
      }

      return IsAvailable;
    }

    public async Task ExportAsync(string path) {
      if (!CheckAvailable()) {
        return;
      }

      WordListsDocument lists = _lists();
      try {
        await Task.Run(() => WordListFile.Save(path, lists, _clock.GetUtcNow()));
        Show(() => Strings.ExportSaved);
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
        Show(() => Strings.ExportFailed);
      }
    }

    public async Task ImportAsync(string path) {
      if (!CheckAvailable()) {
        return;
      }

      WordListFile? file;
      try {
        file = await Task.Run(() => {
          using FileStream stream = File.OpenRead(path);
          return WordListFile.Read(stream, _clock.GetUtcNow());
        });
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
        Show(() => Strings.WordsImportUnreadable);
        return;
      }

      if (file is null) {
        Show(() => Strings.WordsImportRefused);
        return;
      }

      _rejected.Enqueue(file.Rejected);
      _import(file.Lists);
    }

    public async Task FinishAsync(WordImportResult result) {
      int rejected = _rejected.Dequeue();

      // Saves even without new words: they may be left from an import that could not be saved.
      bool saved = await Task.Run(_save);
      Show(() => Describe(result, rejected, saved));
    }

    public void Refresh() {
      OnPropertyChanged(nameof(Status));
    }

    private static string Describe(WordImportResult result, int rejected, bool saved) {
      List<string> parts = [UiText.Format(Strings.WordsAdded, result.Added)];
      (string Format, int Count)[] others = [
          (Strings.WordsPresent, result.Present),
          (Strings.WordsRejected, rejected),
          (Strings.WordsNoRoom, result.NoRoom)];
      parts.AddRange(others
          .Where(part => part.Count > 0)
          .Select(part => UiText.Format(part.Format, part.Count)));
      if (!saved) {
        parts.Add(Strings.WordsNotSaved);
      }

      return string.Join(' ', parts);
    }

    private void Show(Func<string> status) {
      _status = status;
      Refresh();
    }
  }
}
