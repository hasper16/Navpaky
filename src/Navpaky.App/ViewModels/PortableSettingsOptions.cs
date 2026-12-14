using Navpaky.App.Updates;

namespace Navpaky.App.ViewModels {
  internal sealed record PortableSettingsOptions(
      bool CanConfigureUpdates, PortableDataChoice? DataChoice, Action RemoveData);
}
