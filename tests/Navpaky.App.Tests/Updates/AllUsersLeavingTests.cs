using System.IO;
using Navpaky.App.Updates;
using Velopack;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  public sealed class AllUsersLeavingTests : IDisposable {
    private const string _personal = @"C:\Users\Invented\AppData\Local\Navpaky";
    private const string _saved = @"C:\Users\Invented\Tools\Navpaky";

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
      Leaving(find: () => Copy(_personal)).Run();

      Assert.Equal([$"pass on {_personal}"], _steps);
    }

    // The all-users setup this approver ran may have deleted their entry.
    [Fact]
    public void ASavedCopyFindsTheInstallWhenTheEntryIsLost() {
      Leaving(find: () => null, savedLocation: () => _saved).Run();

      Assert.Equal([$"pass on {_saved}"], _steps);
    }

    [Fact]
    public void ASavedCopyOfAnUnusableFolderFindsNothing() {
      Leaving(find: () => null, savedLocation: () => _personal).Run();

      Assert.Equal(["sign-in off", "shortcut", "ask"], _steps);
    }

    [Fact]
    public void OnItsOwnItCleansUpAndAsks() {
      Leaving(find: () => null).Run();

      Assert.Equal(["sign-in off", "shortcut", "ask"], _steps);
    }

    [Fact]
    public void WhenTheEntryCannotBeReadNothingChanges() {
      Leaving(find: () => throw new IOException("invented")).Run();

      Assert.Empty(_steps);
    }

    [Fact]
    public void WhenTheCopyCannotBeReadNothingChanges() {
      Leaving(
          find: () => null,
          savedLocation: () => throw new NotSupportedException("invented")).Run();

      Assert.Empty(_steps);
    }

    // Asking instead could delete the data the per-user install still uses.
    [Fact]
    public void WhenPassingOnFailsNothingIsAsked() {
      AllUsersLeaving leaving = Leaving(
          find: () => Copy(_personal),
          passOn: root => {
            _steps.Add($"pass on {root}");
            throw new UnauthorizedAccessException("invented");
          });

      leaving.Run();

      Assert.Equal([$"pass on {_personal}"], _steps);
    }

    private static InstalledCopy Copy(string root) {
      return new InstalledCopy(root, SemanticVersion.Parse("0.2.0"));
    }

    private AllUsersLeaving Leaving(
        Func<InstalledCopy?> find,
        Func<string?>? savedLocation = null,
        Action<string>? passOn = null) {
      return new AllUsersLeaving(
          find,
          savedLocation ?? (() => null),
          location => location == _saved ? Copy(_saved) : null,
          passOn ?? (root => _steps.Add($"pass on {root}")),
          new Uninstaller(
              _data,
              () => _steps.Add("sign-in off"),
              () => _steps.Add("shortcut"),
              _ => _steps.Add("ask")));
    }
  }
}
