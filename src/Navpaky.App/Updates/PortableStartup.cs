using System.Diagnostics;
using System.IO;

namespace Navpaky.App.Updates {
  // Resolves DataFolders and update capability for a portable launch (design D1, D2).
  internal static class PortableStartup {
    public static PortableStartupResult Resolve(
        string portableRoot,
        bool isWritable,
        Func<PortableDataChoice?> askUser,
        Action informReadOnly,
        string appData,
        string localAppData,
        Action? informChoiceSaveFailed = null) {
      PortableDataChoice? choice = PortableStorage.ReadChoice(portableRoot);
      if (choice is { } remembered) {
        DataFolders folders = PortableStorage.ResolveDataFolders(
            remembered, portableRoot, appData, localAppData);
        if (remembered == PortableDataChoice.Beside
            && !PortableMode.CanWriteOrCreateDirectory(folders.Settings)) {
          return FallbackToProfile(informReadOnly, appData, localAppData, isWritable);
        }

        return new PortableStartupResult(folders, remembered, isWritable);
      }

      if (!isWritable) {
        return FallbackToProfile(informReadOnly, appData, localAppData, canUpdate: false);
      }

      PortableDataChoice? picked = askUser();
      if (picked is not { } chosen) {
        return new PortableStartupResult(Folders: null, Choice: null, CanUpdate: isWritable);
      }

      DataFolders resolved = PortableStorage.ResolveDataFolders(
          chosen, portableRoot, appData, localAppData);
      if (chosen == PortableDataChoice.Beside
          && !PortableMode.CanWriteOrCreateDirectory(resolved.Settings)) {
        return FallbackToProfile(
            informReadOnly, appData, localAppData, PortableMode.IsWritable(portableRoot));
      }

      try {
        PortableStorage.WriteChoice(portableRoot, chosen);
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
        Trace.WriteLine($"Navpaky could not save its portable data choice: {e.GetType().Name}");
        if (!PortableMode.IsWritable(portableRoot)) {
          return FallbackToProfile(informReadOnly, appData, localAppData, canUpdate: false);
        }

        informChoiceSaveFailed?.Invoke();
        return new PortableStartupResult(Folders: null, Choice: null, CanUpdate: isWritable);
      }

      return new PortableStartupResult(resolved, chosen, CanUpdate: true);
    }

    // Updates need the root, not the data folder, so an unwritable data folder alone keeps them.
    private static PortableStartupResult FallbackToProfile(
        Action informReadOnly, string appData, string localAppData, bool canUpdate) {
      DataFolders profile = DataFolders.Resolve(appData, localAppData, locator: null);
      if (PortableStorage.ShouldShowReadOnlyNotice(profile.Local, dataFolderOnly: canUpdate)) {
        informReadOnly();
        PortableStorage.MarkReadOnlyNoticeShown(profile.Local, dataFolderOnly: canUpdate);
      }

      return new PortableStartupResult(profile, PortableDataChoice.Profile, canUpdate);
    }
  }
}
