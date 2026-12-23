using System.Globalization;
using Navpaky.App.ViewModels;
using Navpaky.Core;
using Navpaky.Core.Detection;
using Navpaky.Core.Languages;
using Navpaky.Core.Statistics;
using Navpaky.Core.Tests;
using Xunit;

namespace Navpaky.App.Tests.ViewModels {
  public sealed class QuickPanelViewModelTests : IDisposable {
    private static readonly DateOnly _today = new(2026, 11, 22);
    private static readonly CurrentApp _telegram =
        new(new AppId(@"C:\Apps\Telegram\Telegram.exe"), "Telegram");

    private static readonly LayoutId _ukrainian = new(0x422);
    private static readonly LayoutId _us = new(0x409);
    private static readonly LayoutId _dvorak = new(0x10409);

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
      _tray.Layout = _ukrainian;

      Assert.Equal("Українська", Panel().LanguageName);
    }

    [Fact]
    public void OnTurkishWindowsALanguageKeepsItsOwnCapital() {
      CultureInfo before = CultureInfo.CurrentCulture;
      try {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
        _tray.Layout = new LayoutId(0x410);

        Assert.Equal("Italiano", Panel().LanguageName);
      } finally {
        CultureInfo.CurrentCulture = before;
      }
    }

    [Fact]
    public void OneLayoutGivesNoChoice() {
      Assert.False(Panel(_us).HasLayoutChoice);
      Assert.True(Panel(_us, _ukrainian).HasLayoutChoice);
    }

    // Georgian has capital forms in Unicode, but nobody writes a name with one.
    [Fact]
    public void GeorgianNameHasNoCapital() {
      Assert.Equal("ქართული", LayoutChoice.LanguageName("KA"));
      Assert.Equal("Հայերեն", LayoutChoice.LanguageName("HY"));
    }

    [Fact]
    public void LayoutsAreNamedByLanguage() {
      Assert.Equal(["English", "Українська"], Names(Panel(_us, _ukrainian)));
    }

    [Fact]
    public void TwoLayoutsOfOneLanguageAreToldApart() {
      Assert.Equal(
          [
              "English (United States) – Text409",
              "Українська",
              "English (United States) – Text10409",
          ],
          Names(Panel(_us, _ukrainian, _dvorak)));
    }

    [Fact]
    public void TheLayoutOfTheAppIsTheActiveOne() {
      QuickPanelViewModel panel = Panel(_us, _ukrainian, _dvorak);
      _tray.Layout = _dvorak;

      panel.Refresh();

      Assert.Equal([false, false, true], panel.Layouts.Select(layout => layout.IsCurrent));
    }

    [Fact]
    public void WithoutALastWordTheButtonIsOff() {
      QuickPanelViewModel panel = Panel();
      Assert.Equal((false, Strings.QuickNoLastWord), (panel.CanLeaveWord, panel.LastWordNote));

      _tray.OffersLastWord = true;

      Assert.Equal((true, string.Empty), (panel.CanLeaveWord, panel.LastWordNote));
    }

    [Fact]
    public void TheWordLeftAloneIsNamedAndCanBeTakenBack() {
      QuickPanelViewModel panel = Panel();

      panel.ShowLeftWord("zorbit");
      Assert.True(panel.HasLeftWord);
      Assert.Contains("zorbit", panel.LastWordNote, StringComparison.Ordinal);

      Assert.Equal("zorbit", panel.TakeWordBack());
      Assert.Equal((false, Strings.QuickNoLastWord), (panel.HasLeftWord, panel.LastWordNote));
    }

    [Fact]
    public void AFullListIsSaid() {
      _tray.OffersLastWord = true;
      QuickPanelViewModel panel = Panel();

      panel.ShowLeftWord(null);

      Assert.Equal((false, Strings.QuickWordNoRoom), (panel.HasLeftWord, panel.LastWordNote));

      _tray.OffersLastWord = false;

      Assert.Equal(Strings.QuickNoLastWord, panel.LastWordNote);
    }

    [Theory]
    [InlineData(0, "≈ 0 s")]
    [InlineData(11, "≈ 55 s")]
    [InlineData(12, "≈ 1 min")]
    [InlineData(719, "≈ 59 min")]
    [InlineData(750, "≈ 1 h 2 min")]
    public void TheWeekShowsItsTotalAndTheTimeSaved(int corrections, string saved) {
      _stats = new StatsDocument([
          Corrected(_today.AddDays(-7), 100), Corrected(_today.AddDays(-6), corrections)]);
      QuickPanelViewModel panel = Panel();

      Assert.Equal((corrections, saved), (panel.CorrectionsWeek, panel.TimeSaved));
      Assert.Contains(saved, panel.StatisticsText, StringComparison.Ordinal);
      Assert.Contains(
          $"{corrections} corrected in 7 days", panel.StatisticsText, StringComparison.Ordinal);
    }

    // After a restart no preset is marked, so Resume is the way out.
    [Fact]
    public void APauseFromBeforeARestartCanBeResumed() {
      _hub.Update(settings => settings with { PausedUntil = _clock.Now.AddHours(20) });
      QuickPanelViewModel panel = Panel();
      Assert.Equal((true, null), (panel.IsPaused, panel.ActivePause));

      panel.Resume();

      Assert.False(panel.IsPaused);
      Assert.Null(_hub.Current.PausedUntil);
    }

    private static DayStats Corrected(DateOnly date, int corrections) {
      DayStats day = DayStats.Empty(date);
      for (int i = 0; i < corrections; i++) {
        day = day.Add(StatCounter.AutoCorrections);
      }

      return day;
    }

    private static IEnumerable<string> Names(QuickPanelViewModel panel) {
      return panel.Layouts.Select(layout => layout.Name);
    }

    private QuickPanelViewModel Panel(params LayoutId[] layouts) {
      return new QuickPanelViewModel(_hub, _tray, () => _stats, () => _today) {
        Layouts = LayoutChoice.Of(layouts, layout => $"Text{layout.Value:x}"),
      };
    }
  }
}
