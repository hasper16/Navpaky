namespace Navpaky.App.Updates {
  // What the user is told about the removal. The texts have no placeholders, so they can't name a
  // user or a path (design D7 of resolve-duplicate-install).
  internal static class DuplicateTexts {
    public static string For(RemovalResult result) {
      return result switch {
        RemovalResult.Removed => Strings.DuplicateRemoved,
        RemovalResult.Changed => Strings.DuplicateChanged,
        RemovalResult.NotStarted => Strings.DuplicateNotStarted,
        RemovalResult.NotSwitched => Strings.DuplicateNotSwitched,
        RemovalResult.StillRunning => Strings.DuplicateStillRunning,
        RemovalResult.NotRemoved => Strings.DuplicateNotRemoved,
        _ => Strings.DuplicateUnconfirmed,
      };
    }
  }
}
