using System.Globalization;

namespace Navpaky.Core.Tests {
  // What a test needs from the system. Core also runs on macOS and Linux, inside the engine
  // library, which has no culture data (ADR 0007).
  public static class Only {
    public const string WindowsFiles = "Needs the file locks or paths of Windows.";
    public const string CultureData = "Needs culture data; the engine library has none.";

    public static bool OnWindows => OperatingSystem.IsWindows();

    public static bool WithCultures { get; } =
        CultureInfo.GetCultures(CultureTypes.NeutralCultures).Length > 1;
  }
}
