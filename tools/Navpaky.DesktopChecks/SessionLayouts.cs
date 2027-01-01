using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using Navpaky.Core.Languages;
using Windows.Win32;
using Windows.Win32.UI.Input.KeyboardAndMouse;

namespace Navpaky.DesktopChecks {
  // Loads Layouts for this Windows session only: nothing goes into the user's language list or
  // registry, and signing out ends it at the latest. What a run is about to load is on disk first,
  // so a guard process, the next run or restore-layouts can unload it after a killed run.
  [SuppressMessage(
      "Security",
      "S6640:Avoid using unsafe code blocks",
      Justification = "LoadKeyboardLayout's safe handle would unload a Layout the session had.")]
  internal sealed class SessionLayouts {
    private const string _guardCommand = "guard-layouts";

    private static readonly TimeSpan _dropWait = TimeSpan.FromSeconds(10);

    private readonly string _recordFile;

    public SessionLayouts(string recordFile) {
      _recordFile = recordFile;
    }

    public static string DefaultRecordFile { get; } =
        Path.Join(Path.GetTempPath(), "navpaky-desktop-checks-layouts.txt");

    public bool IsWaiting => File.Exists(_recordFile);

    public static bool IsGuardCommand(string[] args) {
      return args.Length == 3 && args[0] == _guardCommand;
    }

    // Runs in the guard process: waits for the run to end, however it ends.
    public static int RunGuard(string[] args) {
      try {
        using Process run = Process.GetProcessById(
            int.Parse(args[1], CultureInfo.InvariantCulture));
        run.WaitForExit();
      } catch (ArgumentException) {
        // It has ended already.
      }

      var layouts = new SessionLayouts(args[2]);
      while (layouts.IsWaiting) {
        // While a next run is going, the note may be that run's own.
        using (Mutex only = Program.SingleRun(out bool first)) {
          if (first) {
            layouts.Restore();
            return 0;
          }
        }

        Thread.Sleep(TimeSpan.FromSeconds(1));
      }

      return 0;
    }

    // Every Layout loaded in the session, by handle.
    public static uint[] Handles() {
      var handles = new HKL[256];
      int count = PInvoke.GetKeyboardLayoutList(handles);
      return [.. handles.Take(count).Select(ValueOf)];
    }

    // Notes what is loaded now and starts the guard for the process that runs the checks.
    public void Begin(string tool, int processId) {
      // Whole or not at all: a note cut short would block every later run.
      string whole = _recordFile + ".new";
      File.WriteAllText(whole, new LayoutRecord(Handles(), []).ToText());
      File.Move(whole, _recordFile, overwrite: true);
      var start = new ProcessStartInfo(tool) { UseShellExecute = false, CreateNoWindow = true };
      start.ArgumentList.Add(_guardCommand);
      start.ArgumentList.Add(processId.ToString(CultureInfo.InvariantCulture));
      start.ArgumentList.Add(_recordFile);
      Process.Start(start)?.Dispose();
    }

    // Returns the handle, also when the Layout was loaded before.
    public uint Load(LayoutId layout) {
      File.AppendAllText(_recordFile, LayoutRecord.LineOf(layout));
      return ValueOf(LoadHandle(layout));
    }

    public void Unload(LayoutId layout) {
      Unload(layout, Read().Before);
    }

    // Safe to repeat: a Layout that is no longer loaded is loaded and unloaded once more.
    public void Restore() {
      LayoutRecord record = Read();
      foreach (LayoutId layout in record.Planned) {
        try {
          Unload(layout, record.Before);
        } catch (Win32Exception) {
          // The others still have to go; the comparison below shows whether this one is left.
        }
      }

      // Windows can take a moment to drop a Layout from its list.
      if (!EventLog.WaitFor(
          () => Handles().Order().SequenceEqual(record.Before.Order()), _dropWait)) {
        throw new RecoveryException(
            "The loaded Layouts differ from those before the run; signing out of Windows unloads "
            + "every Layout that is not in the language list.");
      }

      File.Delete(_recordFile);
    }

    private static uint ValueOf(HKL handle) {
      return (uint)(nint)handle;
    }

    private static unsafe HKL LoadHandle(LayoutId layout) {
      string klid = layout.Value.ToString("X8", CultureInfo.InvariantCulture);
      fixed (char* name = klid) {
        HKL handle = PInvoke.LoadKeyboardLayout(
            name, ACTIVATE_KEYBOARD_LAYOUT_FLAGS.KLF_NOTELLSHELL);
        return handle.IsNull ? throw new Win32Exception(Marshal.GetLastPInvokeError()) : handle;
      }
    }

    private static void Unload(LayoutId layout, IReadOnlyList<uint> before) {
      HKL handle = LoadHandle(layout);
      if (!before.Contains(ValueOf(handle)) && !PInvoke.UnloadKeyboardLayout(handle)) {
        throw new Win32Exception(Marshal.GetLastPInvokeError());
      }
    }

    private LayoutRecord Read() {
      return LayoutRecord.Parse(File.ReadAllText(_recordFile));
    }
  }
}
