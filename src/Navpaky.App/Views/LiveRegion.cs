using System.Windows.Automation.Peers;
using System.Windows.Controls;

namespace Navpaky.App.Views {
  // WPF marks a live region but doesn't tell screen readers when its text changes.
  internal static class LiveRegion {
    public static void Announce(TextBlock status) {
      if (status.Text.Length > 0) {
        UIElementAutomationPeer.CreatePeerForElement(status)
            ?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
      }
    }
  }
}
