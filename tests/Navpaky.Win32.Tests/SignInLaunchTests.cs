using Microsoft.Win32;
using Xunit;

namespace Navpaky.Win32.Tests {
  // Runs against a throwaway key under HKCU\Software, never the real Run key.
  public sealed class SignInLaunchTests : IDisposable {
    private const string _exe = @"C:\Users\someone\AppData\Local\Navpaky\Navpaky.exe";

    private readonly string _root = $@"Software\Navpaky.Tests\{Guid.NewGuid():N}";
    private readonly SignInLaunch _launch;

    public SignInLaunchTests() {
      _launch = new SignInLaunch(Registry.CurrentUser, _root, "Navpaky");
    }

    public void Dispose() {
      Registry.CurrentUser.DeleteSubKeyTree(_root, throwOnMissingSubKey: false);
    }

    [Fact]
    public void OffWithoutARunEntry() {
      Assert.False(_launch.IsOn());
    }

    [Fact]
    public void TurningOnWritesTheQuotedPath() {
      _launch.Set(true, _exe);

      Assert.True(_launch.IsOn());
      using RegistryKey run = Registry.CurrentUser.OpenSubKey(_launch.RunKey)!;
      Assert.Equal($"\"{_exe}\"", run.GetValue("Navpaky"));
    }

    [Fact]
    public void TurningOffRemovesTheEntry() {
      _launch.Set(true, _exe);

      _launch.Set(false, _exe);

      Assert.False(_launch.IsOn());
    }

    [Fact]
    public void DisabledInTaskManagerCountsAsOff() {
      _launch.Set(true, _exe);
      WriteApproved([0x03, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0]);

      Assert.False(_launch.IsOn());
    }

    [Fact]
    public void EnabledInTaskManagerCountsAsOn() {
      _launch.Set(true, _exe);
      WriteApproved([0x02, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0]);

      Assert.True(_launch.IsOn());
    }

    [Fact]
    public void TurningOnAgainClearsTheTaskManagerDisable() {
      _launch.Set(true, _exe);
      WriteApproved([0x03, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0]);

      _launch.Set(true, _exe);

      Assert.True(_launch.IsOn());
    }

    [Theory]
    [InlineData(@"C:\Users\someone\Navpaky\Navpaky.exe")]
    [InlineData(@"C:\Users\someone\Navpaky\current\Navpaky.App.exe")]
    [InlineData(@"C:\Program Files\Navpaky\Navpaky.exe")]
    public void PassingOnStartsTheOtherProgramAndStaysOn(string before) {
      _launch.Set(true, before);

      _launch.PassTo(@"C:\Program Files\Navpaky\Navpaky.exe");
      _launch.PassTo(@"C:\Program Files\Navpaky\Navpaky.exe");

      Assert.True(_launch.IsOn());
      Assert.Equal("""
          "C:\Program Files\Navpaky\Navpaky.exe"
          """, RunValue());
    }

    [Fact]
    public void PassingOnNothingCreatesNothing() {
      _launch.PassTo(_exe);

      Assert.Null(Registry.CurrentUser.OpenSubKey(_root));
    }

    [Fact]
    public void PassingOnWithAnotherProgramsEntryCreatesNothing() {
      using RegistryKey run = Registry.CurrentUser.CreateSubKey(_launch.RunKey);
      run.SetValue("Other", "other.exe");

      _launch.PassTo(_exe);

      Assert.Null(RunValue());
      Assert.Equal("other.exe", run.GetValue("Other"));
    }

    // Windows doesn't start a value that isn't a string, so it counts as off and must stay off.
    [Fact]
    public void PassingOnKeepsAValueThatIsNotAString() {
      using RegistryKey run = Registry.CurrentUser.CreateSubKey(_launch.RunKey);
      run.SetValue("Navpaky", 1, RegistryValueKind.DWord);

      _launch.PassTo(_exe);

      Assert.False(_launch.IsOn());
      Assert.Equal(RegistryValueKind.DWord, run.GetValueKind("Navpaky"));
      Assert.Equal(1, run.GetValue("Navpaky"));
    }

    [Theory]
    [InlineData(0x02, true)]
    [InlineData(0x03, false)]
    public void PassingOnKeepsTheTaskManagerStateByteForByte(byte state, bool on) {
      byte[] approved = [state, 0, 0, 0, 0x10, 0x20, 0x30, 0x40, 0x50, 0x60, 0xDC, 0x01];
      _launch.Set(true, @"C:\Users\someone\Navpaky\Navpaky.exe");
      WriteApproved(approved);

      _launch.PassTo(_exe);

      Assert.Equal(on, _launch.IsOn());
      Assert.Equal($"\"{_exe}\"", RunValue());
      using RegistryKey key = Registry.CurrentUser.OpenSubKey(_launch.ApprovedKey)!;
      Assert.Equal(approved, key.GetValue("Navpaky"));
      Assert.Equal(RegistryValueKind.Binary, key.GetValueKind("Navpaky"));
    }

