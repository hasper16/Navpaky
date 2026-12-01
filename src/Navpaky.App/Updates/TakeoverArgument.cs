using System.Globalization;

namespace Navpaky.App.Updates {
  // How the per-user Navpaky asks the all-users one to take over: its process id, never a folder
  // (design D2 of resolve-duplicate-install). Any program of the user can pass it, and can already
  // run the user's uninstaller.
  internal static class TakeoverArgument {
    public const string Name = "--remove-personal-copy";

    // The process to wait for, or null when this start doesn't take over.
    public static int? ProcessId(IReadOnlyList<string> args, bool machine) {
      if (!machine || args is not [Name, var id]) {
        return null;
      }

      bool valid = int.TryParse(
          id, NumberStyles.None, CultureInfo.InvariantCulture, out int processId);
      return valid && processId > 0 ? processId : null;
    }
  }
}
