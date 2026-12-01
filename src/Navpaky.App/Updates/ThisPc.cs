using Microsoft.Win32;
using Navpaky.Win32;

namespace Navpaky.App.Updates {
  // The checks for two installs, for this process and the current user's real keys and folders
  // (resolve-duplicate-install).
  internal static class ThisPc {
    private static readonly RegistryRoot _user = new(Registry.CurrentUser, "Software");

    public static PersonalInstall PersonalInstall() {
      return new PersonalInstall(
          _user,
          Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
          MachineInstall.MachineRoot);
    }

    public static DuplicateInstalls DuplicateInstalls() {
      return new DuplicateInstalls(
          MachineInstall.ForThisPc(),
          MachineInstall.MachineRoot,
          PersonalInstall(),
          Program.InstallRoot(),
          Environment.IsPrivilegedProcess);
    }

    public static InstallEntryKeeper InstallEntryKeeper() {
      return new InstallEntryKeeper(
          new UserInstallEntry(_user),
          new SavedInstallEntry(_user),
          PersonalInstall().At,
          MachineInstall.MachineRoot,
          Program.InstallRoot(),
          Environment.IsPrivilegedProcess);
    }

    public static InstallEntryStartup InstallEntryStartup() {
      InstallEntryKeeper keeper = InstallEntryKeeper();
      return new InstallEntryStartup(keeper.PutBack, keeper.Save, DuplicateInstalls().Find);
    }
  }
}
