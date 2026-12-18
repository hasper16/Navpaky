using Navpaky.App.Updates;
using Navpaky.Core.Tests;
using Velopack.Locators;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  public sealed class StartupUpdatesTests {
    [Fact]
    public void StoreModeReturnsUnavailableWithoutCreatingManagerOrVelopackLocator() {
      Assert.False(VelopackLocator.IsCurrentSet);
      int created = 0;

      IUpdateService service = StartupUpdates.Create(
          isStore: true,
          isMachineInstall: false,
          isReadOnlyPortable: false,
          () => {
            created++;
            return NavpakyUpdateManager.FromReleases();
          },
          () => { },
          _ => { },
          new ManualClock());

      Assert.IsType<UnavailableUpdates>(service);
      Assert.Equal(0, created);
    }

    [Fact]
    public void ReadOnlyPortableModeReturnsUnavailableWithoutCreatingManagerOrVelopackLocator() {
      Assert.False(VelopackLocator.IsCurrentSet);
      int created = 0;

      IUpdateService service = StartupUpdates.Create(
          isStore: false,
          isMachineInstall: false,
          isReadOnlyPortable: true,
          () => {
            created++;
            return NavpakyUpdateManager.FromReleases();
          },
          () => { },
          _ => { },
          new ManualClock());

      Assert.IsType<UnavailableUpdates>(service);
      Assert.Equal(0, created);
    }

    [Fact]
    public void MachineInstallCreatesAllUsersUpdates() {
      using var feed = new FakeFeed("1.2.0");
      int created = 0;

      IUpdateService service = StartupUpdates.Create(
          isStore: false,
          isMachineInstall: true,
          isReadOnlyPortable: false,
          () => {
            created++;
            return new NavpakyUpdateManager(feed, (_, _) => default, feed.Locator);
          },
          () => { },
          _ => { },
          new ManualClock());

      Assert.IsType<AllUsersUpdates>(service);
      Assert.Equal(1, created);
    }

    [Fact]
    public void PerUserInstallCreatesVelopackUpdates() {
      using var feed = new FakeFeed("1.2.0");
      int created = 0;

      IUpdateService service = StartupUpdates.Create(
          isStore: false,
          isMachineInstall: false,
          isReadOnlyPortable: false,
          () => {
            created++;
            return new NavpakyUpdateManager(feed, (_, _) => default, feed.Locator);
          },
          () => { },
          _ => { },
          new ManualClock());

      Assert.IsType<VelopackUpdates>(service);
      Assert.Equal(1, created);
    }
  }
}
