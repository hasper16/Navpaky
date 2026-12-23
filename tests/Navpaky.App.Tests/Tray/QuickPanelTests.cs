using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Navpaky.App.Tray;
using Navpaky.App.ViewModels;
using Navpaky.Core;
using Navpaky.Core.Languages;
using Navpaky.Core.Statistics;
using Navpaky.Core.Tests;
using Navpaky.Ui;
using Xunit;

namespace Navpaky.App.Tests.Tray {
  // Spec tray-and-settings: the quick panel's Layout choice, last Word, Pause and size.
  [Collection(nameof(Sta))]
  public sealed class QuickPanelTests {
    private static readonly LayoutId _us = new(0x409);
    private static readonly LayoutId _ukrainian = new(0x422);

    private readonly List<string> _asked = [];

    [Fact]
    public void ALayoutIsAskedForAndShownOnlyOnceItIsThere() {
      bool? right = null;
      bool? wrong = null;
      string name = string.Empty;
      Open((panel, model, tray) => {
        ToggleButton chosen = Descendants<ToggleButton>((Visual)panel.FindName("Layouts")).Last();
        name = AutomationProperties.GetName(chosen);
        Turn(chosen);
        wrong = chosen.IsChecked;
        tray.Layout = _ukrainian;
        model.Refresh();
        right = chosen.IsChecked;
      });

      Assert.Equal("Українська", name);
      Assert.Equal(["layout 1058"], _asked);
      Assert.Equal((false, true), (wrong, right));
    }

    [Fact]
    public void TheLastWordIsLeftAloneNamedAndTakenBack() {
      List<string> notes = [];
      Open((panel, model, tray) => {
        var note = (TextBlock)panel.FindName("LastWordNote");
        var leave = (Button)panel.FindName("LeaveWord");
        var back = (Button)panel.FindName("TakeBack");
        notes.Add($"{note.Text} {leave.IsEnabled} {back.IsVisible}");

        tray.OffersLastWord = true;
        model.Refresh();
        Sta.Flush();
        notes.Add($"{note.Text} {leave.IsEnabled} {back.IsVisible}");
        Press(leave);

        tray.OffersLastWord = false;
        model.ShowLeftWord("zorbit");
        Sta.Flush();
        notes.Add($"{note.Text} {leave.IsVisible} {back.IsVisible}");
        Press(back);
        Sta.Flush();
        notes.Add($"{note.Text} {leave.IsEnabled} {back.IsVisible}");
      });

      Assert.Equal(
          [
              "There is no recent word. False False", " True False",
              "Navpaky will never correct “zorbit”. False True",
              "There is no recent word. False False",
          ],
          notes);
      Assert.Equal(["leave", "back zorbit"], _asked);
    }

    [Fact]
    public void ResumeIsThereDuringEveryPause() {
      List<bool> shown = [];
      Open((panel, model, tray) => {
        var resume = (Button)panel.FindName("Resume");
        shown.Add(resume.IsVisible);
        tray.Pause(PausePreset.OneDay);
        model.Refresh();
        Sta.Flush();
        shown.Add(resume.IsVisible);
        Press(resume);
        Sta.Flush();
        shown.Add(resume.IsVisible);
      });

      Assert.Equal([false, true, false], shown);
    }

    // The same way for a screen reader, a click and the keyboard.
    [Fact]
    public void ASegmentIsChosenAndStaysChosen() {
      List<string> states = [];
      Open((panel, model, tray) => {
        var cautious = (ToggleButton)panel.FindName("SensCautious");
        var day = (ToggleButton)panel.FindName("PauseDay");
        for (int i = 0; i < 2; i++) {
          Turn(cautious);
          Turn(day);
          states.Add(
              $"{model.Sensitivity} {cautious.IsChecked} {model.ActivePause} {day.IsChecked}");
        }
      });

      Assert.Equal(["Cautious True OneDay True", "Cautious True  False"], states);
    }

