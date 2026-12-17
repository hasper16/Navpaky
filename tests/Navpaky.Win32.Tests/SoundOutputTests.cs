using System.Diagnostics;
using Xunit;

namespace Navpaky.Win32.Tests {
  // Re-check of fix 2.7 (add-final-acceptance), on the real audio device: one stream stays
  // open in real time while silence is wanted, and a sound goes into it without a new open.
  // Skipped where Windows has no output device, as on build servers.
  public sealed class SoundOutputTests {
    private const int _sampleRate = 44100;
    private const double _bufferMilliseconds = 40;
    private static readonly TimeSpan _openWait = TimeSpan.FromSeconds(3);

    [Fact]
    public async Task SoundPlaysInsideTheOneOpenStream() {
      CancellationToken token = TestContext.Current.CancellationToken;
      using var output = new SoundOutput(_sampleRate);
      output.Open();

      // On a busy machine the device takes a while to open; the time counts from then.
      var opening = Stopwatch.StartNew();
      while (output.Opens == 0 && opening.Elapsed < _openWait) {
        await Task.Delay(10, token);
      }

      Assert.SkipWhen(output.Opens == 0, "No audio output device.");

      // The clock starts first, so no buffer is counted outside the time it is measured against.
      var open = Stopwatch.StartNew();
      long before = output.BuffersQueued;
      output.Play(new short[_sampleRate / 10]);
      await Task.Delay(1000, token);
      output.Close();
      double wanted = open.Elapsed.TotalMilliseconds / _bufferMilliseconds;
      await Task.Delay(300, token);

      Assert.Equal(1, output.Opens);

      // One 40 ms buffer per 40 ms the stream was wanted. On a busy PC the audio engine falls to
      // about half that (design D2 of close-release-followups); a stopped stream gives 3 to 6.
      // Above: the three buffers queued as it opened.
      Assert.InRange(output.BuffersQueued - before, wanted / 3, wanted + 4);
    }
  }
}
