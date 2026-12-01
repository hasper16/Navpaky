using System.Diagnostics;
using System.IO;
using Navpaky.Win32;

namespace Navpaky.App.Updates {
  // Remembers that launch at sign-in is off in a per-user install, while that is known: an
  // all-users install's Active Setup would turn it on at the next sign-in, and nothing shows the
  // earlier choice after that (design D4 of resolve-duplicate-install).
  internal sealed class SignInChoice {
    private readonly string _root;
    private readonly string _machineRoot;
    private readonly Action _markActiveSetupDone;

    public SignInChoice(string root, string machineRoot, Action markActiveSetupDone) {
      _root = root;
      _machineRoot = machineRoot;
      _markActiveSetupDone = markActiveSetupDone;
    }

    public static SignInChoice ForThisInstall() {
      return new SignInChoice(
          Program.InstallRoot(),
          MachineInstall.MachineRoot,
          () => MachineInstall.ForThisPc().MarkActiveSetupDone());
    }

    // Turning it on again keeps the mark: the entry is there then, so Active Setup isn't needed.
    public void Record(bool on) {
      if (!on && IsPersonalInstall()) {
        _markActiveSetupDone();
      }
    }

    // While Navpaky runs, a choice that can't be recorded must not stop it.
    public void TryRecord(bool on) {
      try {
        Record(on);
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException
          or System.Security.SecurityException) {
        Trace.WriteLine($"Navpaky could not record its sign-in choice: {e.GetType().Name}");
      }
    }

    // Any folder counts, also outside the profile: this only keeps the user's own choice.
    private bool IsPersonalInstall() {
      return !PersonalInstall.SameRoot(_root, _machineRoot)
          && File.Exists(Path.Join(_root, "Update.exe"))
          && !File.Exists(Path.Join(_root, ".portable"));
    }
  }
}
