namespace Navpaky.App.Updates {
  // Both installs of one user.
  internal sealed record InstallPair(InstalledCopy Personal, InstalledCopy AllUsers) {
    // An older all-users version could lose newer settings (design D1 of
    // resolve-duplicate-install), so it may not take over.
    public bool MayTakeOver => AllUsers.Version >= Personal.Version;
  }
}
