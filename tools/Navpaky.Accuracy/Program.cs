using System.Globalization;
using Navpaky.Core.Detection;
using Navpaky.Core.Languages;

namespace Navpaky.Accuracy {
  /// <summary>
  /// Measures false and missed corrections on the held-out corpus (design D7 of
  /// add-language-scorer).
  /// </summary>
  internal static class Program {
    private const int _usageError = 2;
    private const int _limitsBroken = 1;

    // Spec: at most 0.5% false corrections and at least 95% corrections under Balanced.
    private const double _maxFalseCorrectionRate = 0.005;
    private const double _minCorrectionRate = 0.95;

    private static int Main(string[] args) {
      CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
      if (args.Length < 2) {
        Console.Error.WriteLine(
            "Usage: Navpaky.Accuracy <corpus folder> <key map folder> [--sample <n>] [--check] "
            + "[--set <name>]");
        return _usageError;
      }

      int sample = int.MaxValue;
      int sampleAt = Array.IndexOf(args, "--sample");
      if (sampleAt >= 0
          && (sampleAt + 1 >= args.Length
              || !int.TryParse(args[sampleAt + 1], CultureInfo.InvariantCulture, out sample))) {
        Console.Error.WriteLine("--sample needs a number of sentences per Language.");
        return _usageError;
      }

      var inputs = new Inputs(
          Corpus.ReadNatural(args[0], sample),
          Corpus.ReadTechnical(args[0]),
          LanguageSet.Bundled(language =>
              throw new InvalidDataException($"The profile of {language} is broken.")),
          args[1]);
      int setAt = Array.IndexOf(args, "--set");
      string? only = setAt >= 0 ? args.ElementAtOrDefault(setAt + 1) : null;
      LayoutSet[] sets = [.. LayoutSet.Others.Prepend(LayoutSet.Baseline)
          .Where(set => only is null || set.Name == only)];
      if (sets.Length == 0) {
        Console.Error.WriteLine("--set needs the name of a set.");
        return _usageError;
      }

      // The first set runs alone, so its latency is not that of a busy machine.
      bool withinLimits = Measure(sets[0], inputs, Enum.GetValues<Sensitivity>(), Console.Out);
      var texts = new string[sets.Length];
      var results = new bool[sets.Length];
      Parallel.For(
          1,
          sets.Length,
          new ParallelOptions {
            MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2),
          },
          i => {
            using var text = new StringWriter(CultureInfo.InvariantCulture);
            results[i] = Measure(sets[i], inputs, [Sensitivity.Balanced], text);
            texts[i] = text.ToString();
          });
      foreach (string text in texts[1..]) {
        Console.Write(text);
      }

      withinLimits = withinLimits && results[1..].All(result => result);
      Console.WriteLine(withinLimits
          ? "Balanced is within the spec limits."
          : "Balanced breaks the spec limits.");
      return args.Contains("--check") && !withinLimits ? _limitsBroken : 0;
    }

    // Runs one set and prints its reports; true when Balanced is within the limits of the set.
    private static bool Measure(
        LayoutSet set, Inputs inputs, IEnumerable<Sensitivity> sensitivities, TextWriter output) {
      CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
      var harness = AccuracyHarness.Create(set, inputs.Profiles, inputs.KeyMapFolder);
      output.WriteLine($"## {set.Name}");
      output.WriteLine();
      bool within = true;
      foreach (Sensitivity sensitivity in sensitivities) {
        AccuracyReport report = harness.Run(inputs.Natural, inputs.Technical, sensitivity);
        ReportWriter.Write(report, output);
        within = within && (sensitivity != Sensitivity.Balanced || IsWithinLimits(set, report));
      }

      output.WriteLine($"{set.Name}: {(within ? "within the limits" : "LIMITS BROKEN")}");
      output.WriteLine();
      return within;
    }

    private static bool IsWithinLimits(LayoutSet set, AccuracyReport report) {
      double worst = set.LimitsCorrections
          ? report.FalseCorrectionRate
          : report.WorstFalseCorrectionRate;
      return worst <= _maxFalseCorrectionRate
          && (!set.LimitsCorrections || report.CorrectionRate >= _minCorrectionRate);
    }

    private sealed record Inputs(
        IReadOnlyList<Passage> Natural,
        IReadOnlyList<Passage> Technical,
        LanguageSet Profiles,
        string KeyMapFolder);
  }
}
