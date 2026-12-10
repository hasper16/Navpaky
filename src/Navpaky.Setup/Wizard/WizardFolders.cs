using Navpaky.Setup.Install;

namespace Navpaky.Setup.Wizard {
  // What the Folder page needs (design D5): the install to reuse, the default for a new one, the
  // data folders the target must not overlap, the room the install takes, the file system, and
  // the all-users folder (design D1 of add-machine-wide-install), and whether an all-users install
  // is already registered, which keeps its sign-in setup for other users (design D8), and whether
  // the user's own install sits beside an older all-users one this wizard may update (design D1
  // of update-all-users-beside-own-install), and whether this wizard may install for all users at
  // all (design D7 of publish-as-folder).
  internal sealed record WizardFolders(
      ExistingInstall? Existing,
      string DefaultFolder,
      DataFolderPair Data,
      long NeededBytes,
      IFolderProbe Probe,
      string MachineFolder,
      bool AllUsersRegistered,
      bool UpdatesAllUsers = false,
      bool AllUsersOffered = true);
}
