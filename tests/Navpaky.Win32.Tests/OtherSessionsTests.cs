using System.Diagnostics;
using System.IO;
using Navpaky.Win32.Focus;
using Xunit;

namespace Navpaky.Win32.Tests {
  // Real child processes named like Navpaky, under a throwaway root: copies of cmd.exe. Each is
  // created suspended, so it has loaded nothing yet, as a Navpaky that is just being started. The
  // root is next to the tests, since %TEMP% can be a short (8.3) path.
  public sealed class OtherSessionsTests : IDisposable {
    private static readonly TimeSpan _short = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan _long = TimeSpan.FromSeconds(10);

    // Longer than the wait's pause between listings, so a second listing happens in time.
    private static readonly TimeSpan _pastPause = TimeSpan.FromMilliseconds(500);

    private readonly string _root =
        Path.Join(AppContext.BaseDirectory, $"sessions-{Guid.NewGuid():N}");

    private readonly List<Process> _started = [];

    public void Dispose() {
      foreach (Process process in _started) {
        if (!process.HasExited) {
          process.Kill();
          process.WaitForExit();
        }

        process.Dispose();
      }

      // The image can stay locked for a moment after its process is gone.
      foreach (string folder in new[] { _root, _root + "2" }.Where(Directory.Exists)) {
        Assert.True(SpinWait.SpinUntil(() => TryDelete(folder), _long));
      }
    }

    [Fact]
    public void AProcessThatHasLoadedNothingYetIsStillRunning() {
      Start(_root);

      Assert.False(new OtherSessions(_root).WaitForExit(_short));
    }

    [Fact]
    public void StopsTheOnesUnderTheRootOnly() {
      Process ours = Start(_root);
      Process other = Start(_root + "2");
      var sessions = new OtherSessions(_root);

      sessions.Stop();

      Assert.True(sessions.WaitForExit(_long));
      Assert.True(ours.WaitForExit(_long));
      Assert.False(other.HasExited);
    }

    [Fact]
    public void NoneUnderTheRootIsNothingToWaitFor() {
      Start(_root + "2");

      Assert.True(new OtherSessions(_root).WaitForExit(_short));
    }

    // For the removal of a per-user install, which never stops a process.
    [Fact]
    public void WaitingForTheCopiesOfAnInstallStopsNone() {
      Process ours = Start(_root);
      Start(_root + "2");

      Assert.False(RunningCopies.WaitForExit(_root, _short));
      Assert.False(ours.HasExited);

      ours.Kill();
      Assert.True(RunningCopies.WaitForExit(_root, _long));
    }

    // A copy that starts while the wait runs is found by the next listing.
    [Fact]
    public void ACopyStartedDuringTheWaitIsStillRunning() {
      Process exited = StartExited();
      Process second = Start(_root + "2");
      var listings = new Queue<Func<Process>>(
          [() => exited, () => Process.GetProcessById(second.Id)]);
      var sessions = new OtherSessions(
          _root, () => listings.Count == 0 ? [] : [listings.Dequeue()()]);

      Assert.False(sessions.WaitForExit(_pastPause));
      Assert.Empty(listings);
    }

    [Fact]
    public void NoCopyInTheNextListingEndsTheWait() {
      Process exited = StartExited();
      var listings = new Queue<Func<Process>>([() => exited]);
      var sessions = new OtherSessions(
          _root, () => listings.Count == 0 ? [] : [listings.Dequeue()()]);

      Assert.True(sessions.WaitForExit(_pastPause));
      Assert.Empty(listings);
    }

    [Fact]
    public void ReadsTheFullPathOfAProcess() {
      Process process = Start(_root);

      Assert.Equal(
          Path.Join(_root, "current", "Navpaky.App.exe"),
          ProcessFacts.ImagePath((uint)process.Id),
          ignoreCase: true);
    }

    // Process ids are multiples of four, so no process has this one.
    [Fact]
    public void AProcessThatCannotBeOpenedHasNoPath() {
      Assert.Equal(string.Empty, ProcessFacts.ImagePath(uint.MaxValue));
    }

    private static bool TryDelete(string folder) {
      try {
        Directory.Delete(folder, recursive: true);
        return true;
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
        return false;
      }
    }

    // A second handle: the wait disposes what it lists, and Dispose still needs the first one.
    private Process StartExited() {
      Process first = Start(_root);
      Process exited = Process.GetProcessById(first.Id);
      first.Kill();
      first.WaitForExit();
      return exited;
    }

    private Process Start(string root) {
      string exe = Path.Join(
          Directory.CreateDirectory(Path.Join(root, "current")).FullName, "Navpaky.App.exe");
      File.Copy(Path.Join(Environment.SystemDirectory, "cmd.exe"), exe);
      Process process = Process.Start(new ProcessStartInfo(exe) {
        UseShellExecute = false,
        CreateNoWindow = true,
        StartSuspended = true,
      })!;
      _started.Add(process);
      return process;
    }
  }
}
