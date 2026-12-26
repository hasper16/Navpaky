using System.Diagnostics;
using Navpaky.Core.Detection;
using Xunit;
using static Navpaky.Core.Tests.Detection.DetectionWorld;

namespace Navpaky.Core.Tests.Detection {
  public sealed class DecisionSpeedTests {
    private const int _runs = 1000;

    // 30 keys (spec: Decision speed), with the search for a typo.
    [Theory]
    [InlineData("00000409", "00000419", "00000422")]
    [InlineData(
        "00000409", "00000419", "00020422", "00000423", "00030402", "0000043F", "00010437",
        "0002042B", "0002040D")]
    public void ThirtyKeystrokeWordIsDecidedWithinFiveMilliseconds(params string[] klids) {
      DetectionLayout[] layouts = [.. klids.Select(klid => new DetectionLayout(
          KeyMapFixtures.Load(klid), Bundled.ProfileFor(KeyMapFixtures.Id(klid))!))];
      var detector = new WrongLayoutDetector(layouts);
      var typos = new TypoCorrector(layouts);
      IReadOnlyList<Keystroke> word =
          Keys(KeyMapFixtures.EnglishUs, "ghbdtnvbhghbdtnvbhghbdtnvbhghb");
      Assert.Equal(30, word.Count);
      detector.Decide(word, KeyMapFixtures.EnglishUs.Layout, Sensitivity.Balanced);

      var times = new List<TimeSpan>(_runs);
      for (int i = 0; i < _runs; i++) {
        long start = Stopwatch.GetTimestamp();
        detector.Decide(word, KeyMapFixtures.EnglishUs.Layout, Sensitivity.Balanced);
        typos.Correct(
            "ghbdtnvbhghbdtnvbhghbdtnvbhghb",
            KeyMapFixtures.EnglishUs.Layout,
            TypoKinds.SwappedLetters | TypoKinds.NeighbouringKey);
        times.Add(Stopwatch.GetElapsedTime(start));
      }

      // A busy machine interrupts some of the runs, so the slowest ones measure the machine; a
      // slower Decision moves the median. The accuracy tool reports p99.
      times.Sort();
      TimeSpan median = times[_runs / 2];
      Assert.True(
          median < TimeSpan.FromMilliseconds(5), $"The median was {median.TotalMilliseconds} ms");
    }
  }
}
