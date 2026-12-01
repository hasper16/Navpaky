using System.Diagnostics;
using System.IO;

namespace Navpaky.App.Updates {
  // The uninstall of an all-users install's Installed apps entry (design D4 of
  // add-machine-wide-install): Velopack's uninstall run without elevation exits 0 and leaves every
  // file, and Windows does not elevate an UninstallString by itself.
  internal static class AllUsersUninstall {
    public const string Argument = "--uninstall-all-users";

    // Not every Navpaky is known to have exited; nothing was removed.
    public const int NotClosedExitCode = 1;

    // Only an all-users install, whose root only administrators can write, elevates for this; a
    // per-user copy must not ask for elevation to run an Update.exe its user can replace.
    public static bool Applies(IReadOnlyList<string> args, bool machine) {
      return machine && args is [Argument];
    }

    // Velopack's uninstall kills every Navpaky it finds before it runs our hook, so they are
    // asked to close, and save, before it starts. Around one that is still running it would
    // remove what it can and drop the entry, so then it doesn't start.
    public static int Run(
        bool elevated,
        string self,
        string root,
        Func<bool> closeOthers,
        Action<ProcessStartInfo> start,
        Action<string> tell) {
      if (elevated && WhyNotClosed(closeOthers) is { } reason) {
        tell(reason);
        return NotClosedExitCode;
      }

      start(Next(elevated, self, root));
      return 0;
    }

    // Unelevated, Navpaky starts itself again through UAC, so the prompt names Navpaky; elevated,
    // it starts Velopack's uninstall and exits at once, holding no file the uninstall deletes.
    public static ProcessStartInfo Next(bool elevated, string self, string root) {
      if (!elevated) {
        return new ProcessStartInfo(self, [Argument]) { UseShellExecute = true, Verb = "runas" };
      }

      return new ProcessStartInfo(Path.Join(root, "Update.exe"), ["--uninstall"]) {
        UseShellExecute = false,
      };
    }

    // After any error, no one knows what is still running, so nothing may be removed.
    private static string? WhyNotClosed(Func<bool> closeOthers) {
      try {
        return closeOthers() ? null : Strings.UninstallStillRunning;
      } catch (Exception e) {
        Trace.WriteLine($"Navpaky could not close the others: {e.GetType().Name}");
        return Strings.UninstallNotStarted;
      }
    }
  }
}
