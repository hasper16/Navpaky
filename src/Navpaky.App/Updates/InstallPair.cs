namespace Navpaky.App.Updates {
  // Both installs of one user, where the all-users one may take over from the per-user one.
  internal sealed record InstallPair(InstalledCopy Personal, InstalledCopy AllUsers);
}
