using System.Globalization;
using Navpaky.App.Updates;
using Navpaky.Core;
using Navpaky.Core.Languages;

namespace Navpaky.App.ViewModels {
  // What the tray icon and its menu show, and what their items do; the view reads it each time
  // the menu opens and when the state changes.
  internal sealed class TrayViewModel {
    // A longer Pause says when it ends: nobody counts back from 1,440 minutes.
    private static readonly TimeSpan _longestInMinutes = TimeSpan.FromHours(3);

    private readonly SettingsHub _hub;
    private readonly TimeProvider _clock;
    private readonly Action _resumeSelfPause;

    public TrayViewModel(SettingsHub hub, TimeProvider clock, Action resumeSelfPause) {
      _hub = hub;
      _clock = clock;
      _resumeSelfPause = resumeSelfPause;
    }

    // Set by the view from the worker's report; null when Navpaky has not paused itself.
    public DateTimeOffset? SelfPausedUntil { get; set; }

    public CurrentApp? CurrentApp { get; set; }

    // The Layout of the app the user types in.
    public LayoutId? Layout { get; set; }

    public string? LanguageCode => Layout?.LanguageCode;

    // Set by the view from the worker's report: whether there is a last Word to leave alone.
    public bool OffersLastWord { get; set; }

    // The Pause preset the user chose in the quick panel, kept while the panel is closed.
    public PausePreset? ChosenPause { get; set; }

    // The Store copy is updated by the Store, so its menu has no update item.
    public bool HasUpdateItem { get; init; } = true;

    // Set by the view from the update scheduler.
    public UpdateStatus Updates { get; set; }

    public string UpdateItemText => Updates switch {
      UpdateStatus.Checking => Strings.MenuCheckingForUpdates,
      UpdateStatus.UpToDate => Strings.MenuUpToDate,
      UpdateStatus.ReadyToRestart => Strings.MenuRestartToUpdate,
      UpdateStatus.NewVersion => Strings.MenuGetNewVersion,
      UpdateStatus.Failed => Strings.MenuUpdateCheckFailed,
      _ => Strings.MenuCheckForUpdates,
    };

    public bool UpdateItemEnabled =>
        Updates is not (UpdateStatus.Unavailable or UpdateStatus.Checking);

    public TrayState State {
      get {
        Settings settings = _hub.Current;
        if (SelfPausedUntil is not null) {
          return TrayState.SelfPaused;
        }

        if (!settings.AutoCorrectionEnabled) {
          return TrayState.Off;
        }

        return _clock.GetUtcNow() < settings.PausedUntil ? TrayState.Paused : TrayState.Active;
      }
    }

    public bool IsPaused => State is TrayState.Paused or TrayState.SelfPaused;

    public bool AutoCorrectionEnabled => _hub.Current.AutoCorrectionEnabled;

    public string ToolTip => State switch {
      TrayState.SelfPaused => Strings.TraySelfPaused,
      TrayState.Off => Strings.TrayOff,
      TrayState.Paused => PausedToolTip(_hub.Current.PausedUntil!.Value),
      _ => Strings.TrayOn,
    };

    public string? ExcludeItemText {
      get {
        if (CurrentApp is not { } app) {
          return null;
        }

        string format = _hub.Current.ExcludedApps.Contains(app.Id)
            ? Strings.TurnOnIn
            : Strings.TurnOffIn;
        return UiText.Format(format, app.Name);
      }
    }

    public void ToggleAutoCorrection() {
      _hub.Update(settings => settings with {
        AutoCorrectionEnabled = !settings.AutoCorrectionEnabled,
      });
    }

    public void Pause(PausePreset preset) {
      DateTimeOffset until = preset switch {
        PausePreset.FifteenMinutes => _clock.GetUtcNow().AddMinutes(15),
        PausePreset.ThirtyMinutes => _clock.GetUtcNow().AddMinutes(30),
        PausePreset.OneHour => _clock.GetUtcNow().AddHours(1),
        PausePreset.ThreeHours => _clock.GetUtcNow().AddHours(3),
        PausePreset.OneDay => _clock.GetUtcNow().AddDays(1),
        _ => Settings.UntilRestart,
      };
      _hub.Update(settings => settings with { PausedUntil = until });
    }

    // Ends whichever pause is on: the user's or the one Navpaky took itself.
    public void Resume() {
      if (SelfPausedUntil is not null) {
        _resumeSelfPause();
      }

      _hub.Update(settings => settings with { PausedUntil = null });
    }

    public void ToggleCurrentApp() {
      if (CurrentApp is not { } app) {
        return;
      }

      _hub.Update(settings => {
        IEnumerable<string> entries = settings.ExcludedApps.Contains(app.Id)
            ? settings.ExcludedApps.Entries.Where(entry => !Matches(entry, app.Id))
            : [.. settings.ExcludedApps.Entries, app.Id.Key];
        return settings with { ExcludedApps = new ExcludedAppList(entries) };
      });
    }

    private static bool Matches(string entry, AppId app) {
      return new ExcludedAppList([entry]).Contains(app);
    }

    private string PausedToolTip(DateTimeOffset until) {
      if (until == Settings.UntilRestart) {
        return Strings.TrayPausedUntilRestart;
      }

      TimeSpan left = until - _clock.GetUtcNow();
      if (left > _longestInMinutes) {
        DateTimeOffset local = TimeZoneInfo.ConvertTime(until, _clock.LocalTimeZone);
        return UiText.Format(
            Strings.TrayPausedUntil, local.ToString("g", CultureInfo.CurrentCulture));
      }

      int minutes = (int)Math.Ceiling(left.TotalMinutes);
      CultureInfo culture = Strings.Culture ?? CultureInfo.CurrentUICulture;
      return UiText.Plural(culture, "TrayPausedMinutes", Math.Max(1, minutes));
    }
  }
}
