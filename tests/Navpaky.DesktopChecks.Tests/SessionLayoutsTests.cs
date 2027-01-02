using System.Diagnostics;
using System.Globalization;
using Microsoft.Win32;
using Navpaky.Core;
using Navpaky.Core.Languages;
using Navpaky.Tests;
using Navpaky.Win32;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using Xunit;

namespace Navpaky.DesktopChecks.Tests {
  // These load Layouts into the session, which a developer's PC may not have, so they run on CI
  // only.
  public sealed class SessionLayoutsTests : IClassFixture<SessionLayoutsLock>, IDisposable {
    // Windows drops a Layout at once, but on a busy CI machine the worker was seen to read the
    // list 10 s late.
    private static readonly TimeSpan _wait = TimeSpan.FromSeconds(30);
    private static readonly string _tool =
        Path.Join(AppContext.BaseDirectory, "Navpaky.DesktopChecks.exe");

    private static readonly uint[] _klids = [
        0x00000423, 0x00030402, 0x0000043F, 0x00010437, 0x0002042B, 0x0002040D, 0x00000408,
        0x00000415, 0x00000405, 0x0000041B, 0x00000407, 0x0000040A, 0x0000040C, 0x00000410,
        0x00000816, 0x0000041F, 0x0000040E, 0x00010418, 0x00010427, 0x00020409, 0x00020419,
        0x00000419, 0x00000422];

    private readonly string _record = Path.Join(Path.GetTempPath(), $"layouts-{Guid.NewGuid():N}");

    public static bool IsCI => Environment.GetEnvironmentVariable("CI") is not null;

    // The note goes only with the Layouts it names; if that fails, the guard still has it.
    public void Dispose() {
      var layouts = new SessionLayouts(_record);
      if (layouts.IsWaiting) {
        layouts.Restore();
      }
    }

    [Fact(Skip = "Loads Layouts; runs on CI only.", SkipUnless = nameof(IsCI))]
    public void NavpakySeesALayoutLoadedForTheSessionAndThenItsEnd() {
      uint[] handles = SessionLayouts.Handles();
      string[] registry = UserRegistry();
      IReadOnlyList<LayoutId> seen = [];
      using var worker = new InputWorker(
          new Settings(AutoCorrectionEnabled: false), _ => { }, TimeProvider.System);
      worker.Observed += inputEvent => {
        if (inputEvent is LayoutsInstalledChanged installed) {
          Volatile.Write(ref seen, installed.Layouts);
        }
      };
      worker.Start();
      Assert.True(EventLog.WaitFor(() => Volatile.Read(ref seen).Count > 0, _wait));
      IReadOnlyList<LayoutId> before = Volatile.Read(ref seen);
      var layouts = new SessionLayouts(_record);
      layouts.Begin(_tool, Environment.ProcessId);
      List<string> problems = [];
      foreach (LayoutId layout in _klids.Select(klid => new LayoutId(klid))) {
        layouts.Load(layout);
        if (!EventLog.WaitFor(() => Volatile.Read(ref seen).Contains(layout), _wait)) {
          problems.Add($"{layout.Value:X8} was not seen");
        }

        layouts.Unload(layout);
        if (!SessionLayouts.Handles().SequenceEqual(handles)) {
          problems.Add($"{layout.Value:X8} stays loaded");
        }

        if (!EventLog.WaitFor(() => Volatile.Read(ref seen).SequenceEqual(before), _wait)) {
          problems.Add($"Navpaky still lists {layout.Value:X8}");
        }
      }

      layouts.Restore();

      Assert.Empty(problems);
      Assert.Equal(handles, SessionLayouts.Handles());
      Assert.Equal(registry, UserRegistry());
    }

    [Fact(Skip = "Loads a Layout; runs on CI only.", SkipUnless = nameof(IsCI))]
    public void AWindowOfAnotherProcessTakesTheLayoutAndLosesItAgain() {
      uint[] handles = SessionLayouts.Handles();
      using Process window = StartWindow(out HWND host);
      try {
        var layouts = new SessionLayouts(_record);
        layouts.Begin(_tool, Environment.ProcessId);
        List<string> problems = [];
        foreach (LayoutId layout in _klids.Select(klid => new LayoutId(klid))) {
          uint[] known = SessionLayouts.Handles();
          uint added = layouts.Load(layout);
          Request(host, added);
          if (!EventLog.WaitFor(() => LayoutOf(host) == added, _wait)) {
            problems.Add($"{layout.Value:X8} not taken, handle {added:X8}");
          }

          // Unloaded while the window still types in it, as after a killed run.
          layouts.Unload(layout);
          if (!EventLog.WaitFor(() => SessionLayouts.Handles().SequenceEqual(known), _wait)) {
            problems.Add($"{layout.Value:X8} stays loaded; the window has {LayoutOf(host):X8}");
          }
        }

        Assert.Empty(problems);
        layouts.Restore();
        Assert.Equal(handles, SessionLayouts.Handles());
      } finally {
        window.Kill();
        window.WaitForExit();
      }
    }

    [Fact(Skip = "Loads a Layout; runs on CI only.", SkipUnless = nameof(IsCI))]
    public void TheGuardUnloadsWhatAKilledRunLeft() {
      uint[] handles = SessionLayouts.Handles();
      using Process run = StartWindow(out _);
      var layouts = new SessionLayouts(_record);
      layouts.Begin(_tool, run.Id);
      Assert.Contains(layouts.Load(new LayoutId(0x0000040E)), SessionLayouts.Handles());
      Assert.Contains(layouts.Load(new LayoutId(0x00010427)), SessionLayouts.Handles());

      run.Kill();

      Assert.True(EventLog.WaitFor(() => !layouts.IsWaiting, _wait));
      Assert.Equal(handles, SessionLayouts.Handles());
    }

    private static Process StartWindow(out HWND host) {
      string title = $"Navpaky test {Guid.NewGuid():N}";
      var start = new ProcessStartInfo(_tool) {
        UseShellExecute = false,
        RedirectStandardOutput = true,
      };
      start.ArgumentList.Add("host");
      start.ArgumentList.Add($"{title}|10|10");
      Process process = Process.Start(start)!;
      Assert.NotNull(process.StandardOutput.ReadLine());
      host = Desktop.FindWindow(title, _wait) ?? default;
      Assert.False(host.IsNull);
      return process;
    }

    private static void Request(HWND window, uint handle) {
      PInvoke.PostMessage(
          window, PInvoke.WM_INPUTLANGCHANGEREQUEST, default, (nint)(int)handle);
    }

    private static uint LayoutOf(HWND window) {
      HKL handle = PInvoke.GetKeyboardLayout(PInvoke.GetWindowThreadProcessId(window, out _));
      return (uint)(nint)handle;
    }

    // Where Windows keeps the user's Layouts and languages.
    private static string[] UserRegistry() {
      return [
          .. Values(Registry.CurrentUser, "Keyboard Layout"),
          .. Values(Registry.CurrentUser, @"Control Panel\International\User Profile")];
    }

    private static IEnumerable<string> Values(RegistryKey parent, string name) {
      using RegistryKey? key = parent.OpenSubKey(name);
      if (key is null) {
        return [];
      }

      return [
          .. key.GetValueNames().Select(value => string.Create(
              CultureInfo.InvariantCulture, $"{key.Name}|{value}={TextOf(key.GetValue(value))}")),
          .. key.GetSubKeyNames().SelectMany(child => Values(key, child))];
    }

    private static string TextOf(object? value) {
      return value is string[] lines
          ? string.Join(';', lines)
          : Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
    }
  }
}
