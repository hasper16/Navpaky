namespace Navpaky.Setup.Install {
  // What one install attempt does (design D3 of update-all-users-beside-own-install).
  internal enum InstallMode {
    // Installs or reinstalls the user's own copy.
    JustForMe,

    // Installs or updates the copy for all users, with the wizard's choices.
    AllUsers,

    // Only updates an older copy for all users beside the user's own; no choices are handed over.
    AllUsersUpdate,
  }
}
