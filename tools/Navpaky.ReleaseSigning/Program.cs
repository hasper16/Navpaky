namespace Navpaky.ReleaseSigning {
  /// <summary>
  /// Signs and checks update packages for release.yml (design D6 of
  /// release-without-code-signing; docs/release.md).
  /// </summary>
  internal static class Program {
    private static int Main(string[] args) {
      return SigningCommand.Run(args, Environment.GetEnvironmentVariable, Console.Out);
    }
  }
}
