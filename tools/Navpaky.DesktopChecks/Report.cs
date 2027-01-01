namespace Navpaky.DesktopChecks {
  // One line per checklist item. Details carry counts, kinds and codes only, never typed text.
  internal sealed class Report {
    private readonly List<(string Item, bool Passed)> _results = [];
    private readonly List<string> _skipped = [];

    public bool Failed => _results.Exists(result => !result.Passed);

    // Only the tool's own recovery steps are shown in full; other exceptions show only their
    // type, as their messages could quote system or typed text.
    public static string Describe(Exception e) {
      return e is RecoveryException ? e.Message : e.GetType().Name;
    }

    public void Add(string item, bool passed, string detail) {
      _results.Add((item, passed));
      Console.WriteLine($"{(passed ? "✅" : "❌")} {item}: {detail}");
    }

    // Also in the summary, so that a line nobody ran is not taken for one that passed.
    public void Skip(string item, string reason) {
      _skipped.Add(item);
      Console.WriteLine($"   skipped: {item}: {reason}");
    }

    public void PrintSummary() {
      int passed = _results.Count(result => result.Passed);
      Console.WriteLine();
      Console.WriteLine($"{passed} of {_results.Count} checks passed.");
      foreach ((string item, _) in _results.Where(result => !result.Passed)) {
        Console.WriteLine($"  failed: {item}");
      }

      foreach (string item in _skipped) {
        Console.WriteLine($"  skipped: {item}");
      }
    }
  }
}
