using Xunit;

namespace Navpaky.Win32.Tests.Layouts {
  // One class at a time may load Layouts: KeyMapReader decides by the length of the session's list
  // whether it loaded the Layout, so a class that unloads one meanwhile makes it leave its own.
  [CollectionDefinition(nameof(LoadsLayouts))]
  public sealed class LoadsLayouts;
}
