using System.IO;
using Navpaky.App.Updates;
using Navpaky.Win32.Updates;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  // Task 6.1 of add-machine-wide-install: the wizard updates an all-users install.
  public sealed class AllUsersUpdatesTests : IDisposable {
    private readonly FakeFeed _feed = new("1.2.0");

    public void Dispose() {
      _feed.Dispose();
    }

    [Fact]
    public async Task ANewerReleaseIsReportedButNotDownloaded() {
      _feed.Publish("1.3.0");

      Assert.Equal(UpdateStatus.NewVersion, await Updates().CheckAndDownloadAsync());

      Assert.Equal(0, _feed.Downloads);
      Assert.Empty(Directory.GetFiles(_feed.PackagesDir, "*.nupkg*"));
    }

    [Theory]
    [InlineData("1.2.0")]
    [InlineData("1.1.0")]
    public async Task TheSameOrALowerReleaseIsNotOffered(string version) {
      _feed.Publish(version);

      Assert.Equal(UpdateStatus.UpToDate, await Updates().CheckAndDownloadAsync());
    }

    [Fact]
    public async Task AFailedCheckIsReported() {
      _feed.Unreadable = true;

      Assert.Equal(UpdateStatus.Failed, await Updates().CheckAndDownloadAsync());
    }

    private AllUsersUpdates Updates() {
      return new AllUsersUpdates(new NavpakyUpdateManager(
          _feed,
          (_, _) => throw new InvalidOperationException("No package may be checked."),
          _feed.Locator));
    }
  }
}
