using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using Navpaky.Win32.Focus;

namespace Navpaky.Win32 {
  // Navpaky processes started from the install root, in every session, except this one. Reading
  // another user's process path needs administrator rights, so unelevated code finds only its own
  // user's. Only elevated code stops any.
  internal sealed class OtherSessions : IOtherSessions {
    private readonly string _root;

    public OtherSessions(string root) {
      _root = Path.TrimEndingDirectorySeparator(root) + Path.DirectorySeparatorChar;
    }

    public bool WaitForExit(TimeSpan timeout) {
      var deadline = Stopwatch.StartNew();
      foreach (Process process in Find()) {
        using (process) {
          TimeSpan left = timeout - deadline.Elapsed;
          if (left <= TimeSpan.Zero || !process.WaitForExit(left)) {
            return false;
          }
        }
      }

      return true;
    }

    public void Stop() {
      foreach (Process process in Find()) {
        using (process) {
          try {
            process.Kill();
          } catch (Exception e) when (e is Win32Exception or InvalidOperationException) {
            Trace.WriteLine($"Navpaky not stopped: {e.GetType().Name}");
          }
        }
      }
    }

    // A process whose path can't be read is left alone: it may not be ours. The path is not read
    // from Process.MainModule, which fails for a process that has loaded nothing yet. Listing the
    // processes comes first: it makes .NET turn on the debug privilege, which reading another
    // user's process needs.
    private List<Process> Find() {
      int self = Environment.ProcessId;
      var found = new List<Process>();
      foreach (Process process in Process.GetProcessesByName("Navpaky.App")) {
        if (process.Id != self && ProcessFacts.ImagePath((uint)process.Id)
            .StartsWith(_root, StringComparison.OrdinalIgnoreCase)) {
          found.Add(process);
        } else {
          process.Dispose();
        }
      }

      return found;
    }
  }
}
