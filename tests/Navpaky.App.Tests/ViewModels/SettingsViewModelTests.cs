using Navpaky.App.Updates;
using Navpaky.App.ViewModels;
using Navpaky.Core;
using Navpaky.Core.Detection;
using Navpaky.Core.Tests;
using Navpaky.Win32.Store;
using Xunit;

namespace Navpaky.App.Tests.ViewModels {
  public sealed class SettingsViewModelTests : IDisposable {
    private readonly ManualClock _clock = new();
    private readonly List<Settings> _saved = [];
    private readonly List<Settings> _published = [];
    private readonly SettingsHub _hub;
    private readonly SettingsViewModel _model;

    public SettingsViewModelTests() {
      _hub = new SettingsHub(new Settings(), _saved.Add, _clock);
      _hub.Changed += _published.Add;
      _model = Create();
    }

    public void Dispose() {
      _hub.Dispose();
    }

    [Fact]
    public void ChangingAPropertyPublishesANewSnapshot() {
      _model.Sensitivity = Sensitivity.Cautious;

      Settings published = Assert.Single(_published);
      Assert.Equal(Sensitivity.Cautious, published.Sensitivity);
      Assert.Same(published, _hub.Current);
    }

    [Fact]
    public void DiagnosticsSwitchesChangeTheSettings() {
      _model.StatisticsEnabled = false;
      _model.AnalysisLogEnabled = true;

      Assert.False(_hub.Current.StatisticsEnabled);
      Assert.True(_hub.Current.AnalysisLogEnabled);
    }

    [Fact]
    public void EachTypoSwitchTurnsOnItsOwnKind() {
      _model.CorrectSwappedLetters = true;
      Assert.Equal(TypoKinds.SwappedLetters, _hub.Current.TypoKinds);

      _model.CorrectSwappedLetters = false;
      _model.CorrectNeighbouringKey = true;
      Assert.Equal(TypoKinds.NeighbouringKey, _hub.Current.TypoKinds);

      _model.CorrectNeighbouringKey = false;
      _model.CorrectUkrainianEAndY = true;
      Assert.Equal(TypoKinds.UkrainianEAndY, _hub.Current.TypoKinds);
      Assert.True(_model.CorrectUkrainianEAndY);
    }

    // Spec telemetry: settings change crash reports and the Usage Digest separately.
    [Fact]
    public void TelemetrySwitchesChangeOneConsentEach() {
      _model.CrashReportsEnabled = true;
      Assert.Equal(new DiagnosticsConsent(true, false), _hub.Current.DiagnosticsConsent);

      _model.UsageDigestEnabled = true;
      _model.CrashReportsEnabled = false;

      Assert.Equal(new DiagnosticsConsent(false, true), _hub.Current.DiagnosticsConsent);
      Assert.True(_model.UsageDigestEnabled);
    }

    [Fact]
    public void UpdateCheckSwitchChangesTheSettings() {
      _model.AutoCheckForUpdates = false;

      Assert.False(_hub.Current.AutoCheckForUpdates);
    }

    [Fact]
    public void ReadOnlyPortableModeDisablesUpdateConfigurationAndShowsHint() {
      using var portable = new SettingsViewModel(
          _hub,
          new PortableSettingsOptions(
              CanConfigureUpdates: false, PortableDataChoice.Profile, () => { }));

      Assert.True(portable.IsPortable);
      Assert.False(portable.CanConfigureUpdates);
      Assert.NotNull(portable.UpdatesDisabledHint);
      Assert.False(string.IsNullOrWhiteSpace(portable.PortableRemoveHint));
    }

    [Fact]
    public void StoreCopySaysUpdatesComeFromTheStore() {
      using var store = new SettingsViewModel(_hub, portable: null, fromStore: true);

      Assert.False(store.CanConfigureUpdates);
      Assert.Equal(Strings.StoreUpdatesHint, store.UpdatesDisabledHint);
      Assert.False(store.IsPortable);
    }

    [Theory]
    [InlineData(SignInTaskState.OffByUser, "SignInLockedByUserHint")]
    [InlineData(SignInTaskState.OffByPolicy, "SignInLockedByPolicyHint")]
    [InlineData(SignInTaskState.OnByPolicy, "SignInLockedByPolicyHint")]
    public void LockedSignInIsDisabledWithItsReason(SignInTaskState state, string hint) {
      using var store = new SettingsViewModel(
          _hub, portable: null, fromStore: true, signInLock: SignInLocks.Of(state));

      Assert.False(store.CanChangeSignIn);
      Assert.Equal(Strings.ResourceManager.GetString(hint, Strings.Culture), store.SignInHint);
    }

