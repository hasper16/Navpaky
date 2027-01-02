using Xunit;

namespace Navpaky.Tests {
  // Test projects run at the same time in one Windows session, which has one list of loaded
  // Layouts, and KeyMapReader decides by its length what to unload. Only one may use it at a time.
  public sealed class SessionLayoutsLock : IDisposable {
    private readonly Semaphore _only = new(1, 1, @"Local\navpaky-tests-session-layouts");

    public SessionLayoutsLock() {
      Assert.True(_only.WaitOne(TimeSpan.FromMinutes(5)), "Another test project kept the Layouts.");
    }

    public void Dispose() {
      _only.Release();
      _only.Dispose();
    }
  }
}
