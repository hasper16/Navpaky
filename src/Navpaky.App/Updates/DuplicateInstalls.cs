using Navpaky.Win32;
using Velopack;

namespace Navpaky.App.Updates {
  // Finds a per-user install beside the all-users one, where the all-users one may take over
  // (design D1 of resolve-duplicate-install).
  internal sealed class DuplicateInstalls {
    private readonly MachineInstall _machine;
    private readonly string _machineRoot;
    private readonly PersonalInstall _personal;
    private readonly string _ownRoot;
    private readonly bool _elevated;

    public DuplicateInstalls(
        MachineInstall machine,
        string machineRoot,
        PersonalInstall personal,
        string ownRoot,
        bool elevated) {
      _machine = machine;
      _machineRoot = machineRoot;
      _personal = personal;
      _ownRoot = ownRoot;
      _elevated = elevated;
    }

    // Elevated, Navpaky would run a program as administrator from a folder the user can write to.
    // An older all-users version could lose newer settings. A registry that can't be read throws.
    public InstallPair? Find() {
      if (_elevated || AllUsers() is not { } allUsers || _personal.Find() is not { } personal) {
        return null;
      }

      bool mayTakeOver = RunsFrom(personal, allUsers) && allUsers.Version >= personal.Version;
      return mayTakeOver ? new InstallPair(personal, allUsers) : null;
    }

    private bool RunsFrom(InstalledCopy personal, InstalledCopy allUsers) {
      return PersonalInstall.SameRoot(_ownRoot, personal.Root)
          || PersonalInstall.SameRoot(_ownRoot, allUsers.Root);
    }

    private InstalledCopy? AllUsers() {
      if (!_machine.IsUsable(_machineRoot)) {
        return null;
      }

      SemanticVersion? version = InstallManifest.VersionOf(_machineRoot);
      return version is null ? null : new InstalledCopy(_machineRoot, version);
    }
  }
}
