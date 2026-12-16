namespace Navpaky.App {
  // What a second Navpaky tells the user before it exits: only arguments get lost, so only then
  // (spec app-lifecycle, add-final-acceptance). One that was to take over says that it couldn't.
  internal static class SecondLaunch {
    public const string RestartedAfterFreeze = "--restarted-after-freeze";

    // otherChannel: the Store copy and a GitHub install are both there (spec store-package,
    // "Second launch from the other channel").
    public static string? Message(
        IReadOnlyList<string> args, bool takesOver, bool otherChannel = false) {
      if (takesOver) {
        return Strings.DuplicateNotSwitched;
      }

      if (args.Count > 0 && args[0] == RestartedAfterFreeze) {
        return null;
      }

      if (otherChannel) {
        return Strings.TwoInstalledCopies;
      }

      return args.Count == 0 ? null : Strings.AlreadyRunning;
    }
  }
}
