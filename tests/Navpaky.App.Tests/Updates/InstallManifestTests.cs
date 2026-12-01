using System.IO;
using Navpaky.App.Updates;
using Navpaky.Win32.Tests;
using Velopack;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  public sealed class InstallManifestTests : IDisposable {
    private readonly string _root = Directory.CreateTempSubdirectory("navpaky-tests").FullName;

    public void Dispose() {
      Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void GivesTheVersionOfNavpakysPackage() {
      InstallLayout.Create(_root, version: "0.2.0-beta.1");

      Assert.Equal(SemanticVersion.Parse("0.2.0-beta.1"), InstallManifest.VersionOf(_root));
    }

    [Theory]
    [InlineData("other-app", "0.2.0")]
    [InlineData("", "0.2.0")]
    [InlineData("navpaky-app", "")]
    [InlineData("navpaky-app", "newest")]
    public void AnotherPackageOrAnUnreadableVersionGivesNone(string id, string version) {
      InstallLayout.Create(_root, id, version);

      Assert.Null(InstallManifest.VersionOf(_root));
    }

    [Fact]
    public void AMissingManifestGivesNone() {
      Assert.Null(InstallManifest.VersionOf(_root));
    }
  }
}
