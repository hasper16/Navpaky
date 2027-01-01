namespace Navpaky.DesktopChecks {
  // One line per checklist item. Details carry counts, kinds and codes only, never typed text.
  internal sealed class Report {
    private readonly List<(string Item, bool Passed)> _results = [];
    private readonly List<string> _skipped = [];
    private readonly List<(string Item, int Tries)> _late = [];

    public bool Failed => _results.Exists(result => !result.Passed);

    // Only the tool's own recovery steps are shown in full; other exceptions show only their
    // type, as their messages could quote system or typed text.
    public static string Describe(Exception e) {
      return e is RecoveryException ? e.Message : e.GetType().Name;
    }

    public void Add(string item, bool passed, string detail, int lateTries = 0) {
      _results.Add((item, passed));
      if (lateTries > 0) {
        _late.Add((item, lateTries));
      }

      Console.WriteLine($"{(passed ? "✅" : "❌")} {item}: {detail}");
    }

    // Also in the summary, so that a line nobody ran is not taken for one that passed.
    public void Skip(string item, string reason) {
      _skipped.Add(item);
      Console.WriteLine($"   skipped: {item}: {reason}");
    }

    public IReadOnlyList<string> Summary() {
      int passed = _results.Count(result => result.Passed);
      return [
          $"{passed} of {_results.Count} checks passed.",
          .. _results.Where(result => !result.Passed).Select(result => $"  failed: {result.Item}"),
          .. _late.Select(line => $"  late tries {line.Tries}: {line.Item}"),
          .. _skipped.Select(item => $"  skipped: {item}"),
      ];
    }

    public void PrintSummary() {
      Console.WriteLine();
      foreach (string line in Summary()) {
        Console.WriteLine(line);
      }
    }
  }
}
