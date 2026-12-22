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

    // names are the Store copy's own files that couldn't be saved, so nothing was imported.
    public static string NotSaved(params IReadOnlyList<string> names) {
      return UiText.Format(Strings.StoreImportNotSaved, string.Join(", ", names));
    }

    // After the stop: unsaved are the Store copy's own files, failed the imported ones. Null when
    // everything was written.
    public static string? NotWritten(
        IReadOnlyList<string> unsaved, IReadOnlyList<string> failed) {
      if (unsaved.Count > 0) {
        return NotSaved(unsaved);
      }

      return failed.Count == 0
          ? null
          : UiText.Format(Strings.StoreImportNotWritten, string.Join(", ", failed));
    }
  }
}
