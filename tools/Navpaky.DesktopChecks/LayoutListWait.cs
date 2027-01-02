using Navpaky.Core.Languages;

namespace Navpaky.DesktopChecks {
  // Waits until Navpaky's Layout list has what a line needs after Layouts were loaded and unloaded.
  internal static class LayoutListWait {
    // Returns the Layouts that stay although they were unloaded twice: they only add to what the
    // Rehearsal knows of, so the run goes on. One that is missing ends the line.
    public static IReadOnlyList<LayoutId> Until(
        IReadOnlyCollection<LayoutId> expected,
        Func<IReadOnlyList<LayoutId>> listed,
        Action<LayoutId> unload,
        TimeSpan wait) {
      Func<bool> matches = () => listed().ToHashSet().SetEquals(expected);
      if (EventLog.WaitFor(matches, wait)) {
        return [];
      }

      foreach (LayoutId layout in listed().Except(expected).ToArray()) {
        unload(layout);
      }

      EventLog.WaitFor(matches, wait);
      LayoutId[] missing = [.. expected.Except(listed())];
      return missing.Length == 0
          ? [.. listed().Except(expected)]
          : throw new RecoveryException(
              $"Navpaky's Layout list lacks {string.Join(' ', missing.Select(KlidOf))}");
    }

    public static string KlidOf(LayoutId layout) {
      return LayoutRecord.LineOf(layout).TrimEnd();
    }
  }
}
