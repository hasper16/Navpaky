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
    private static readonly TimeSpan _sampleSkew = TimeSpan.FromMilliseconds(20);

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

      var clock = Stopwatch.StartNew();
      (TimeSpan start, long before) = Sample(clock, output);
      output.Play(new short[_sampleRate / 10]);
      await Task.Delay(1000, token);
      (TimeSpan end, long after) = Sample(clock, output);
      output.Close();
      await Task.Delay(300, token);

      Assert.Equal(1, output.Opens);

      // One 40 ms buffer per 40 ms of playing. On a busy PC the audio engine falls to about half
      // that (design D2 of close-release-followups); a stopped stream gives 3 to 6. Above: the
      // three buffers queued ahead.
      double wanted = (end - start).TotalMilliseconds / _bufferMilliseconds;
      Assert.InRange(after - before, wanted / 3, wanted + 4);
    }

    // A time and a buffer count read together; a pause between the two reads takes a new pair.
    private static (TimeSpan Time, long Buffers) Sample(Stopwatch clock, SoundOutput output) {
      while (true) {
        TimeSpan time = clock.Elapsed;
        long buffers = output.BuffersQueued;
        if (clock.Elapsed - time < _sampleSkew) {
          return (time, buffers);
        }
      }
    }
  }
}
