namespace Navpaky.App.Updates {
  internal sealed record PortableStartupResult(
      DataFolders? Folders, PortableDataChoice? Choice, bool CanUpdate);
}