    [Theory]
    [InlineData(500)]
    [InlineData(5000)]
    public void ThePanelStaysInsideTheWorkAreaAsItGrows(int height) {
      var area = new Rect(-20_000, 100, 1024, height);
      List<Rect> places = [];
      Open((panel, model, tray) => {
        panel.ShowIn(area, new Point(-19_000, area.Bottom + 10));
        Sta.Flush();
        places.Add(new Rect(panel.Left, panel.Top, panel.ActualWidth, panel.ActualHeight));
        tray.Pause(PausePreset.OneDay);
        model.Refresh();
        Sta.Flush();
        places.Add(new Rect(panel.Left, panel.Top, panel.ActualWidth, panel.ActualHeight));
      });

      // Windows puts a window on whole pixels.
      Rect allowed = Rect.Inflate(area, 1, 1);
      Assert.All(places, place => {
        Assert.True(allowed.Contains(place), $"{place} in {area}");
        Assert.Equal(area.Bottom, place.Bottom, 1.0);
      });
      Assert.Equal(height == 5000, places[1].Height > places[0].Height);
    }

    // Every control a user can reach has a name, and the strip's name has its figures.
    [Fact]
    public void EveryControlHasAName() {
      List<string> names = [];
      Open((panel, model, tray) => {
        tray.Pause(PausePreset.OneDay);
        model.ShowLeftWord("zorbit");
        Sta.Flush();
        names.AddRange(Descendants<ButtonBase>(panel)
            .Where(button => button.IsVisible && button.Focusable)
            .Select(button => UIElementAutomationPeer.CreatePeerForElement(button).GetName()));
      });

      Assert.DoesNotContain(string.Empty, names);
      Assert.Contains(names, name => name.Contains("≈ 0 s", StringComparison.Ordinal));
      Assert.Contains(Strings.QuickTakeBack, names);
      Assert.Contains(Strings.MenuResume, names);
      Assert.Contains(Strings.QuickPauseDay, names);
    }

    private static void Turn(ToggleButton segment) {
      ((IToggleProvider)new ToggleButtonAutomationPeer(segment)).Toggle();
    }

    private static void Press(Button button) {
      button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
    }

    private static IEnumerable<T> Descendants<T>(DependencyObject root)
        where T : DependencyObject {
      for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++) {
        DependencyObject child = VisualTreeHelper.GetChild(root, i);
        if (child is T found) {
          yield return found;
        }

        foreach (T inner in Descendants<T>(child)) {
          yield return inner;
        }
      }
    }

    private void Open(Action<QuickPanel, QuickPanelViewModel, TrayViewModel> check) {
      Sta.Run(() => {
        Sta.EnsureApplication();
        CultureInfo before = Localizer.Instance.Culture;
        Localizer.Instance.Use(CultureInfo.GetCultureInfo("en"));
        var clock = new ManualClock();
        using var hub = new SettingsHub(new Settings(), _ => { }, clock);
        var tray = new TrayViewModel(hub, clock, () => { }) { Layout = _us };
        var model = new QuickPanelViewModel(
            hub, tray, () => StatsDocument.Empty, () => new DateOnly(2026, 11, 22)) {
          Layouts = LayoutChoice.Of([_us, _ukrainian], _ => null),
        };
        var panel = new QuickPanel(model, new QuickPanelActions(
            () => { },
            layout => _asked.Add($"layout {layout.Value}"),
            () => _asked.Add("leave"),
            word => _asked.Add($"back {word}"),
            () => { },
            () => { },
            () => { },
            () => { },
            () => { })) {
          Left = -20_000,
          ShowActivated = false,
        };

        // Another window may take the focus at any moment, and the panel closes when it does.
        bool isChecking = true;
        panel.Closing += (_, e) => e.Cancel = isChecking;
        panel.Show();
        try {
          Sta.Flush();
          check(panel, model, tray);
        } finally {
          isChecking = false;
          panel.Close();
          Localizer.Instance.Use(before);
        }
      });
    }
  }
}
