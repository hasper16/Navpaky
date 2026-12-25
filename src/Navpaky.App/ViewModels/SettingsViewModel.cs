using CommunityToolkit.Mvvm.ComponentModel;
using Navpaky.App.Updates;
using Navpaky.Core;
using Navpaky.Core.Detection;

namespace Navpaky.App.ViewModels {
  // The settings window's view of the settings: each property reads the hub's snapshot and a
  // change replaces it, so the window holds no copy that could go stale.
  internal sealed class SettingsViewModel : ObservableObject, IDisposable {
    private readonly SettingsHub _hub;
    private readonly PortableSettingsOptions? _portable;
    private readonly bool _fromStore;
    private SignInLock _signInLock;

    public SettingsViewModel(
        SettingsHub hub,
        PortableSettingsOptions? portable = null,
        bool fromStore = false,
        SignInLock signInLock = SignInLock.None) {
      _hub = hub;
      _portable = portable;
      _fromStore = fromStore;
      _signInLock = signInLock;
      _hub.Changed += OnHubChanged;
    }

    public bool AutoCorrectionEnabled {
      get => _hub.Current.AutoCorrectionEnabled;
      set => _hub.Update(settings => settings with { AutoCorrectionEnabled = value });
    }

    // The hint of the chosen Sensitivity, shown under the row as in the prototype.
    public string SensitivityHint => Sensitivity switch {
      Sensitivity.Cautious => Strings.SensitivityCautiousHint,
      Sensitivity.Aggressive => Strings.SensitivityAggressiveHint,
      _ => Strings.SensitivityBalancedHint,
    };

    public Sensitivity Sensitivity {
      get => _hub.Current.Sensitivity;
      set => _hub.Update(settings => settings with { Sensitivity = value });
    }

    public bool TriggerOnSpace {
      get => Triggers(TriggerKeys.Space);
      set => SetTrigger(TriggerKeys.Space, value);
    }

    public bool TriggerOnEnter {
      get => Triggers(TriggerKeys.Enter);
      set => SetTrigger(TriggerKeys.Enter, value);
    }

    public bool TriggerOnTab {
      get => Triggers(TriggerKeys.Tab);
      set => SetTrigger(TriggerKeys.Tab, value);
    }

    public bool CorrectSwappedLetters {
      get => _hub.Current.CorrectSwappedLetters;
      set => _hub.Update(settings => settings with { CorrectSwappedLetters = value });
    }

    public bool CorrectNeighbouringKey {
      get => _hub.Current.CorrectNeighbouringKey;
      set => _hub.Update(settings => settings with { CorrectNeighbouringKey = value });
    }

    public bool CorrectUkrainianEAndY {
      get => _hub.Current.CorrectUkrainianEAndY;
      set => _hub.Update(settings => settings with { CorrectUkrainianEAndY = value });
    }

    public bool SkipAfterManualLayoutSwitch {
      get => _hub.Current.SkipAfterManualLayoutSwitch;
      set => _hub.Update(settings => settings with { SkipAfterManualLayoutSwitch = value });
    }

    public bool VerifiedReplacement {
      get => _hub.Current.VerifiedReplacement;
      set => _hub.Update(settings => settings with { VerifiedReplacement = value });
    }

    public bool ShowCursorIndicator {
      get => _hub.Current.ShowCursorIndicator;
      set => _hub.Update(settings => settings with { ShowCursorIndicator = value });
    }

    public CursorIndicatorStyle CursorIndicatorStyle {
      get => _hub.Current.CursorIndicatorStyle;
      set => _hub.Update(settings => settings with { CursorIndicatorStyle = value });
    }

    public bool PlaySwitchSound {
      get => _hub.Current.PlaySwitchSound;
      set => _hub.Update(settings => settings with { PlaySwitchSound = value });
    }

    public SwitchSound SwitchSound {
      get => _hub.Current.SwitchSound;
      set => _hub.Update(settings => settings with { SwitchSound = value });
    }

