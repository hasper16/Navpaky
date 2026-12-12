namespace Navpaky.App.Updates {
  // Reports any folders or Windows startup entry that could not be removed during portable data
  // cleanup (owner decision D-d).
  internal sealed record PortableRemovalResult(
      IReadOnlyList<string> RemainingFolders,
      bool StartupEntryFailed);
}
