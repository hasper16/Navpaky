using System.IO;
using System.Linq;
using Navpaky.Win32;

namespace Navpaky.App.Updates {
  // Points a sign-in entry that names a removed all-users program at this per-user install, at its
  // start (design D5 of tidy-install-leftovers). The uninstall hook can reach only the approver's
  // account, and files deleted by hand run no hook at all.
  internal sealed class SignInRepair {
    private readonly Func<string?, InstalledCopy?> _usableAt;
    private readonly string _ownRoot;
    private readonly string _machineRoot;
    private readonly bool _elevated;
    private readonly Func<string, bool> _isMissing;
    private readonly Action<string, string> _passFrom;

    // usableAt is PersonalInstall.At, isMissing IsSurelyMissing, passFrom SignInLaunch.PassFrom.
    public SignInRepair(
        Func<string?, InstalledCopy?> usableAt,
        string ownRoot,
        string machineRoot,
        bool elevated,
        Func<string, bool> isMissing,
        Action<string, string> passFrom) {
      _usableAt = usableAt;
      _ownRoot = ownRoot;
      _machineRoot = machineRoot;
      _elevated = elevated;
      _isMissing = isMissing;
      _passFrom = passFrom;
    }

    public static SignInRepair ForThisInstall() {
      return new SignInRepair(
          ThisPc.PersonalInstall().At,
          Program.InstallRoot(),
          MachineInstall.MachineRoot,
          Environment.IsPrivilegedProcess,
          IsSurelyMissing,
          new SignInLaunch().PassFrom);
    }

    // File.Exists says false when the folder can't be read, so only "not found" counts.
    public static bool IsSurelyMissing(string path) {
      try {
        File.GetAttributes(path);
        return false;
      } catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException) {
        return true;
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
        return false;
      }
    }

    public void Run() {
      if (_elevated || _usableAt(_ownRoot) is not { } own) {
        return;
      }

      // Navpaky's settings switch writes the running app's path, the installers the launcher's.
      string[] programs = ["Navpaky.exe", @"current\Navpaky.App.exe"];
      IEnumerable<string> missing = programs
          .Select(p => Path.Join(_machineRoot, p))
          .Where(_isMissing);
      foreach (string machineProgram in missing) {
        _passFrom(machineProgram, Path.Join(own.Root, "Navpaky.exe"));
      }
    }
  }
}
