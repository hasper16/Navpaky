using System.ComponentModel;
using System.Diagnostics;

namespace Navpaky.App.Updates {
  // The Navpaky that a new one replaces: the old one must release the single-instance claim and
  // its hooks first.
  internal static class OldProcess {
    // Returns whether the process is known to have exited.
    public static bool WaitForExit(int processId, TimeSpan timeout) {
      try {
        using var old = Process.GetProcessById(processId);
        return old.WaitForExit(timeout);
      } catch (ArgumentException) {
        // It already exited.
        return true;
      } catch (Exception e) when (e is Win32Exception or InvalidOperationException) {
        Trace.WriteLine($"Navpaky could not wait for another process: {e.GetType().Name}");
        return false;
      }
    }
  }
}
