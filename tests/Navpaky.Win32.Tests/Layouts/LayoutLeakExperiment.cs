using Navpaky.Core.Languages;
using Navpaky.Win32.Layouts;
using Xunit;

namespace Navpaky.Win32.Tests.Layouts {
  // Temporary, CI only: do two reads at the same time leave a Layout loaded, or unload one?
  public sealed class LayoutLeakExperiment {
    public static bool IsCI => Environment.GetEnvironmentVariable("CI") is not null;

    [Fact(Skip = "Loads Layouts; runs on CI only.", SkipUnless = nameof(IsCI))]
    public void TwoReadsAtTheSameTime() {
      uint[] before = [.. SystemLayouts.ReadHandles()];
      int leaks = 0;
      for (int round = 0; round < 50; round++) {
        Parallel.Invoke(
            () => KeyMapReader.Read(new LayoutId(0x00000419)),
            () => KeyMapReader.Read(new LayoutId(0x0000040E)));
        leaks += SystemLayouts.ReadHandles().Except(before).Any() ? 1 : 0;
      }

      string left = string.Join(
          ' ', SystemLayouts.ReadHandles().Except(before).Select(handle => $"{handle:X8}"));
      Assert.Fail($"rounds with a Layout left {leaks} of 50, left at the end [{left}]");
    }
  }
}
