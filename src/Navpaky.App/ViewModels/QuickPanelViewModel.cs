using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Navpaky.Core;
using Navpaky.Core.Detection;
using Navpaky.Core.Statistics;

namespace Navpaky.App.ViewModels {
  // What the quick panel shows and changes (design D5 of redesign-visual-identity). It reuses
  // the tray's model for state, Pause and the current app, so the panel and the menu agree.
  internal sealed class QuickPanelViewModel : ObservableObject {
    private readonly SettingsHub _hub;
    private readonly TrayViewModel _tray;
    private readonly StatsTotals _today;
    private readonly StatsTotals _week;
    private bool _noRoom;

    public QuickPanelViewModel(
        SettingsHub hub, TrayViewModel tray, Func<StatsDocument> stats, Func<DateOnly> today) {
      _hub = hub;
      _tray = tray;
      StatsDocument counters = stats();
      _today = StatsTotals.Of(counters, today(), 1);
      _week = StatsTotals.Of(counters, today(), 7);
    }

    public TrayState State => _tray.State;

    // "Working" and "Off" as in the prototype; a pause keeps the tray's text with the time left.
    public string StateText => State switch {
      TrayState.Active => Strings.QuickStateOn,
      TrayState.Off => Strings.QuickStateOff,
      _ => _tray.ToolTip,
    };

    public string? LanguageCode => _tray.LanguageCode;

    public string LanguageName => LayoutChoice.LanguageName(LanguageCode ?? string.Empty);

    // Made once, so a button keeps the keyboard focus when the Layout changes.
    public IReadOnlyList<LayoutChoice> Layouts {
      get;
      init {
        field = value;
        MarkLayout();
      }
    } = [];

    public bool HasLayoutChoice => Layouts.Count > 1;

    // The Word the user just asked to leave alone; it stays here only while the panel is open.
    public string? LeftWord { get; private set; }

    public bool HasLeftWord => LeftWord is not null;

    public bool CanLeaveWord => _tray.OffersLastWord;

    public string LastWordNote {
      get {
        if (LeftWord is { } word) {
          return UiText.Format(Strings.QuickWordLeft, word);
        }

        if (!CanLeaveWord) {
          return Strings.QuickNoLastWord;
        }

        return _noRoom ? Strings.QuickWordNoRoom : string.Empty;
      }
    }

    public string CurrentAppText => CurrentAppName ?? string.Empty;

    public string HotkeyHint =>
        UiText.Format(Strings.QuickHotkeyHint, HotkeyViewModel.Describe(_hub.Current.Hotkey));

    public string KeptText => KeptPercent is { } kept
        ? (kept / 100.0).ToString("P0", CultureInfo.CurrentCulture)
        : "—";

    public bool AutoCorrection {
      get {
        return _hub.Current.AutoCorrectionEnabled;
      }

      set {
        if (value != AutoCorrection) {
          _tray.ToggleAutoCorrection();
          Changed();
        }
      }
    }

    public string? CurrentAppName => _tray.CurrentApp?.Name;

    public bool HasCurrentApp => _tray.CurrentApp is not null;

    public string? CurrentAppPath => _tray.CurrentApp?.Id.ExePath;

    public bool CurrentAppEnabled {
      get {
        return _tray.CurrentApp is not { } app || !_hub.Current.ExcludedApps.Contains(app.Id);
      }

      set {
        if (value != CurrentAppEnabled) {
          _tray.ToggleCurrentApp();
          Changed();
        }
      }
    }

    public Sensitivity Sensitivity => _hub.Current.Sensitivity;

    public PausePreset? ActivePause {
      get {
        if (!_tray.IsPaused) {
          return null;
        }

        return _hub.Current.PausedUntil == Settings.UntilRestart
            ? PausePreset.UntilRestart
            : _tray.ChosenPause;
      }
    }

    public bool IsPaused => _tray.IsPaused;

    public bool PlaySwitchSound {
      get => _hub.Current.PlaySwitchSound;
      set => _hub.Update(settings => settings with { PlaySwitchSound = value });
    }

    public bool ShowCursorIndicator {
      get => _hub.Current.ShowCursorIndicator;
      set => _hub.Update(settings => settings with { ShowCursorIndicator = value });
    }

    public bool ShowStatistics => _hub.Current.StatisticsEnabled;

    public long CorrectionsToday => _today.Corrections;

    public long UndosToday => _today.Undos;

    // The share of today's Corrections kept, in whole percent; none without Corrections.
    public int? KeptPercent => _today.UndoShare is { } undone
        ? (int)Math.Round(Math.Max(0, 1 - undone) * 100)
        : null;

    public long CorrectionsWeek => _week.Corrections;

    public string TimeSaved => Duration(_week.EstimatedTimeSaved);

    // The strip is one button, so a screen reader gets its figures in the name.
    public string StatisticsText => $"{Strings.MenuStatistics}: " + string.Join(
        ", ",
        $"{CorrectionsToday} {Strings.QuickCorrectedToday}",
        $"{UndosToday} {Strings.QuickUndoneToday}",
        $"{KeptText} {Strings.QuickKept}",
        $"{CorrectionsWeek} {Strings.QuickCorrectedWeek}",
        $"{TimeSaved} {Strings.QuickTimeSaved}");

    // Shows a change made outside the panel, such as the app's new Layout.
    public void Refresh() {
      Changed();
    }

    // The engine's answer: the Word it protected, or null when the list is full.
    public void ShowLeftWord(string? word) {
      LeftWord = word;
      _noRoom = word is null;
      Changed();
    }

    // Returns the Word whose protection to remove.
    public string? TakeWordBack() {
      string? word = LeftWord;
      LeftWord = null;
      Changed();
      return word;
    }

    public void Resume() {
      _tray.ChosenPause = null;
      _tray.Resume();
      Changed();
    }

    public void ChooseSensitivity(Sensitivity sensitivity) {
      _hub.Update(settings => settings with { Sensitivity = sensitivity });
      Changed();
    }

    public void ChoosePause(PausePreset preset) {
      if (ActivePause == preset) {
        Resume();
      } else {
        _tray.ChosenPause = preset;
        _tray.Pause(preset);
        Changed();
      }
    }

    private static string Duration(TimeSpan time) {
      if (time < TimeSpan.FromMinutes(1)) {
        return UiText.Format(Strings.DurationSeconds, (int)time.TotalSeconds);
      }

      return time < TimeSpan.FromHours(1)
          ? UiText.Format(Strings.DurationMinutes, (int)time.TotalMinutes)
          : UiText.Format(Strings.DurationHours, (int)time.TotalHours, time.Minutes);
    }

    private void Changed() {
      MarkLayout();
      OnPropertyChanged(string.Empty);
    }

    private void MarkLayout() {
      foreach (LayoutChoice choice in Layouts) {
        choice.Mark(_tray.Layout);
      }
    }
  }
}
