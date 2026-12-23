using System.Diagnostics;
using Navpaky.Core.Detection;
using Xunit;
using static Navpaky.Core.Tests.Detection.DetectionWorld;

namespace Navpaky.Core.Tests.Detection {
  public sealed class DecisionSpeedTests {
    private const int _runs = 1000;

    [Fact]
    public void ThirtyKeystrokeWordIsDecidedWithinFiveMilliseconds() {
      // 30 keys, three active Languages (spec: Decision speed).
      IReadOnlyList<Keystroke> word =
          Keys(KeyMapFixtures.EnglishUs, "ghbdtnvbhghbdtnvbhghbdtnvbhghb");
      Assert.Equal(30, word.Count);
      Detector.Decide(word, KeyMapFixtures.EnglishUs.Layout, Sensitivity.Balanced);

      var times = new List<TimeSpan>(_runs);
      for (int i = 0; i < _runs; i++) {
        long start = Stopwatch.GetTimestamp();
        Detector.Decide(word, KeyMapFixtures.EnglishUs.Layout, Sensitivity.Balanced);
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