    [Fact]
    public void UnlockedSignInCanChange() {
      Assert.Equal(SignInLock.None.ToString(), SignInLocks.Of(SignInTaskState.On).ToString());
      Assert.True(_model.CanChangeSignIn);
      Assert.Null(_model.SignInHint);
    }

    [Fact]
    public void ALockFoundLaterShowsInTheOpenWindow() {
      var changed = new List<string?>();
      _model.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

      _model.UseSignInLock(SignInLocks.Of(SignInTaskState.OffByUser));

      Assert.False(_model.CanChangeSignIn);
      Assert.Equal(Strings.SignInLockedByUserHint, _model.SignInHint);
      Assert.Contains(nameof(SettingsViewModel.CanChangeSignIn), changed);
      Assert.Contains(nameof(SettingsViewModel.SignInHint), changed);
    }

    [Fact]
    public void RemovePortableDataInvokesAction() {
      int removed = 0;
      using var portable = new SettingsViewModel(
          _hub,
          new PortableSettingsOptions(
              CanConfigureUpdates: true, PortableDataChoice.Beside, () => removed++));

      portable.RemovePortableData();

      Assert.Equal(1, removed);
      Assert.Equal(Strings.PortableRemoveDataHintBeside, portable.PortableRemoveHint);
    }

    [Fact]
    public void SettingTheSameValueAgainPublishesNothing() {
      _model.AutoCorrectionEnabled = true;

      Assert.Empty(_published);
    }

    [Fact]
    public void RapidChangesAreSavedOnceAfterTheyStop() {
      _model.AutoCorrectionEnabled = false;
      _clock.Advance(TimeSpan.FromMilliseconds(300));
      _model.PlaySwitchSound = true;
      _clock.Advance(TimeSpan.FromMilliseconds(300));
      _model.TriggerOnTab = true;

      _clock.Advance(TimeSpan.FromMilliseconds(499));
      Assert.Empty(_saved);

      _clock.Advance(TimeSpan.FromMilliseconds(1));
      Settings saved = Assert.Single(_saved);
      Assert.Equal(
          new Settings(
              AutoCorrectionEnabled: false,
              TriggerKeys: TriggerKeys.Space | TriggerKeys.Enter | TriggerKeys.Tab,
              PlaySwitchSound: true),
          saved);
    }

    [Fact]
    public void ChosenIndicatorStyleReachesTheSettings() {
      _model.CursorIndicatorStyle = CursorIndicatorStyle.Underline;

      Assert.Equal(CursorIndicatorStyle.Underline, _hub.Current.CursorIndicatorStyle);
    }

    [Fact]
    public void FlushSavesAPendingChangeAtOnce() {
      _model.ShowCursorIndicator = false;

      _hub.Flush();

      Assert.False(Assert.Single(_saved).ShowCursorIndicator);
      _clock.Advance(TimeSpan.FromSeconds(1));
      Assert.Single(_saved);
    }

    [Fact]
    public void TurningATriggerKeyOffKeepsTheOthers() {
      _model.TriggerOnEnter = false;

      Assert.Equal(TriggerKeys.Space, _hub.Current.TriggerKeys);
      Assert.True(_model.TriggerOnSpace);
      Assert.False(_model.TriggerOnEnter);
    }

    [Fact]
    public void AChangeFromElsewhereIsAnnouncedToTheView() {
      var announced = new List<string?>();
      _model.PropertyChanged += (_, e) => announced.Add(e.PropertyName);

      _hub.Update(settings => settings with { AutoCorrectionEnabled = false });

      Assert.False(_model.AutoCorrectionEnabled);
      Assert.Contains(string.Empty, announced);
    }

    [Fact]
    public void ADisposedModelNoLongerFollowsTheHub() {
      using SettingsViewModel model = Create();
      var announced = new List<string?>();
      model.PropertyChanged += (_, e) => announced.Add(e.PropertyName);

      model.Dispose();
      _hub.Update(settings => settings with { AutoCorrectionEnabled = false });

      Assert.Empty(announced);
    }

    private SettingsViewModel Create() {
      return new SettingsViewModel(_hub);
    }
  }
}
