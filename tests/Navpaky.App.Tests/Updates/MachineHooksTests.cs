using Navpaky.App.Updates;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  public sealed class MachineHooksTests {
    private readonly List<string> _steps = [];

    [Fact]
    public void AfterUpdateRefreshesTheEntryWithTheNewVersion() {
      Hooks().AfterUpdate("0.2.0");

      Assert.Equal(["entry 0.2.0"], _steps);
    }

    [Fact]
    public void BeforeUpdateClosesOthers() {
      Hooks().BeforeUpdate();

      Assert.Equal(["close"], _steps);
    }

    [Fact]
    public void BeforeUninstallClosesOthersThenUnregisters() {
      Hooks().BeforeUninstall();

      Assert.Equal(["close", "unregister"], _steps);
    }

    private MachineHooks Hooks() {
      return new MachineHooks(
          version => _steps.Add($"entry {version}"),
          () => _steps.Add("unregister"),
          () => _steps.Add("close"));
    }
  }
}
