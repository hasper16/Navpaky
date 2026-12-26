using System.Globalization;
using Navpaky.Core.Detection;
using Xunit;

namespace Navpaky.Accuracy.Tests {
  public sealed class TypoReportTests : IDisposable {
    private readonly CultureInfo _culture = CultureInfo.CurrentCulture;

    public TypoReportTests() {
      CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
    }

    public void Dispose() {
      CultureInfo.CurrentCulture = _culture;
    }

    [Fact]
    public void EachMeasureIsOneRowWithItsLimitAndState() {
      TypoMeasure[] measures = [
          new("en", TypoKinds.SwappedLetters, "typos corrected", 200, 90.5, 0.42, true),
          new("uk", TypoKinds.NeighbouringKey, "right Words changed", 1_000, 2, 0.0005, false),
          new("ru", TypoKinds.SwappedLetters, "typos corrected", 100, 50, null, true)];
      using var output = new StringWriter(CultureInfo.InvariantCulture);

      ReportWriter.Write(measures, output);

      string[] rows = output.ToString().Split(
          Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
      string[] expected = [
          "| en | SwappedLetters | typos corrected | 200 | 90.5 | 45.250 % | at least 42.00 % "
              + "| ok |",
          "| uk | NeighbouringKey | right Words changed | 1000 | 2 | 0.200 % | at most 0.05 % "
              + "| BROKEN |",
          "| ru | SwappedLetters | typos corrected | 100 | 50 | 50.000 % | – | ok |"];
      Assert.Equal(expected, rows[2..]);
    }

    [Fact]
    public void ProseIsReadOneParagraphPerLine() {
      string folder = Directory.CreateTempSubdirectory("navpaky-accuracy-").FullName;
      try {
        File.WriteAllLines(Path.Join(folder, "prose.txt"), ["the wrold", "of the wrold"]);

        Assert.Equal(["the wrold", "of the wrold"], Corpus.ReadProse(folder));
      } finally {
        Directory.Delete(folder, recursive: true);
      }
    }
  }
}
