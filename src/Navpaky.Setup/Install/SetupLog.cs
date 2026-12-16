using System.Diagnostics;
using System.IO;

namespace Navpaky.Setup.Install {
  // The attempt's log is Velopack's: the wizard adds its own lines after Velopack's setup ends,
  // such as a failed Store copy lookup (spec install-wizard "Store copy check limits").
  internal static class SetupLog {
    public static void Note(string path, string line) {
      try {
        File.AppendAllText(path, $"[Navpaky Setup] {line}{Environment.NewLine}");
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
        Trace.WriteLine($"Setup log not written: {e.GetType().Name}");
      }
    }

    public static string StoreLookupFailed(int code) {
      return $"Store copy lookup failed: {code}";
    }
  }
}
