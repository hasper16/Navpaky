using Navpaky.App.Updates;
using Navpaky.Win32.Store;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  public sealed class StartupModeTests {
    [Fact]
    public void PackagedProcessIsTheStoreCopy() {
      var mode = StartupMode.From(new PackageIdentity.Packaged("Invented.Navpaky_abcdefghijklm"));

      Assert.Equal("Invented.Navpaky_abcdefghijklm", mode.StoreFamily);
      Assert.True(mode.IsStore);
      Assert.Null(mode.DetectionError);
    }

    [Fact]
    public void UnpackagedProcessIsAGitHubCopy() {
      var mode = StartupMode.From(new PackageIdentity.NotPackaged());

      Assert.False(mode.IsStore);
      Assert.Null(mode.DetectionError);
    }

    [Fact]
    public void FailedDetectionRunsAsAGitHubCopyAndKeepsTheCode() {
      var mode = StartupMode.From(new PackageIdentity.Failed(5));

      Assert.False(mode.IsStore);
      Assert.Equal(5, mode.DetectionError);
    }
  }
}
