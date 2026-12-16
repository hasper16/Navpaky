using System.Diagnostics;
using Navpaky.Win32.Store;

namespace Navpaky.App.Updates {
  // A GitHub installed copy says when the user also has the Store copy, once per 7 days, and
  // removes nothing (design D9). A portable copy doesn't look.
  internal static class StoreCopyNotice {
    public static readonly TimeSpan Postponed = DuplicateOffer.Postponed;

    public static bool ShouldShow(
        bool isPortable,
        Func<StorePackageLookup> lookup,
        DateTimeOffset? postponedUntil,
        DateTimeOffset now) {
      if (isPortable || postponedUntil > now) {
        return false;
      }

      StorePackageLookup found = lookup();
      if (found is StorePackageLookup.Failed failed) {
        Trace.WriteLine($"Store copy lookup failed: {failed.Code}");
      }

      return found is StorePackageLookup.Found;
    }
  }
}
