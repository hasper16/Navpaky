namespace Navpaky.Accuracy {
  /// <summary>
  /// Prints an accuracy report as plain text.
  /// </summary>
  internal static class ReportWriter {
    /// <summary>
    /// Writes a report.
    /// </summary>
    /// <param name="report">The report to write.</param>
    /// <param name="output">The writer to write to.</param>
    /// <remarks>
    /// Numbers follow the current culture; the tool sets the invariant culture.
    /// </remarks>
    public static void Write(AccuracyReport report, TextWriter output) {
      output.WriteLine($"### {report.Sensitivity}");
      output.WriteLine();
      output.WriteLine(
          $"False corrections: {report.FalseCorrections} of {report.Negatives} correctly typed "
          + $"Words ({report.FalseCorrectionRate:P2})");
      output.WriteLine(
          $"Corrections: {report.Corrected} of {report.Positives} wrong-layout Words "
          + $"({report.CorrectionRate:P2})");
      output.WriteLine(
          $"Decision latency: p50 {report.LatencyP50.TotalMilliseconds:F3} ms, "
          + $"p99 {report.LatencyP99.TotalMilliseconds:F3} ms");
      output.WriteLine();
      output.WriteLine("| Stream | Words | Corrected | Share | No key |");
      output.WriteLine("|---|---:|---:|---:|---:|");
      foreach (StreamResult stream in report.Streams) {
        output.WriteLine(
            $"| {stream.Name} | {stream.Words} | {stream.Hits} | {stream.Share:P2} | "
            + $"{stream.Untypable} |");
      }

      output.WriteLine();
      int typos = report.Streams.Sum(stream => stream.TypoCorrections);
      if (typos > 0) {
        int inWrongLayout = report.Streams.Where(stream => stream.IsPositive)
            .Sum(stream => stream.TypoCorrections);
        output.WriteLine(
            $"Typo Corrections: {typos}, of them {inWrongLayout} in wrong-layout Words");
        output.WriteLine();
      }

      output.WriteLine("Most frequent problems:");
      output.WriteLine();
      output.WriteLine("```text");
      foreach (string line in report.Worst) {
        output.WriteLine(line);
      }

      output.WriteLine("```");
      output.WriteLine();
    }

    /// <summary>
    /// Writes the measures of Typo Corrections as a Markdown table.
    /// </summary>
    /// <param name="measures">The measures.</param>
    /// <param name="output">The writer to write to.</param>
    public static void Write(IEnumerable<TypoMeasure> measures, TextWriter output) {
      output.WriteLine("| Language | Kind | Measure | Words | Hits | Share | Limit | |");
      output.WriteLine("|---|---|---|---:|---:|---:|---:|---|");
      foreach (TypoMeasure measure in measures) {
        string state = measure.IsMet ? "ok" : "BROKEN";
        output.WriteLine(
            $"| {measure.Language} | {measure.Kind} | {measure.Name} | {measure.Words} | "
            + $"{measure.Hits:0.#} | {measure.Share:P3} | {LimitOf(measure)} | {state} |");
      }

      output.WriteLine();
    }

    private static string LimitOf(TypoMeasure measure) {
      string side = measure.IsFloor ? "at least" : "at most";
      return measure.Limit is { } limit ? $"{side} {limit:P2}" : "–";
    }
  }
}
