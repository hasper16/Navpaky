using System.IO;
using Navpaky.App.Updates;
using Navpaky.Win32;
using Navpaky.Win32.Tests;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  // Every mark goes to a counter; the installs are temporary folders.
  public sealed class SignInChoiceTests : IDisposable {
    private readonly string _root = Directory.CreateTempSubdirectory("navpaky-tests").FullName;
    private int _marks;

    public void Dispose() {
      Directory.Delete(_root, recursive: true);
    }

    // The temporary folder stands for any folder, outside the profile too.
    [Fact]
    public void AnInstallRecordsOff() {
      InstallLayout.Create(_root);

      Choice(_root).Record(on: false);

      Assert.Equal(1, _marks);
    }

    [Fact]
    public void OnRecordsNothingAndKeepsAnEarlierMark() {
      InstallLayout.Create(_root);
      SignInChoice choice = Choice(_root);

      choice.Record(on: false);
      choice.Record(on: true);

      Assert.Equal(1, _marks);
    }

    [Fact]
    public void APortableCopyRecordsNothing() {
      InstallLayout.Create(_root);
      File.WriteAllText(Path.Join(_root, ".portable"), string.Empty);

      Choice(_root).Record(on: false);

      Assert.Equal(0, _marks);
    }

    [Fact]
    public void ADevelopmentRunRecordsNothing() {
      Choice(_root).Record(on: false);

      Assert.Equal(0, _marks);
    }

    // Its own install hook marks every choice; Active Setup handles the other users.
    [Fact]
    public void TheAllUsersInstallRecordsNothingHere() {
      InstallLayout.Create(_root);

      new SignInChoice(_root, _root.ToUpperInvariant(), () => _marks++).Record(on: false);

      Assert.Equal(0, _marks);
    }

    [Fact]
    public void AWhileRunningErrorIsNotPassedOn() {
      InstallLayout.Create(_root);
      var choice = new SignInChoice(
          _root,
          MachineInstall.MachineRoot,
          () => throw new UnauthorizedAccessException("invented"));

      choice.TryRecord(on: false);

      Assert.Throws<UnauthorizedAccessException>(() => choice.Record(on: false));
    }

    private SignInChoice Choice(string root) {
      return new SignInChoice(root, MachineInstall.MachineRoot, () => _marks++);
    }
  }
}
