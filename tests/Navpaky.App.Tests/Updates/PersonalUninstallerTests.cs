using System.IO;
using Navpaky.App.Updates;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  public sealed class PersonalUninstallerTests : IDisposable {
    private readonly string _root = Directory.CreateTempSubdirectory("navpaky-tests").FullName;
    private readonly DataFolders _data;
    private readonly List<string> _steps = [];
    private string? _failing;

    public PersonalUninstallerTests() {
      _data = new DataFolders(
          Path.Join(_root, "Roaming", "Navpaky"), Path.Join(_root, "Local", "Navpaky"));
      Directory.CreateDirectory(_data.Settings);
      Directory.CreateDirectory(_data.Local);
    }

    public void Dispose() {
      Directory.Delete(_root, recursive: true);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(true, false)]
    public void BesideAnAllUsersInstallTheChoicesPassOnAndNothingIsAsked(
        bool keepData, bool data) {
      Run(() => true, keepData, data);

      Assert.Equal(["forget", "pass on"], _steps);
    }

    [Theory]
    [InlineData(false, true, true)]
    [InlineData(false, false, false)]
    [InlineData(true, true, false)]
    [InlineData(true, false, false)]
    public void OnItsOwnItCleansUpAndAsksUnlessTheDataMustStay(
        bool keepData, bool data, bool asks) {
      Run(() => false, keepData, data);

      string[] cleanUp = ["forget", "sign-in off", "shortcut", "clear mark"];
      Assert.Equal(asks ? [.. cleanUp, "ask"] : cleanUp, _steps);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(true, false)]
    public void WhenNobodyCanTellNothingChanges(bool keepData, bool data) {
      Run(() => throw new UnauthorizedAccessException("invented"), keepData, data);

      Assert.Equal(["forget"], _steps);
    }

    // Turning sign-in off instead would lose a choice the all-users install still needs.
    [Fact]
    public void WhenPassingOnFailsNothingElseHappens() {
      Run(() => true, keepData: false, data: true, failing: "pass on");

      Assert.Equal(["forget", "pass on"], _steps);
    }

    [Fact]
    public void ACopyThatCannotBeDeletedDoesNotStopTheRest() {
      Run(() => true, keepData: false, data: true, failing: "forget");

      Assert.Equal(["forget", "pass on"], _steps);
    }

    [Fact]
    public void AMarkThatCannotBeClearedDoesNotStopTheQuestion() {
      Run(() => false, keepData: false, data: true, failing: "clear mark");

      Assert.Equal("ask", _steps[^1]);
    }

    private void Run(Func<bool> isLeft, bool keepData, bool data, string? failing = null) {
      if (!data) {
        Directory.Delete(_data.Settings);
        Directory.Delete(_data.Local);
      }

      _failing = failing;
      var uninstaller = new Uninstaller(
          _data, () => Step("sign-in off"), () => Step("shortcut"), _ => Step("ask"));
      new PersonalUninstaller(
          () => Step("forget"),
          isLeft,
          () => Step("pass on"),
          () => Step("clear mark"),
          uninstaller,
          keepData).Run();
    }

    private void Step(string step) {
      _steps.Add(step);
      if (step == _failing) {
        throw new IOException("invented");
      }
    }
  }
}
