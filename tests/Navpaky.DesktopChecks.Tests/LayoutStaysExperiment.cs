using System.Diagnostics;
using Navpaky.Core;
using Navpaky.Core.Languages;
using Navpaky.Tests;
using Navpaky.Win32;
using Xunit;

namespace Navpaky.DesktopChecks.Tests {
  // Temporary, CI only: when does Windows' own list lose an unloaded Layout, and does it return?
  public sealed class LayoutStaysExperiment : IClassFixture<SessionLayoutsLock> {
    private static readonly uint[] _klids = [
        0x00010437, 0x00010437, 0x00010437, 0x00010437, 0x00010437, 0x00010437, 0x00010437,
        0x00010437, 0x00010437, 0x00010437, 0x00010437, 0x00010437, 0x0000043F, 0x0002042B,
        0x00010437, 0x0000043F, 0x0002042B, 0x00010437];

    public static bool IsCI => Environment.GetEnvironmentVariable("CI") is not null;

    [Fact(Skip = "Loads Layouts; runs on CI only.", SkipUnless = nameof(IsCI))]
    public void WhenAnUnloadedLayoutGoes() {
      string record = Path.Join(Path.GetTempPath(), $"layouts-{Guid.NewGuid():N}");
      IReadOnlyList<LayoutId> seen = [];
      using var worker = new InputWorker(
          new Settings(AutoCorrectionEnabled: false), _ => { }, TimeProvider.System);
      worker.Observed += inputEvent => {
        if (inputEvent is LayoutsInstalledChanged installed) {
          Volatile.Write(ref seen, installed.Layouts);
        }
      };
      worker.Start();
      var wait = TimeSpan.FromSeconds(6);
      Assert.True(EventLog.WaitFor(() => Volatile.Read(ref seen).Count > 0, wait));
      IReadOnlyList<LayoutId> before = Volatile.Read(ref seen);
      uint[] handles = SessionLayouts.Handles();
      var layouts = new SessionLayouts(record);
      layouts.Begin(
          Path.Join(AppContext.BaseDirectory, "Navpaky.DesktopChecks.exe"), Environment.ProcessId);
      List<string> report = [$"start {Text(handles)}"];
      foreach (LayoutId layout in _klids.Select(klid => new LayoutId(klid))) {
        layouts.Load(layout);
        bool came = EventLog.WaitFor(() => Volatile.Read(ref seen).Contains(layout), wait);
        layouts.Unload(layout);
        var clock = Stopwatch.StartNew();
        uint[] last = [];
        string line = $"{layout.Value:X8} came {came}:";
        bool gone = EventLog.WaitFor(
            () => {
              uint[] now = SessionLayouts.Handles();
              if (!now.SequenceEqual(last)) {
                line += $" {clock.ElapsedMilliseconds} ms {Text(now)}";
                last = now;
              }

              return Volatile.Read(ref seen).SequenceEqual(before);
            },
            wait);
        report.Add($"{line}; worker saw it go {gone} at {clock.ElapsedMilliseconds} ms");
      }

      layouts.Restore();
      Assert.Fail(string.Join(Environment.NewLine, report));
    }

    private static string Text(IEnumerable<uint> handles) {
      return $"[{string.Join(' ', handles.Select(handle => $"{handle:X8}"))}]";
    }
  }
}
