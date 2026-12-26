using Navpaky.DesktopChecks;
using Navpaky.Win32.Keyboard;
using Xunit;

namespace Navpaky.DesktopChecks.Tests {
  // Why keys were not confirmed in one stretch of typing: counts and milliseconds only.
  public sealed class KeyChecksTests {
    [Fact]
    public void ShowsTheKeysRejectedSinceTheEarlierReadingByCause() {
      var before = new KeyChecks(new KeyRejects(Queued: 5, DuringCheck: 1, Password: 2), 3);
      var after = new KeyChecks(new KeyRejects(Queued: 5, DuringCheck: 4, Password: 3), 41.26);

      KeyChecks since = after.Since(before);

      Assert.True(since.AnyUnconfirmed);
      Assert.Equal(
          "keys unconfirmed: queued 0, during the check 3, Password Field 1, "
              + "slowest Password Field check so far 41.3 ms",
          since.ToString());
    }

    [Fact]
    public void KeysRejectedEarlierDoNotCount() {
      var before = new KeyChecks(new KeyRejects(Queued: 5, DuringCheck: 1, Password: 2), 3);

      Assert.False((before with { SlowestMilliseconds = 60 }).Since(before).AnyUnconfirmed);
    }
  }
}
