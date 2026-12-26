using System.Globalization;
using Navpaky.Win32.Keyboard;

namespace Navpaky.DesktopChecks {
  // The worker's checks of typed keys, since it started or since an earlier reading: the keys it
  // rejected, by cause, and its slowest Password Field check.
  internal readonly record struct KeyChecks(KeyRejects Rejects, double SlowestMilliseconds) {
    public bool AnyUnconfirmed => Rejects != default;

    // The worker keeps only its slowest check of all, so that number is not one since then.
    public KeyChecks Since(KeyChecks before) {
      return this with {
        Rejects = new KeyRejects(
            Rejects.Queued - before.Rejects.Queued,
            Rejects.DuringCheck - before.Rejects.DuringCheck,
            Rejects.Password - before.Rejects.Password),
      };
    }

    public override string ToString() {
      string slowest = SlowestMilliseconds.ToString("F1", CultureInfo.InvariantCulture);
      return $"keys unconfirmed: queued {Rejects.Queued}, during the check {Rejects.DuringCheck}, "
          + $"Password Field {Rejects.Password}, slowest Password Field check so far {slowest} ms";
    }
  }
}
