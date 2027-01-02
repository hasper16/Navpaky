using Navpaky.Core;
using Xunit;

namespace Navpaky.Win32.Tests {
  // The worker is never started here: no hook, no thread.
  public sealed class InputWorkerTests {
    // Design D3 of fix-typing-into-notepad: a long text takes seconds, and the keys typed
    // meanwhile wait in the queue, which without a heartbeat reads as a freeze.
    [Fact]
    public void WaitingBetweenLettersKeepsTheHeartbeatMoving() {
      using var worker = new InputWorker(new Settings(), _ => { }, TimeProvider.System);
      long before = worker.Heartbeat;

      worker.PauseBetweenParts(TimeSpan.Zero);

      Assert.NotEqual(before, worker.Heartbeat);
    }
  }
}
