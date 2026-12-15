using System.Diagnostics;
using System.Globalization;
using System.IO;

namespace Navpaky.App.Updates {
  // After the user agreed in the per-user Navpaky: hands over to the all-users one, which removes
  // the per-user install once it runs (design D2 of resolve-duplicate-install). Nothing is
  // elevated. Runs on the UI thread.
  internal sealed class Takeover {
    private readonly Func<Task<InstallPair?>> _find;
    private readonly string _machineRoot;
    private readonly int _processId;
    private readonly Action<ProcessStartInfo> _start;
    private readonly Action _exit;
    private readonly Action<RemovalResult> _show;

    public Takeover(
        Func<Task<InstallPair?>> find,
        string machineRoot,
        int processId,
        Action<ProcessStartInfo> start,
        Action exit,
        Action<RemovalResult> show) {
      _find = find;
      _machineRoot = machineRoot;
      _processId = processId;
      _start = start;
      _exit = exit;
      _show = show;
    }

    // Exits, which saves the data and releases the claim, only once the other one has started.
    public async Task RunAsync() {
      if (await _find() is null) {
        _show(RemovalResult.Changed);
        return;
      }

      try {
        _start(StartInfo());
      } catch (Exception e) {
        // Any failure to start the other one keeps this one running, so the user keeps Navpaky.
        Trace.WriteLine($"Navpaky could not start the all-users one: {e.GetType().Name}");
        _show(RemovalResult.NotStarted);
        return;
      }

      _exit();
    }

    // Its own working directory: this one's could keep the per-user folder in use.
    private ProcessStartInfo StartInfo() {
      string folder = Path.Join(_machineRoot, "current");
      return new ProcessStartInfo(
          Path.Join(folder, "Navpaky.App.exe"),
          [TakeoverArgument.Name, _processId.ToString(CultureInfo.InvariantCulture)]) {
        UseShellExecute = false,
        WorkingDirectory = folder,
      };
    }
  }
}
