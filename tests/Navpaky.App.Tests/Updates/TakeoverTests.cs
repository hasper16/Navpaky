using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using Navpaky.App.Updates;
using Velopack;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  public sealed class TakeoverTests {
    private const string _machineRoot = @"C:\Program Files\Navpaky";

    private static readonly InstallPair _pair = new(
        new InstalledCopy(@"C:\Users\Invented\Navpaky", SemanticVersion.Parse("0.2.0")),
        new InstalledCopy(_machineRoot, SemanticVersion.Parse("0.2.0")));

    private readonly List<ProcessStartInfo> _started = [];
    private readonly List<RemovalResult> _shown = [];
    private int _exits;

    [Fact]
    public void ReadsOnePositiveProcessIdFromTheAllUsersInstall() {
      Assert.Equal(1234, Parse(machine: true, TakeoverArgument.Name, "1234"));
    }

    [Theory]
    [InlineData]
    [InlineData("1234")]
    [InlineData("--remove-personal-copy")]
    [InlineData("--remove-personal-copy", "0")]
    [InlineData("--remove-personal-copy", "-4")]
    [InlineData("--remove-personal-copy", "+4")]
    [InlineData("--remove-personal-copy", " 4")]
    [InlineData("--remove-personal-copy", "four")]
    [InlineData("--remove-personal-copy", "99999999999")]
    [InlineData("--remove-personal-copy", "4", "8")]
    [InlineData("--other", "--remove-personal-copy", "4")]
    [InlineData("--REMOVE-PERSONAL-COPY", "4")]
    public void AnythingElseIsNoTakeover(params string[] args) {
      Assert.Null(Parse(machine: true, args));
    }

    [Fact]
    public void APersonalInstallNeverTakesOver() {
      Assert.Null(Parse(machine: false, TakeoverArgument.Name, "1234"));
    }

    [Fact]
    public void TheWaitForTheOldProcessCanRunOut() {
      Assert.False(OldProcess.WaitForExit(Environment.ProcessId, TimeSpan.Zero));
    }

    // Process ids are multiples of four, so no process has this one.
    [Fact]
    public void AnOldProcessThatIsGoneNeedsNoWait() {
      Assert.True(OldProcess.WaitForExit(int.MaxValue, TimeSpan.Zero));
    }

    [Fact]
    public async Task StartsOnlyTheAllUsersAppInItsOwnFolderThenExits() {
      await Takeover(() => _pair).RunAsync();

      ProcessStartInfo start = Assert.Single(_started);
      Assert.Equal($@"{_machineRoot}\current\Navpaky.App.exe", start.FileName);
      Assert.Equal($@"{_machineRoot}\current", start.WorkingDirectory);
      Assert.Equal([TakeoverArgument.Name, "1234"], start.ArgumentList);
      Assert.False(start.UseShellExecute);
      Assert.Equal(string.Empty, start.Verb);
      Assert.Equal(1, _exits);
      Assert.Empty(_shown);
    }

    // The same check finds nothing elevated (DuplicateInstallsTests).
    [Fact]
    public async Task InstallsThatChangedStartNothingAndNavpakyStays() {
      await Takeover(() => null).RunAsync();

      Assert.Empty(_started);
      Assert.Equal(0, _exits);
      Assert.Equal([RemovalResult.Changed], _shown);
    }

    [Fact]
    public async Task AFailedStartSaysSoAndNavpakyStays() {
      Takeover takeover = Takeover(() => _pair, _ => throw new Win32Exception(1260));

      await takeover.RunAsync();

      Assert.Equal(0, _exits);
      Assert.Equal([RemovalResult.NotStarted], _shown);
    }

    private static int? Parse(bool machine, params string[] args) {
      return TakeoverArgument.ProcessId(args, machine);
    }

    private Takeover Takeover(
        Func<InstallPair?> find, Action<ProcessStartInfo>? start = null) {
      return new Takeover(
          () => Task.FromResult(find()),
          _machineRoot,
          1234,
          start ?? _started.Add,
          () => _exits++,
          _shown.Add);
    }
  }
}
