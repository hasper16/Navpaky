using System.IO;
using Navpaky.Win32;

namespace Navpaky.App.Updates {
  // Points a sign-in entry that names a removed all-users launcher at this per-user install, at its
  // start (design D5 of tidy-install-leftovers). The uninstall hook can reach only the approver's
  // account, and files deleted by hand run no hook at all.
  internal sealed class SignInRepair {
    private readonly Func<string?, InstalledCopy?> _usableAt;
    private readonly string _ownRoot;
    private readonly string _machineRoot;
    private readonly bool _elevated;
    private readonly Func<string, bool> _fileExists;
    private readonly Action<string, string> _passFrom;

    // usableAt is PersonalInstall.At; passFrom is SignInLaunch.PassFrom.
    public SignInRepair(
        Func<string?, InstalledCopy?> usableAt,
        string ownRoot,
        string machineRoot,
        bool elevated,
        Func<string, bool> fileExists,
        Action<string, string> passFrom) {
      _usableAt = usableAt;
      _ownRoot = ownRoot;
      _machineRoot = machineRoot;
      _elevated = elevated;
      _fileExists = fileExists;
      _passFrom = passFrom;
    }

    public static SignInRepair ForThisInstall() {
      return new SignInRepair(
          ThisPc.PersonalInstall().At,
          Program.InstallRoot(),
          MachineInstall.MachineRoot,
          Environment.IsPrivilegedProcess,
          File.Exists,
          new SignInLaunch().PassFrom);
    }

    public void Run() {
      if (_elevated || _usableAt(_ownRoot) is not { } own) {
        return;
      }

      string machineLauncher = Path.Join(_machineRoot, "Navpaky.exe");
      if (!_fileExists(machineLauncher)) {
        _passFrom(machineLauncher, Path.Join(own.Root, "Navpaky.exe"));
      }
    }
  }
}