    [Theory]
    [InlineData("\"C:\\Program Files\\Navpaky\\Navpaky.exe\"")]
    [InlineData("C:\\PROGRAM FILES\\Navpaky\\Navpaky.exe")]
    public void PassingFromTheGivenProgramReplacesIt(string value) {
      WriteRun(value);

      _launch.PassFrom(@"C:\Program Files\Navpaky\Navpaky.exe", _exe);

      Assert.Equal($"\"{_exe}\"", RunValue());
    }

    [Theory]
    [InlineData("\"C:\\Program Files\\Navpaky\\Navpaky.exe\" --minimized")]
    [InlineData("\"C:\\Program Files\\Navpaky2\\Navpaky.exe\"")]
    [InlineData("\"C:\\Users\\someone\\Navpaky\\Navpaky.exe\"")]
    public void PassingFromKeepsAnotherProgram(string value) {
      WriteRun(value);

      _launch.PassFrom(@"C:\Program Files\Navpaky\Navpaky.exe", _exe);

      Assert.Equal(value, RunValue());
    }

    [Fact]
    public void PassingFromNothingCreatesNothing() {
      _launch.PassFrom(@"C:\Program Files\Navpaky\Navpaky.exe", _exe);

      Assert.Null(Registry.CurrentUser.OpenSubKey(_root));
    }

    [Fact]
    public void PassingFromKeepsAValueThatIsNotAString() {
      using RegistryKey run = Registry.CurrentUser.CreateSubKey(_launch.RunKey);
      run.SetValue("Navpaky", 1, RegistryValueKind.DWord);

      _launch.PassFrom(@"C:\Program Files\Navpaky\Navpaky.exe", _exe);

      Assert.Equal(RegistryValueKind.DWord, run.GetValueKind("Navpaky"));
    }

    [Fact]
    public void PassingFromKeepsTheTaskManagerState() {
      byte[] approved = [0x03, 0, 0, 0, 0x10, 0x20, 0x30, 0x40, 0x50, 0x60, 0xDC, 0x01];
      WriteRun(@"""C:\Program Files\Navpaky\Navpaky.exe""");
      WriteApproved(approved);

      _launch.PassFrom(@"C:\Program Files\Navpaky\Navpaky.exe", _exe);

      Assert.False(_launch.IsOn());
      using RegistryKey key = Registry.CurrentUser.OpenSubKey(_launch.ApprovedKey)!;
      Assert.Equal(approved, key.GetValue("Navpaky"));
    }

    [Theory]
    [InlineData(@"E:\Portable\Navpaky\Navpaky.exe")]
    [InlineData(@"E:\Portable\Navpaky\current\Navpaky.App.exe")]
    public void IsOnUnderMatchesEntriesInsideTheGivenRoot(string target) {
      _launch.Set(true, target);

      Assert.True(_launch.IsOnUnder(@"E:\Portable\Navpaky"));
      Assert.False(_launch.IsOnUnder(@"E:\Portable\Navpaky2"));
    }

    [Fact]
    public void IsOnUnderRespectsTaskManagerDisableAndOtherRoots() {
      _launch.Set(true, @"E:\Portable\Navpaky\Navpaky.exe");
      WriteApproved([0x03, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0]);
      Assert.False(_launch.IsOnUnder(@"E:\Portable\Navpaky"));

      _launch.Set(true, @"C:\Users\someone\AppData\Local\Programs\Navpaky\Navpaky.exe");
      Assert.False(_launch.IsOnUnder(@"E:\Portable\Navpaky"));
    }

    [Fact]
    public void RemoveIfUnderRemovesOnlyEntriesInsideTheGivenRoot() {
      _launch.Set(true, @"C:\Users\someone\AppData\Local\Programs\Navpaky\Navpaky.exe");

      _launch.RemoveIfUnder(@"E:\Portable\Navpaky");

      Assert.True(_launch.IsOn());

      _launch.Set(true, @"E:\Portable\Navpaky\Navpaky.exe");
      _launch.RemoveIfUnder(@"E:\Portable\Navpaky");

      Assert.False(_launch.IsOn());
    }

    [Fact]
    public void IsOnUnderIgnoresRelativeCommandsAndAcceptsUnquotedArguments() {
      WriteRun("Navpaky.exe");
      Assert.False(_launch.IsOnUnder(Environment.CurrentDirectory));

      WriteRun(@"E:\Portable\Navpaky\Navpaky.exe --minimized");
      Assert.True(_launch.IsOnUnder(@"E:\Portable\Navpaky"));
    }

    private void WriteRun(string value) {
      using RegistryKey run = Registry.CurrentUser.CreateSubKey(_launch.RunKey);
      run.SetValue("Navpaky", value);
    }

    private string? RunValue() {
      using RegistryKey? run = Registry.CurrentUser.OpenSubKey(_launch.RunKey);
      return run?.GetValue("Navpaky") as string;
    }

    private void WriteApproved(byte[] value) {
      using RegistryKey key = Registry.CurrentUser.CreateSubKey(_launch.ApprovedKey);
      key.SetValue("Navpaky", value, RegistryValueKind.Binary);
    }
  }
}
