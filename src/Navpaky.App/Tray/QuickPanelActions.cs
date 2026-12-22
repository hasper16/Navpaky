using Navpaky.Core.Languages;

namespace Navpaky.App.Tray {
  // What the quick panel asks of the app beyond the settings it changes itself. Changed
  // redraws the tray after the panel changed something.
  internal sealed record QuickPanelActions(
      Action SwitchLayout,
      Action<LayoutId> UseLayout,
      Action LeaveLastWordAlone,
      Action<string> TakeWordBack,
      Action OpenSettings,
      Action OpenWelcome,
      Action OpenStatistics,
      Action Quit,
      Action Changed);
}
