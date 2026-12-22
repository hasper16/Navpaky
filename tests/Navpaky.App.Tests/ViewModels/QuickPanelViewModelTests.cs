using System.Globalization;
using Navpaky.App.ViewModels;
using Navpaky.Core;
using Navpaky.Core.Detection;
using Navpaky.Core.Statistics;
using Navpaky.Core.Tests;
using Xunit;

namespace Navpaky.App.Tests.ViewModels {
  public sealed class QuickPanelViewModelTests : IDisposable {
    private static readonly DateOnly _today = new(2026, 11, 22);
    private static readonly CurrentApp _telegram =
        new(new AppId(@"C:\Apps\Telegram\Telegram.exe"), "Telegram");

    private readonly ManualClock _clock = new();
    private readonly SettingsHub _hub;
    private readonly TrayViewModel _tray;
    private StatsDocument _stats = StatsDocument.Empty;

    public QuickPanelViewModelTests() {
      _hub = new SettingsHub(new Settings(), _ => { }, _clock);
      _tray = new TrayViewModel(_hub, _clock, () => { });
    }

    public void Dispose() {
      _hub.Dispose();
    }

    [Fact]
    public void TurningAutoCorrectionOffShowsOff() {
      QuickPanelViewModel panel = Panel();

      panel.AutoCorrection = false;

      Assert.False(_hub.Current.AutoCorrectionEnabled);
      Assert.Equal(TrayState.Off, panel.State);
    }

    [Fact]
    public void APresetPausesAndTheSamePresetResumes() {
      QuickPanelViewModel panel = Panel();

      panel.ChoosePause(PausePreset.ThirtyMinutes);
      Assert.Equal(TrayState.Paused, panel.State);
      Assert.Equal(PausePreset.ThirtyMinutes, panel.ActivePause);

      panel.ChoosePause(PausePreset.ThirtyMinutes);
      Assert.Equal(TrayState.Active, panel.State);
      Assert.Null(panel.ActivePause);
    }

    [Fact]
    public void ChoosingTheActiveSensitivityKeepsIt() {
      QuickPanelViewModel panel = Panel();

      panel.ChooseSensitivity(Sensitivity.Balanced);
      panel.ChooseSensitivity(Sensitivity.Cautious);

      Assert.Equal(Sensitivity.Cautious, _hub.Current.Sensitivity);
      Assert.Equal(Sensitivity.Cautious, panel.Sensitivity);
    }

    [Fact]
    public void AReopenedPanelShowsAndResumesThePause() {
      Panel().ChoosePause(PausePreset.ThirtyMinutes);

      QuickPanelViewModel reopened = Panel();
      Assert.Equal(PausePreset.ThirtyMinutes, reopened.ActivePause);
      reopened.ChoosePause(PausePreset.ThirtyMinutes);

      Assert.Equal(TrayState.Active, reopened.State);
    }

    [Fact]
    public void TheCurrentAppCanBeTurnedOff() {
      _tray.CurrentApp = _telegram;
      QuickPanelViewModel panel = Panel();

      Assert.Equal("Telegram", panel.CurrentAppName);
      panel.CurrentAppEnabled = false;

      Assert.True(_hub.Current.ExcludedApps.Contains(_telegram.Id));
      Assert.False(panel.CurrentAppEnabled);
    }

    // fix-store-ui-texts: "In {app}" read badly, and "У {app}" was wrong Ukrainian.
    [Fact]
    public void TheCurrentAppRowIsTheAppsNameAlone() {
      _tray.CurrentApp = _telegram;

      Assert.Equal("Telegram", Panel().CurrentAppText);
    }

    [Fact]
    public void TodayShowsCorrectionsUndosAndTheShareKept() {
      DayStats day = DayStats.Empty(_today);
      for (int i = 0; i < 4; i++) {
        day = day.Add(StatCounter.AutoCorrections);
      }

      _stats = new StatsDocument([day.Add(StatCounter.Undos)]);
      QuickPanelViewModel panel = Panel();

      Assert.True(panel.ShowStatistics);
      Assert.Equal((4L, 1L, 75), (panel.CorrectionsToday, panel.UndosToday, panel.KeptPercent));
    }

    [Fact]
    public void NoCorrectionsTodayHasNoShare() {
      Assert.Null(Panel().KeptPercent);
    }

    [Fact]
    public void StatisticsOffHidesTheStrip() {
      _hub.Update(settings => settings with { StatisticsEnabled = false });

      Assert.False(Panel().ShowStatistics);
    }

    [Fact]
    public void LanguageNameIsTheLanguagesOwnName() {
      _tray.LanguageCode = "UK";

      Assert.Equal("Українська", Panel().LanguageName);
    }

    [Fact]
    public void OnTurkishWindowsALanguageKeepsItsOwnCapital() {
      CultureInfo before = CultureInfo.CurrentCulture;
      try {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
        _tray.LanguageCode = "IT";

        Assert.Equal("Italiano", Panel().LanguageName);
      } finally {
        CultureInfo.CurrentCulture = before;
      }
    }

    private QuickPanelViewModel Panel() {
      return new QuickPanelViewModel(_hub, _tray, () => _stats, () => _today);
    }
  }
}
