using System.IO;
using Navpaky.App.Updates;
using Velopack;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  public sealed class InstallEntryStartupTests {
    private static readonly InstallPair _pair = new(
        new InstalledCopy(@"C:\Users\Invented\Navpaky", SemanticVersion.Parse("0.2.0")),
        new InstalledCopy(@"C:\Program Files\Navpaky", SemanticVersion.Parse("0.2.0")));

    private static readonly string[] _names = ["tidy", "put back", "save", "repair sign-in"];

    private static readonly InstallPair _older = _pair with {
      AllUsers = new InstalledCopy(@"C:\Program Files\Navpaky", SemanticVersion.Parse("0.1.0")),
    };

    private readonly List<string> _steps = [];
    private InstallPair? _found = _pair;
    private string? _failing;

    [Fact]
    public async Task RunsEachStepInOrderThenLooksForTwoInstalls() {
      InstallEntryStartup startup = Startup();

      startup.Start();

      Assert.Equal(_pair, await startup.FindAsync());
      Assert.Equal([.. _names, "find"], _steps);
    }

    // Design D8 of update-all-users-beside-own-install: the removal never sees an older all-users
    // install; the offer does.
    [Fact]
    public async Task AnOlderAllUsersInstallIsFoundOnlyForTheOffer() {
      _found = _older;
      InstallEntryStartup startup = Startup();
      startup.Start();

      Assert.Null(await startup.FindAsync());
      Assert.Equal(_older, await startup.FindBothAsync());
    }

    // The offer's check and a removal after a takeover both wait for the same run.
    [Fact]
    public async Task TheEntryIsPutBackAndSavedOncePerStart() {
      InstallEntryStartup startup = Startup();

      startup.Start();
      startup.Start();
      await startup.FindAsync();
      await startup.FindAsync();

      Assert.Equal([.. _names, "find", "find"], _steps);
    }

    [Fact]
    public async Task LookingWaitsUntilTheEntryIsBackAndSaved() {
      using var gate = new ManualResetEventSlim();
      var startup = new InstallEntryStartup(
          [
            () => {
              gate.Wait(TestContext.Current.CancellationToken);
              _steps.Add("tidy");
            },
            .. _names.Skip(1).Select(name => (Action)(() => Step(name))),
          ],
          Find);
      startup.Start();

      Task<InstallPair?> found = startup.FindAsync();
      Assert.Empty(_steps);
      gate.Set();
      await found;

      Assert.Equal([.. _names, "find"], _steps);
    }

    [Theory]
    [InlineData("tidy")]
    [InlineData("put back")]
    [InlineData("save")]
    [InlineData("repair sign-in")]
    public async Task AnErrorDoesNotStopTheLaterSteps(string failing) {
      _failing = failing;
      InstallEntryStartup startup = Startup();

      startup.Start();

      Assert.Equal(_pair, await startup.FindAsync());
      Assert.Equal([.. _names, "find"], _steps);
    }

    [Fact]
    public async Task AnErrorWhileLookingFindsNothing() {
      _failing = "find";
      InstallEntryStartup startup = Startup();
      startup.Start();

      Assert.Null(await startup.FindAsync());
    }

    // A second Navpaky exits before its start, so nothing happens without the claim.
    [Fact]
    public async Task NothingIsPutBackOrSavedWithoutAStart() {
      await Assert.ThrowsAsync<InvalidOperationException>(() => Startup().FindAsync());

      Assert.Empty(_steps);
    }

    private InstallEntryStartup Startup() {
      return new InstallEntryStartup(
          [.. _names.Select(name => (Action)(() => Step(name)))], Find);
    }

    private InstallPair? Find() {
      Step("find");
      return _found;
    }

    private void Step(string step) {
      _steps.Add(step);
      if (step == _failing) {
        throw new IOException("invented");
      }
    }
  }
}
