using System.Windows;
using Navpaky.App.Feedback;
using Xunit;

namespace Navpaky.App.Tests.Feedback {
  // Spec app-lifecycle, "Launch splash": the card closes by itself after about three seconds.
  [Collection(nameof(Sta))]
  public sealed class LaunchSplashTests {
    [Fact]
    public void ClosesByItselfAfterAboutThreeSeconds() {
      (bool ShownFirst, bool OpenAfter) result = default;
      Sta.Run(() => {
        Sta.EnsureApplication();
        LaunchSplash.Show("Hello", "EN", dark: false);
        Window splash = Application.Current.Windows.OfType<Window>()
            .Single(window => window.Title == LaunchSplash.WindowTitle);
        bool shown = splash.IsVisible;
        Sta.Wait(TimeSpan.FromSeconds(4.5));
        result = (shown, Application.Current.Windows.OfType<Window>().Contains(splash));
      });

      Assert.True(result.ShownFirst);
      Assert.False(result.OpenAfter);
    }
  }
}
