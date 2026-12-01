using Navpaky.App.Updates;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  public sealed class MachineHooksTests {
    [Fact]
    public void BeforeUninstallClosesOthersThenUnregisters() {
      var steps = new List<string>();

      new MachineHooks(() => steps.Add("unregister"), () => steps.Add("close")).BeforeUninstall();

      Assert.Equal(["close", "unregister"], steps);
    }
  }
}
