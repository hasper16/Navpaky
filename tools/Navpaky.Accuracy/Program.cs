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

    private static int Main(string[] args) {
      CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
      if (args.Length < 2) {
        Console.Error.WriteLine(
            "Usage: Navpaky.Accuracy <corpus folder> <key map folder> [--sample <n>] [--check] "
            + "[--set <name>] [--typos]");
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
            MaxDegreeOfParallelism = Math.Max(4, Environment.ProcessorCount / 2),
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
      if (args.Contains("--typos")) {
        withinLimits &= MeasureTypos(inputs, Corpus.ReadProse(args[0]), Console.Out);
      }

      Console.WriteLine(withinLimits
          ? "Balanced is within the spec limits."
          : "Balanced breaks the spec limits.");
      return args.Contains("--check") && !withinLimits ? _limitsBroken : 0;
    }

    // Each kind alone in each of its Languages, then every kind together with the wrong-layout
    // Decision; true when all is within the limits of spec typo-correction.
    private static bool MeasureTypos(
        Inputs inputs, IReadOnlyList<string> prose, TextWriter output) {
      TypoMeasure[] measures = [.. LayoutSet.Codes
          .Where(code => TypoCorrector.KindsOf(LayoutSet.DefaultOf(code).Language)
              != TypoKinds.None)
          .AsParallel().AsOrdered()
          .SelectMany(code => new TypoHarness(
              code,
              AccuracyHarness.ReadKeyMap(inputs.KeyMapFolder, LayoutSet.DefaultOf(code).Klid),
              inputs.Profiles,
              inputs.Natural).Run(prose))];
      output.WriteLine("## Typos");
      output.WriteLine();
      ReportWriter.Write(measures, output);

      const TypoKinds all = TypoKinds.SwappedLetters | TypoKinds.NeighbouringKey
          | TypoKinds.UkrainianEAndY;
      AccuracyReport together = AccuracyHarness
          .Create(LayoutSet.Baseline, inputs.Profiles, inputs.KeyMapFolder, all)
          .Run(inputs.Natural, inputs.Technical, Sensitivity.Balanced);
      output.WriteLine($"## {LayoutSet.Baseline.Name} with every kind of typo on");
      output.WriteLine();
      ReportWriter.Write(together, output);
      return measures.All(measure => measure.IsMet) && LayoutSet.Baseline.IsMetBy(together);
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
        within = within && (sensitivity != Sensitivity.Balanced || set.IsMetBy(report));
      }

      output.WriteLine($"{set.Name}: {(within ? "within the limits" : "LIMITS BROKEN")}");
      output.WriteLine();
      return within;
    }

    private sealed record Inputs(
        IReadOnlyList<Passage> Natural,
        IReadOnlyList<Passage> Technical,
        LanguageSet Profiles,
        string KeyMapFolder);
  }
}
