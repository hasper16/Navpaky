using System.IO;
using Navpaky.App.Updates;
using Velopack;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  public sealed class AllUsersLeavingTests : IDisposable {
    private const string _usable = @"C:\Users\Invented\AppData\Local\Navpaky";
    private const string _gone = @"C:\Users\Invented\Tools\Navpaky";
    private const string _damaged = @"C:\Users\Invented\Apps\Navpaky";

    private readonly string _root = Directory.CreateTempSubdirectory("navpaky-tests").FullName;
    private readonly DataFolders _data;
    private readonly List<string> _steps = [];

    public AllUsersLeavingTests() {
      _data = new DataFolders(
          Path.Join(_root, "Roaming", "Navpaky"), Path.Join(_root, "Local", "Navpaky"));
      Directory.CreateDirectory(_data.Settings);
    }

    public void Dispose() {
      Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void BesideAPersonalInstallTheChoicesPassToItAndNothingIsAsked() {
      Leaving(entry: _usable).Run();

      Assert.Equal([$"pass on {_usable}"], _steps);
    }

    // The all-users setup this approver ran may have deleted their entry.
    [Fact]
    public void ASavedCopyFindsTheInstallWhenTheEntryIsLost() {
      Leaving(entry: null, saved: _usable).Run();

      Assert.Equal([$"pass on {_usable}"], _steps);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(_gone, null)]
    [InlineData(null, _gone)]
    [InlineData(_gone, _gone)]
    public void WithNoPersonalInstallItCleansUpAndAsks(string? entry, string? saved) {
      Leaving(entry, saved).Run();

      Assert.Equal(["sign-in off", "shortcut", "ask"], _steps);
    }

    // A per-user install whose manifest or files can't be read still shares the data.
    [Theory]
    [InlineData(_damaged, null)]
    [InlineData(null, _damaged)]
    [InlineData(_gone, _damaged)]
    public void WhenAnEntryOrCopyNamesAnUncheckedFolderNothingChanges(
        string? entry, string? saved) {
      Leaving(entry, saved).Run();

      Assert.Empty(_steps);
    }

    [Fact]
    public void WhenTheEntryCannotBeReadNothingChanges() {
      Leaving(entry: () => throw new IOException("invented")).Run();

      Assert.Empty(_steps);
    }

    // A damaged copy may still name a per-user install that uses the data.
    [Fact]
    public void WhenTheCopyIsDamagedNothingChanges() {
      Leaving(entry: () => null, saved: () => throw new InvalidDataException("invented")).Run();

      Assert.Empty(_steps);
    }

    [Fact]
    public void WhenTheCopyCannotBeReadNothingChanges() {
      Leaving(entry: () => null, saved: () => throw new NotSupportedException("invented")).Run();

      Assert.Empty(_steps);
    }

    // Asking instead could delete the data the per-user install still uses.
    [Fact]
    public void WhenPassingOnFailsNothingIsAsked() {
      AllUsersLeaving leaving = Leaving(
          () => _usable,
          () => null,
          root => {
            _steps.Add($"pass on {root}");
            throw new UnauthorizedAccessException("invented");
          });

      leaving.Run();

      Assert.Equal([$"pass on {_usable}"], _steps);
    }

    private AllUsersLeaving Leaving(string? entry, string? saved = null) {
      return Leaving(() => entry, () => saved);
    }

    private AllUsersLeaving Leaving(
        Func<string?> entry, Func<string?>? saved = null, Action<string>? passOn = null) {
      return new AllUsersLeaving(
          entry,
          saved ?? (() => null),
          location => location == _usable
              ? new InstalledCopy(_usable, SemanticVersion.Parse("0.2.0"))
              : null,
          location => location == _gone,
          passOn ?? (root => _steps.Add($"pass on {root}")),
          new Uninstaller(
              _data,
              () => _steps.Add("sign-in off"),
              () => _steps.Add("shortcut"),
              _ => _steps.Add("ask")));
    }
  }
}
