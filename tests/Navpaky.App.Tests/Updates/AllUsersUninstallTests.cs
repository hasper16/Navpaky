using System.Diagnostics;
using System.IO;
using Navpaky.App.Updates;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  public sealed class AllUsersUninstallTests {
    private const string _root = @"C:\Program Files\Navpaky";
    private static readonly string _self = Path.Join(_root, "current", "Navpaky.App.exe");
    private readonly List<string> _steps = [];

    public static TheoryData<Exception> CloseFailures => [
        new UnauthorizedAccessException(),
        new System.ComponentModel.Win32Exception(5),
        new InvalidOperationException(),
        new NotSupportedException(),
    ];

    // A per-user copy must never ask for elevation to run an Update.exe its user can replace.
    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void OnlyAnAllUsersInstallTakesTheArgument(bool machine, bool expected) {
      Assert.Equal(expected, AllUsersUninstall.Applies([AllUsersUninstall.Argument], machine));
    }

    [Fact]
    public void OtherArgumentsAreNotTheUninstall() {
      Assert.False(AllUsersUninstall.Applies([AllUsersUninstall.Argument, "x"], machine: true));
      Assert.False(AllUsersUninstall.Applies([], machine: true));
    }

    // Velopack's uninstall kills every Navpaky before it runs our hook, so closing them there
    // is too late: what they had not saved is lost.
    [Fact]
    public void ElevatedClosesEveryNavpakyBeforeVelopackStarts() {
      Assert.Equal(0, Run(elevated: true, () => true));

      Assert.Equal(["close", "Update.exe"], _steps);
    }

    // Nothing may close before the administrator approves.
    [Fact]
    public void UnelevatedClosesNothing() {
      Assert.Equal(0, Run(elevated: false, () => false));

      Assert.Equal(["runas"], _steps);
    }

    // Velopack would remove what it can around the running Navpaky and drop the entry.
    [Fact]
    public void ANavpakyStillRunningStopsTheUninstall() {
      Assert.Equal(1, Run(elevated: true, () => false));

      Assert.Equal(["close", Strings.UninstallStillRunning], _steps);
    }

    // After an error nobody knows whether a Navpaky is running, so the message doesn't say so.
    [Theory]
    [MemberData(nameof(CloseFailures))]
    public void AFailedCloseStopsTheUninstall(Exception failure) {
      Assert.Equal(1, Run(elevated: true, () => throw failure));

      Assert.Equal(["close", Strings.UninstallNotStarted], _steps);
    }

    [Fact]
    public void UnelevatedAsksToStartItselfElevated() {
      ProcessStartInfo next = AllUsersUninstall.Next(elevated: false, _self, _root);

      Assert.Equal(_self, next.FileName);
      Assert.Equal("runas", next.Verb);
      Assert.True(next.UseShellExecute);
      Assert.Equal([AllUsersUninstall.Argument], next.ArgumentList);
    }

    [Fact]
    public void ElevatedStartsVelopacksUninstall() {
      ProcessStartInfo next = AllUsersUninstall.Next(elevated: true, _self, _root);

      Assert.Equal(Path.Join(_root, "Update.exe"), next.FileName);
      Assert.Equal(["--uninstall"], next.ArgumentList);
      Assert.False(next.UseShellExecute);
      Assert.Equal(string.Empty, next.Verb);
    }

    private int Run(bool elevated, Func<bool> close) {
      return AllUsersUninstall.Run(
          elevated,
          _self,
          _root,
          () => {
            _steps.Add("close");
            return close();
          },
          next => _steps.Add(elevated ? Path.GetFileName(next.FileName) : next.Verb),
          _steps.Add);
    }
  }
}
