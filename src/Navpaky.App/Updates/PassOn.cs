using System.IO;
using Navpaky.Win32;

namespace Navpaky.App.Updates {
  // Passes the user's sign-in choice and desktop shortcut from the per-user install to the
  // all-users one (design D4 of resolve-duplicate-install). Running it again changes nothing more.
  // Its shortcut step needs an STA thread.
  internal sealed class PassOn {
    private readonly string _machineRoot;
    private readonly Action _markActiveSetupDone;
    private readonly Action<string> _passSignInTo;
    private readonly Action<string, string> _passShortcut;

    // passShortcut gets the install a shortcut may point into, then the one it starts afterwards.
    public PassOn(
        string machineRoot,
        Action markActiveSetupDone,
        Action<string> passSignInTo,
        Action<string, string> passShortcut) {
      _machineRoot = machineRoot;
      _markActiveSetupDone = markActiveSetupDone;
      _passSignInTo = passSignInTo;
      _passShortcut = passShortcut;
    }

    public static PassOn ForThisPc() {
      return new PassOn(
          MachineInstall.MachineRoot,
          () => MachineInstall.ForThisPc().MarkActiveSetupDone(),
          exe => new SignInLaunch().PassTo(exe),
          UserDesktopShortcut.PassTo);
    }

    // The mark comes first, so an Active Setup that hasn't run yet can't change the choice.
    public void Run(string personalRoot) {
      _markActiveSetupDone();
      _passSignInTo(Path.Join(_machineRoot, "Navpaky.exe"));
      _passShortcut(personalRoot, _machineRoot);
    }
  }
}