    public UiLanguage UiLanguage {
      get => _hub.Current.UiLanguage;
      set => _hub.Update(settings => settings with { UiLanguage = value });
    }

    public bool LaunchAtSignIn {
      get => _hub.Current.LaunchAtSignIn;
      set => _hub.Update(settings => settings with { LaunchAtSignIn = value });
    }

    public bool AutoCheckForUpdates {
      get {
        return _hub.Current.AutoCheckForUpdates;
      }

      set {
        if (CanConfigureUpdates) {
          _hub.Update(settings => settings with { AutoCheckForUpdates = value });
        }
      }
    }

    public bool CanChangeSignIn => _signInLock == SignInLock.None;

    public string? SignInHint => _signInLock switch {
      SignInLock.ByUser => Strings.SignInLockedByUserHint,
      SignInLock.ByPolicy => Strings.SignInLockedByPolicyHint,
      _ => null,
    };

    public bool IsPortable => _portable is not null;

    // Windows can lock the task while the window is open, such as from Task Manager.
    public void UseSignInLock(SignInLock value) {
      if (_signInLock == value) {
        return;
      }

      _signInLock = value;
      OnPropertyChanged(nameof(CanChangeSignIn));
      OnPropertyChanged(nameof(SignInHint));
    }

    public bool CanConfigureUpdates => !_fromStore && (_portable?.CanConfigureUpdates ?? true);

    public string? UpdatesDisabledHint {
      get {
        if (_fromStore) {
          return Strings.StoreUpdatesHint;
        }

        return CanConfigureUpdates ? null : Strings.PortableUpdatesDisabledHint;
      }
    }

    public string PortableRemoveHint => _portable?.DataChoice == PortableDataChoice.Beside
        ? Strings.PortableRemoveDataHintBeside
        : Strings.PortableRemoveDataHintProfile;

    public bool KeyboardWatchdogEnabled {
      get => _hub.Current.KeyboardWatchdogEnabled;
      set => _hub.Update(settings => settings with { KeyboardWatchdogEnabled = value });
    }

    public bool RestartAfterFreezeEnabled {
      get => _hub.Current.RestartAfterFreezeEnabled;
      set => _hub.Update(settings => settings with { RestartAfterFreezeEnabled = value });
    }

    public bool StatisticsEnabled {
      get => _hub.Current.StatisticsEnabled;
      set => _hub.Update(settings => settings with { StatisticsEnabled = value });
    }

    public bool AnalysisLogEnabled {
      get => _hub.Current.AnalysisLogEnabled;
      set => _hub.Update(settings => settings with { AnalysisLogEnabled = value });
    }

    public bool CrashReportsEnabled {
      get => _hub.Current.DiagnosticsConsent.CrashReports;
      set => UpdateConsent(consent => consent with { CrashReports = value });
    }

    public bool UsageDigestEnabled {
      get => _hub.Current.DiagnosticsConsent.UsageDigest;
      set => UpdateConsent(consent => consent with { UsageDigest = value });
    }

    public void RemovePortableData() {
      _portable?.RemoveData();
    }

    // The hub outlives the settings window, so the window's models let go of it on close.
    public void Dispose() {
      _hub.Changed -= OnHubChanged;
    }

    private void OnHubChanged(Settings settings) {
      OnPropertyChanged(string.Empty);
    }

    private void UpdateConsent(Func<DiagnosticsConsent, DiagnosticsConsent> change) {
      _hub.Update(settings => settings with {
        DiagnosticsConsent = change(settings.DiagnosticsConsent),
      });
    }

    private bool Triggers(TriggerKeys key) {
      return (_hub.Current.TriggerKeys & key) != 0;
    }

    private void SetTrigger(TriggerKeys key, bool on) {
      _hub.Update(settings => settings with {
        TriggerKeys = on ? settings.TriggerKeys | key : settings.TriggerKeys & ~key,
      });
    }
  }
}
