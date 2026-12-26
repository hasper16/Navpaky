using System.Globalization;
using Navpaky.Win32.Keyboard;

namespace Navpaky.DesktopChecks {
  // The worker's checks of typed keys since it started: the keys it rejected, by cause, and its
  // slowest Password Field check.
  internal readonly record struct KeyChecks(KeyRejects Rejects, double SlowestMilliseconds) {
    // The worker keeps only its slowest check of all, so that number is not one since then.
    public string Since(KeyChecks before) {
      string slowest = SlowestMilliseconds.ToString("F1", CultureInfo.InvariantCulture);
      return $"keys unconfirmed: queued {Rejects.Queued - before.Rejects.Queued}, "
          + $"during the check {Rejects.DuringCheck - before.Rejects.DuringCheck}, "
          + $"Password Field {Rejects.Password - before.Rejects.Password}, "
          + $"slowest Password Field check so far {slowest} ms";
    }
  }
}
