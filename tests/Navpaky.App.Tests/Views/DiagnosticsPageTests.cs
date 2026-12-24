using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Media;
using Navpaky.App.Telemetry;
using Navpaky.App.Tests.Telemetry;
using Navpaky.App.ViewModels;
using Navpaky.App.Views;
using Navpaky.Core;
using Navpaky.Core.Tests;
using Navpaky.Ui;
using Xunit;

namespace Navpaky.App.Tests.Views {
  // Spec telemetry "Report controls only with a server": what the keyboard and a screen reader
  // reach on the Diagnostics page, and what is drawn.
  [Collection(nameof(Sta))]
  public sealed class DiagnosticsPageTests {
    private static readonly string[] _always = [
        "StatisticsEnabled", "AnalysisLogEnabled", "OpenExport", "PrivacyNote", "KeyboardWatchdog",
        "RestartAfterFreeze"];

    private static readonly string[] _reports = ["TelemetryNote", "ShowWhatWasSent"];

    private static readonly string[] _signUp = [
        "SignUpTitle", "SignUpEmail", "SignUpNewVersions", "SignUpReportedProblems",
        "SignUpSubmit"];

    [Fact]
    public void WithoutAServerOnlyTheLocalControlsAreThere() {
      AssertShows(new TelemetryEndpoints(), cards: 2, _always);
    }

    [Fact]
    public void ACrashReportServerBringsItsSwitchTheNoteAndWhatWasSent() {
      AssertShows(
          new TelemetryEndpoints(SentryDsn: InventedServers.Every.SentryDsn),
          cards: 3,
          [.. _always, "CrashReportsEnabled", .. _reports]);
    }

    [Fact]
    public void AUsageServerBringsItsSwitchTheNoteAndWhatWasSent() {
      AssertShows(
          new TelemetryEndpoints(UsageDigest: InventedServers.Every.UsageDigest),
          cards: 3,
          [.. _always, "UsageDigestEnabled", .. _reports]);
    }

    [Fact]
    public void ASignUpServerBringsOnlyTheSignUp() {
      AssertShows(
          new TelemetryEndpoints(SignUp: InventedServers.Every.SignUp),
          cards: 3,
          [.. _always, .. _signUp]);
    }

    [Fact]
    public void EveryServerBringsEverything() {
      AssertShows(
          InventedServers.Every,
          cards: 4,
          [.. _always, "CrashReportsEnabled", "UsageDigestEnabled", .. _reports, .. _signUp]);
    }

    private static void AssertShows(TelemetryEndpoints endpoints, int cards, string[] expected) {
      string[] all = [
          .. _always, "CrashReportsEnabled", "UsageDigestEnabled", .. _reports, .. _signUp];
      List<string> read = [];
      List<string> drawn = [];
      List<string> tabStops = [];
      string[] hiddenTexts = [];
      string[] expectedTexts = [];
      int shownCards = 0;
      double gap = 0;
      Sta.Run(() => {
        Sta.EnsureApplication();
        expectedTexts = [.. expected.Select(Text)];
        hiddenTexts = [.. all.Except(expected).Select(Text)];
        using var hub = new SettingsHub(new Settings(), _ => { }, new ManualClock());
        using var settings = new SettingsViewModel(hub);
        var page = new DiagnosticsPage(
            settings,
            new SignUpViewModel(_ => Task.FromResult(true)),
            endpoints,
            () => [],
            () => { },
            () => { });
        var window = new Window {
          Content = page,
          SizeToContent = SizeToContent.Height,
          Width = 700,
          Left = -32000,
          Top = -32000,
          ShowActivated = false,
          ShowInTaskbar = false,
        };
        window.Show();
        try {
          Sta.Flush();
          Read(UIElementAutomationPeer.CreatePeerForElement(page), read);
          foreach (FrameworkElement element in Visible(page)) {
            if (element is TextBlock text) {
              drawn.Add(text.Text);
            }

            if (element is Control { Focusable: true, IsTabStop: true }) {
              tabStops.Add(System.Windows.Automation.AutomationProperties.GetName(element));
            }
          }

          var stack = (StackPanel)page.Content;
          FrameworkElement[] shown = [.. stack.Children.OfType<FrameworkElement>()
              .Where(card => card.ActualHeight > 0)];
          shownCards = shown.Length;
          gap = stack.ActualHeight
              - shown.Sum(card => card.ActualHeight + card.Margin.Top + card.Margin.Bottom);
        } finally {
          window.Close();
        }
      });

      Assert.All(expectedTexts, text => Assert.Contains(text, read));
      Assert.All(hiddenTexts, text => {
        Assert.DoesNotContain(text, read);
        Assert.DoesNotContain(text, drawn);
        Assert.DoesNotContain(text, tabStops);
      });
      Assert.Equal(cards, shownCards);
      Assert.Equal(0, gap, precision: 1);
    }

    private static string Text(string key) {
      return Strings.ResourceManager.GetString(key, Localizer.Instance.Culture)!;
    }

    // The control view: what a screen reader walks.
    private static void Read(AutomationPeer peer, List<string> names) {
      if (peer.IsControlElement()) {
        names.Add(peer.GetName());
      }

      foreach (AutomationPeer child in peer.GetChildren() ?? []) {
        Read(child, names);
      }
    }

    private static IEnumerable<FrameworkElement> Visible(DependencyObject node) {
      if (node is FrameworkElement { IsVisible: true } element) {
        yield return element;
      }

      for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++) {
        foreach (FrameworkElement child in Visible(VisualTreeHelper.GetChild(node, i))) {
          yield return child;
        }
      }
    }
  }
}
