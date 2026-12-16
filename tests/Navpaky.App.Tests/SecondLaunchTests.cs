using Navpaky.App.Updates;
using Xunit;

namespace Navpaky.App.Tests {
  // Spec app-lifecycle, second launch with arguments (add-final-acceptance): the running Navpaky
  // never receives them, so the user is told instead of nothing happening.
  public sealed class SecondLaunchTests {
    [Fact]
    public void PlainSecondLaunchSaysNothing() {
      Assert.Null(SecondLaunch.Message([], takesOver: false));
    }

    [Fact]
    public void SecondLaunchWithArgumentsSaysNavpakyIsRunning() {
      Assert.Equal(
          Strings.AlreadyRunning,
          SecondLaunch.Message(["--update-feed", "Feed"], takesOver: false));
    }

    // A replacement Navpaky started after a freeze waits for the frozen one and must never stop
    // the user with a message.
    [Fact]
    public void RestartAfterAFreezeSaysNothing() {
      Assert.Null(
          SecondLaunch.Message(["--restarted-after-freeze", "1234"], takesOver: false));
    }

    // Not AlreadyRunning: quitting Navpaky and trying again is not what helps then.
    [Fact]
    public void ATakeoverThatCannotStartSaysThatNothingWasRemoved() {
      Assert.Equal(
          Strings.DuplicateNotSwitched,
          SecondLaunch.Message([TakeoverArgument.Name, "1234"], takesOver: true));
    }

    [Fact]
    public void TheOtherChannelsCopySaysTwoAreInstalled() {
      Assert.Equal(
          Strings.TwoInstalledCopies,
          SecondLaunch.Message([], takesOver: false, otherChannel: true));
    }

    [Fact]
    public void WithArgumentsTheOtherChannelStillComesFirst() {
      Assert.Equal(
          Strings.TwoInstalledCopies,
          SecondLaunch.Message(["--update-feed", "Feed"], takesOver: false, otherChannel: true));
    }

    [Fact]
    public void ARestartAfterAFreezeOrImportStaysSilentBesideTheOtherChannel() {
      Assert.Null(SecondLaunch.Message(
          ["--restarted-after-freeze", "1234"], takesOver: false, otherChannel: true));
    }
  }
}
