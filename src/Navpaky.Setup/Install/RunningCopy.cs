using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using Navpaky.Win32.Focus;

namespace Navpaky.Setup.Install {
  // Design D1 and D2 of fix-failed-install-restart. Tests replace the process list and the start.
  internal sealed record RunningCopy : IRunningCopy {
    // A program an elevated wizard starts inherits its token.
    public bool Elevated { get; init; } = Environment.IsPrivilegedProcess;

    public int Session { get; init; } = Process.GetCurrentProcess().SessionId;

    public Func<IReadOnlyList<(int Session, string Path)>> Processes { get; init; } = List;

    public Action<string> StartApp { get; init; } = StartUnderThisToken;

    public bool Runs(string root) {
      string prefix = Path.TrimEndingDirectorySeparator(root) + Path.DirectorySeparatorChar;
      return Processes().Any(process => process.Session == Session
          && process.Path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
    }

    public bool Start(string root) {
      string app = Path.Join(root, "current", "Navpaky.App.exe");
      if (Elevated || !File.Exists(app)) {
        return false;
      }

      try {
        StartApp(app);
        return true;
      } catch (Win32Exception e) {
        Trace.WriteLine($"Navpaky not started again: {e.NativeErrorCode}");
        return false;
      }
    }

    // A process whose path can't be read doesn't count; ImagePath also reads one that has loaded
    // nothing yet.
    private static List<(int Session, string Path)> List() {
      var found = new List<(int Session, string Path)>();
      foreach (Process process in Process.GetProcessesByName("Navpaky.App")) {
        using (process) {
          try {
            found.Add((process.SessionId, ProcessFacts.ImagePath((uint)process.Id)));
          } catch (InvalidOperationException) {
            // It exited while listed.
          }
        }
      }

      return found;
    }

    private static void StartUnderThisToken(string app) {
      Process.Start(new ProcessStartInfo(app) { UseShellExecute = false })?.Dispose();
    }
  }
}
