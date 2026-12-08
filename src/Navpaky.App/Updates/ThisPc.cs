using System.Diagnostics;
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

    public static UserInstallEntry UserInstallEntry() {
      return new UserInstallEntry(_user);
    }

    public static SavedInstallEntry SavedInstallEntry() {
      return new SavedInstallEntry(_user);
    }

    public static InstallEntryKeeper InstallEntryKeeper() {
      PersonalInstall personal = PersonalInstall();
      return new InstallEntryKeeper(
          new UserInstallEntry(_user),
          SavedInstallEntry(),
          personal.At,
          personal.IsGone,
          MachineInstall.MachineRoot,
          Program.InstallRoot(),
          Environment.IsPrivilegedProcess);
    }

    // passOn runs on the UI thread: its shortcut step needs an STA thread.
    public static PersonalRemoval PersonalRemoval(
        Func<Task<InstallPair?>> find, Func<string, Task> passOn) {
      return new PersonalRemoval(
          find,
          RunningCopies.WaitForExit,
          passOn,
          StartUpdater,
          PersonalInstall(),
          new UserInstallEntry(_user));
    }

    public static InstallEntryStartup InstallEntryStartup() {
      InstallEntryKeeper keeper = InstallEntryKeeper();
      return new InstallEntryStartup(
          [keeper.Tidy, keeper.PutBack, keeper.Save, SignInRepair.ForThisInstall().Run],
          DuplicateInstalls().Find);
    }

    private static Func<TimeSpan, bool> StartUpdater(ProcessStartInfo start) {
      Process updater = Process.Start(start)
          ?? throw new InvalidOperationException("The updater did not start.");
      return timeout => {
        using (updater) {
          return updater.WaitForExit(timeout);
        }
      };
    }
  }
}
