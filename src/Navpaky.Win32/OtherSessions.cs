using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using Navpaky.Win32.Focus;

namespace Navpaky.Win32 {
  // Navpaky processes started from the install root, in every session, except this one. Reading
  // another user's process path needs administrator rights, so unelevated code finds only its own
  // user's. Only elevated code stops any.
  internal sealed class OtherSessions : IOtherSessions {
    private static readonly TimeSpan _pause = TimeSpan.FromMilliseconds(100);

    private readonly string _root;
    private readonly Func<List<Process>> _find;

    public OtherSessions(string root) {
      _root = Path.TrimEndingDirectorySeparator(root) + Path.DirectorySeparatorChar;
      _find = Find;
    }

    internal OtherSessions(string root, Func<List<Process>> find)
        : this(root) {
      _find = find;
    }

    // Lists them again after each round, so a copy started during the wait is found too. One
    // started after the last listing isn't.
    public bool WaitForExit(TimeSpan timeout) {
      var deadline = Stopwatch.StartNew();
      while (true) {
        List<Process> found = _find();
        if (found.Count == 0) {
          return true;
        }

        try {
          foreach (Process process in found) {
            TimeSpan left = timeout - deadline.Elapsed;
            if (left <= TimeSpan.Zero || !process.WaitForExit(left)) {
              return false;
            }
          }
        } finally {
          found.ForEach(process => process.Dispose());
        }

        // An exited process can stay listed for a moment; don't list again at once.
        TimeSpan rest = timeout - deadline.Elapsed;
        if (rest <= TimeSpan.Zero) {
          return false;
        }

        Thread.Sleep(rest < _pause ? rest : _pause);
      }
    }

    public void Stop() {
      foreach (Process process in _find()) {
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
