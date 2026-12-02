namespace Navpaky.App {
  // What a second Navpaky tells the user before it exits: only arguments get lost, so only then
  // (spec app-lifecycle, add-final-acceptance). One that was to take over says that it couldn't.
  internal static class SecondLaunch {
    public const string RestartedAfterFreeze = "--restarted-after-freeze";

    public static string? Message(IReadOnlyList<string> args, bool takesOver) {
      if (takesOver) {
        return Strings.DuplicateNotSwitched;
      }

      return args.Count == 0 || args[0] == RestartedAfterFreeze ? null : Strings.AlreadyRunning;
    }
  }
}
