using Navpaky.Core.Detection;
using Navpaky.Core.Languages;
using Navpaky.Win32;
using Navpaky.Win32.Layouts;

namespace Navpaky.KeyMapCapture {
  /// <summary>
  /// Captures Key Map test fixtures from the Layouts of this Windows machine.
  /// </summary>
  internal static class Program {
    private const int _usageError = 2;
    private const int _incomplete = 1;

    private static int Main(string[] args) {
      if (args.Length < 2) {
        Console.Error.WriteLine("Usage: Navpaky.KeyMapCapture <output folder> <KLID>...");
        return _usageError;
      }

      foreach (string klid in args[1..]) {
        if (!LayoutId.TryParse(klid, out LayoutId layout)) {
          Console.Error.WriteLine($"Not an 8-digit KLID: {klid}");
          return _usageError;
        }

        string path = Path.Join(args[0], $"{klid.ToUpperInvariant()}.json");
        LayoutFileProblem? problem = null;
        KeyMap map = KeyMapReader.Read(layout, reason => problem = reason);
        if (problem is not null) {
          Console.Error.WriteLine($"{path} not written, its dead keys are unknown: {problem}");
          return _incomplete;
        }

        File.WriteAllText(path, KeyMapJson.Write(map));
        Console.WriteLine($"Wrote {path}");
      }

      return 0;
    }
  }
}
