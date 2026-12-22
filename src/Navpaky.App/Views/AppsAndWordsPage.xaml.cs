using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using Microsoft.Win32;
using Navpaky.App.Localization;
using Navpaky.App.Tray;
using Navpaky.App.ViewModels;
using Navpaky.Core;
using Navpaky.Ui;
using WordLanguage = Navpaky.Core.Languages.Language;

namespace Navpaky.App.Views {
  // Apps and words: the Excluded Apps, the Protected Words and the Learned Words as chips.
  internal sealed partial class AppsAndWordsPage {
    private readonly ExcludedAppsViewModel _apps;
    private readonly WordsViewModel _words;
    private readonly WordTransferViewModel _transfer;

    public AppsAndWordsPage(
        ExcludedAppsViewModel apps, WordsViewModel words, WordTransferViewModel transfer) {
      InitializeComponent();
      _apps = apps;
      _words = words;
      _transfer = transfer;
      Files.DataContext = transfer;
      Apps.DataContext = apps;
      DataContext = words;
      LearnedLanguage.ItemsSource = new LocalizedChoice[] {
        new(WordLanguage.English, "LanguageEnglish"),
        new(WordLanguage.Russian, "LanguageRussian"),
        new(WordLanguage.Ukrainian, "LanguageUkrainian"),
      };

      LearnedLanguage.SelectedIndex = 0;
      AddRunning.Click += (_, _) => ShowRunningApps();
      Browse.Click += (_, _) => BrowseForApp();
      AddProtected.Click += (_, _) => TakeProtected();
      AddLearned.Click += (_, _) => TakeLearned();
      NewProtected.KeyDown += (_, e) => OnEnter(e, TakeProtected);
      NewLearned.KeyDown += (_, e) => OnEnter(e, TakeLearned);
      Import.Click += async (_, _) => await ImportWords();
      Export.Click += async (_, _) => await ExportWords();
      OpenProtected.Click += (_, _) => OpenEditor(OpenProtected, ProtectedEditor, NewProtected);
      OpenLearned.Click += (_, _) => OpenEditor(OpenLearned, LearnedEditor, NewLearned);
      Localizer.Follow(this, () => {
        words.Refresh();
        transfer.Refresh();
      });
    }

    private static void OnEnter(KeyEventArgs e, Action action) {
      if (e.Key == Key.Enter) {
        e.Handled = true;
        action();
      }
    }

    // The row's Add gives way to the field and its own Add, so one "Add" shows at a time.
    private static void OpenEditor(UIElement opener, UIElement editor, TextBox field) {
      opener.Visibility = Visibility.Collapsed;
      editor.Visibility = Visibility.Visible;
      field.Focus();
    }

    private void ShowRunningApps() {
      var menu = new ContextMenu { PlacementTarget = AddRunning };
      foreach ((AppId app, string name) in RunningApps.List()) {
        var item = new MenuItem {
          Header = name,
          Icon = new Image { Source = AppIcons.Of(app.ExePath), Width = 16, Height = 16 },
        };
        item.Click += (_, _) => _apps.Add(app);
        menu.Items.Add(item);
      }

      menu.IsOpen = true;
    }

    private void BrowseForApp() {
      var dialog = new OpenFileDialog {
        Filter = $"{Strings.ProgramFilter}|*.exe",
        CheckFileExists = true,
      };
      if (dialog.ShowDialog(Window.GetWindow(this)) == true) {
        _apps.Add(new AppId(dialog.FileName));
      }
    }

    private async Task ImportWords() {
      if (!_transfer.CheckAvailable()) {
        return;
      }

      var dialog = new OpenFileDialog {
        Filter = $"{Strings.WordsFileFilter}|*.json",
        CheckFileExists = true,
      };
      if (dialog.ShowDialog(Window.GetWindow(this)) == true) {
        await _transfer.ImportAsync(dialog.FileName);
      }
    }

    private async Task ExportWords() {
      if (!_transfer.CheckAvailable()) {
        return;
      }

      var dialog = new SaveFileDialog {
        FileName = "Navpaky words.json",
        DefaultExt = ".json",
        Filter = $"{Strings.WordsFileFilter}|*.json",
      };
      if (dialog.ShowDialog(Window.GetWindow(this)) == true) {
        await _transfer.ExportAsync(dialog.FileName);
      }
    }

    private void OnStatusShown(object? sender, DataTransferEventArgs e) {
      LiveRegion.Announce(FilesStatus);
    }

    private void TakeProtected() {
      if (_words.AddProtected(NewProtected.Text)) {
        NewProtected.Clear();
      }
    }

    private void TakeLearned() {
      if (LearnedLanguage.SelectedValue is WordLanguage language
          && _words.AddLearned(NewLearned.Text, language)) {
        NewLearned.Clear();
      }
    }

    private void OnRemoveApp(object sender, RoutedEventArgs e) {
      if (sender is FrameworkElement { Tag: ExcludedAppEntry app }) {
        _apps.Remove(app);
      }
    }

    private void OnRemoveProtected(object sender, RoutedEventArgs e) {
      if (sender is FrameworkElement { Tag: string word }) {
        _words.RemoveProtected(word);
      }
    }

    private void OnRemoveLearned(object sender, RoutedEventArgs e) {
      if (sender is FrameworkElement { Tag: LearnedEntry word }) {
        _words.RemoveLearned(word);
      }
    }
  }
}
