namespace Navpaky.App.Updates {
  internal static class StoreConflictTexts {
    public static string For(GitHubCopy copy) {
      return copy == GitHubCopy.PerUser
          ? Strings.StoreConflictPerUser
          : $"{Strings.StoreConflictAllUsers} {Strings.StoreConflictAdmin}";
    }

    // Null when nothing that was there failed to come over.
    public static string? NotImported(StoreImport import) {
      List<string> parts = [];
      if (import.SettingsResult == ImportResult.Invalid) {
        parts.Add(Strings.StoreImportSettingsNotBrought);
      }

      if (import.WordsResult == ImportResult.Invalid) {
        parts.Add(Strings.StoreImportWordsNotBrought);
      }

      if (import.StatisticsResult == ImportResult.Invalid) {
        parts.Add(Strings.StoreImportStatisticsNotBrought);
      }

      return parts.Count == 0 ? null : string.Join(Environment.NewLine, parts);
    }
  }
}
