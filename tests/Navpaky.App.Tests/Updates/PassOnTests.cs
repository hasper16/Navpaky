using System.IO;
using Navpaky.App.Updates;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  public sealed class PassOnTests {
    private const string _personal = @"C:\Users\Invented\Navpaky";
    private const string _machine = @"C:\Program Files\Navpaky";

    private readonly List<string> _steps = [];
    private string? _failing;

    // The mark comes first, so a stub that hasn't run can't change the choice in between.
    [Fact]
    public void MarksThenPassesOnSignInThenTheShortcut() {
      PassOn().Run(_personal);

      Assert.Equal(
          ["mark", $@"sign-in to {_machine}\Navpaky.exe", $"{_personal} to {_machine}"],
          _steps);
    }

    [Fact]
    public void CanRunTwice() {
      PassOn passOn = PassOn();

      passOn.Run(_personal);
      passOn.Run(_personal);

      Assert.Equal(_steps[..3], _steps[3..]);
    }

    [Theory]
    [InlineData("mark", 1)]
    [InlineData("sign-in", 2)]
    [InlineData(_personal, 3)]
    public void AnErrorStopsTheRestAndReachesTheCaller(string failing, int steps) {
      _failing = failing;

      Assert.Throws<IOException>(() => PassOn().Run(_personal));

      Assert.Equal(steps, _steps.Count);
    }

    private PassOn PassOn() {
      return new PassOn(
          _machine,
          () => Step("mark"),
          exe => Step($"sign-in to {exe}"),
          (from, to) => Step($"{from} to {to}"));
    }

    private void Step(string step) {
      _steps.Add(step);
      if (_failing is not null && step.StartsWith(_failing, StringComparison.Ordinal)) {
        throw new IOException("invented");
      }
    }
  }
}
