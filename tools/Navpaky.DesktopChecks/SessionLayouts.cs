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
      if (layouts.IsWaiting) {
        layouts.Restore();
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
      File.WriteAllText(_recordFile, new LayoutRecord(Handles(), []).ToText());
      var start = new ProcessStartInfo(tool) { UseShellExecute = false, CreateNoWindow = true };
      start.ArgumentList.Add(_guardCommand);
      start.ArgumentList.Add(processId.ToString(CultureInfo.InvariantCulture));
      start.ArgumentList.Add(_recordFile);
      Process.Start(start)?.Dispose();
    }

    public void Load(LayoutId layout) {
      File.AppendAllText(_recordFile, LayoutRecord.LineOf(layout));
      LoadHandle(layout);
    }

    public void Unload(LayoutId layout) {
      Unload(layout, Read().Before);
    }

    // Safe to repeat: a Layout that is no longer loaded is loaded and unloaded once more.
    public void Restore() {
      LayoutRecord record = Read();
      foreach (LayoutId layout in record.Planned) {
        Unload(layout, record.Before);
      }

      if (!Handles().Order().SequenceEqual(record.Before.Order())) {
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
